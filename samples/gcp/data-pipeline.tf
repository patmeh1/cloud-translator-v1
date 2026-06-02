# GCP streaming data pipeline — Terraform sample input for Cloud Translator.
# Pub/Sub -> Dataflow (streaming) -> BigQuery, with Cloud Run services for the
# producer and a metrics consumer. Workload Identity Federation for CI access.

terraform {
  required_version = ">= 1.5"
  required_providers {
    google = { source = "hashicorp/google", version = "~> 5.0" }
  }
}

provider "google" {
  project = "my-streaming-prj"
  region  = "us-central1"
}

# --- Pub/Sub ingest ---
resource "google_pubsub_topic" "events" {
  name = "events"
  message_retention_duration = "86400s"
}

resource "google_pubsub_subscription" "dataflow" {
  name  = "events-dataflow"
  topic = google_pubsub_topic.events.name

  ack_deadline_seconds       = 60
  message_retention_duration = "604800s"
}

# --- BigQuery sink ---
resource "google_bigquery_dataset" "analytics" {
  dataset_id = "analytics"
  location   = "US"
}

resource "google_bigquery_table" "events" {
  dataset_id = google_bigquery_dataset.analytics.dataset_id
  table_id   = "events"

  time_partitioning {
    type  = "DAY"
    field = "event_time"
  }

  schema = jsonencode([
    { name = "event_id",   type = "STRING",    mode = "REQUIRED" },
    { name = "event_time", type = "TIMESTAMP", mode = "REQUIRED" },
    { name = "user_id",    type = "STRING",    mode = "NULLABLE" },
    { name = "payload",    type = "JSON",      mode = "NULLABLE" },
  ])
}

# --- Dataflow job (streaming) ---
resource "google_dataflow_flex_template_job" "stream" {
  provider = google-beta
  name     = "events-stream"

  container_spec_gcs_path = "gs://my-templates/events-stream.json"
  parameters = {
    inputSubscription = google_pubsub_subscription.dataflow.id
    outputTable       = "${var.project}:${google_bigquery_dataset.analytics.dataset_id}.${google_bigquery_table.events.table_id}"
  }
}

variable "project" {
  type    = string
  default = "my-streaming-prj"
}

# --- Cloud Run producer + consumer ---
resource "google_cloud_run_v2_service" "producer" {
  name     = "producer"
  location = "us-central1"
  template {
    containers {
      image = "us-docker.pkg.dev/my-streaming-prj/svc/producer:latest"
      resources {
        limits = { cpu = "1", memory = "512Mi" }
      }
    }
    scaling { min_instance_count = 0, max_instance_count = 10 }
  }
}

resource "google_cloud_run_v2_service" "metrics" {
  name     = "metrics"
  location = "us-central1"
  template {
    containers {
      image = "us-docker.pkg.dev/my-streaming-prj/svc/metrics:latest"
    }
  }
}

# --- Object storage for raw event archive ---
resource "google_storage_bucket" "archive" {
  name     = "events-archive-my-streaming-prj"
  location = "US"
  uniform_bucket_level_access = true

  lifecycle_rule {
    condition { age = 30 }
    action    { type = "SetStorageClass", storage_class = "NEARLINE" }
  }
}

# --- WIF for GitHub Actions ---
resource "google_iam_workload_identity_pool" "github" {
  workload_identity_pool_id = "github-actions"
}

resource "google_iam_workload_identity_pool_provider" "github" {
  workload_identity_pool_id          = google_iam_workload_identity_pool.github.workload_identity_pool_id
  workload_identity_pool_provider_id = "github-oidc"
  oidc {
    issuer_uri = "https://token.actions.githubusercontent.com"
  }
  attribute_mapping = {
    "google.subject"       = "assertion.sub"
    "attribute.repository" = "assertion.repository"
  }
}
