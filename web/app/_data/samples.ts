// Inline sample inputs surfaced by the /translate page "Load sample" picker.
// Each entry mirrors a file in /samples and a seeded run in ./runs.ts.

import type { SourceCloud } from "./runs";

export type SampleFormat = "terraform" | "kubernetes" | "prose";

export interface Sample {
  id: string;
  title: string;
  cloud: SourceCloud;
  defaultRegion:
    | "swedencentral"
    | "westeurope"
    | "canadacentral"
    | "centralus";
  format: SampleFormat;
  /** Short prose blurb that the Intake agent can ingest directly. */
  prose: string;
  /** Excerpt of the source IaC to show the user what they're about to send. */
  excerpt: string;
  /** Repo-relative path to the full source artifact, for the UI footnote. */
  sourcePath: string;
  /** Which seeded run this sample lines up with, for the "Try the result" hint. */
  exampleRunId: string;
}

export const SAMPLES: Sample[] = [
  {
    id: "aws-3-tier-webapp",
    title: "AWS — 3-tier web app",
    cloud: "aws",
    defaultRegion: "swedencentral",
    format: "terraform",
    prose:
      "A Node.js API running on EC2 (m6i.large, autoscaling 2-6 across 3 AZs) behind an Application Load Balancer. State is in RDS PostgreSQL 15 (db.r6g.large, multi-AZ, encrypted, 7-day backups). Three S3 buckets handle media, logs, and backups. Route 53 fronts the ALB. Cognito User Pool handles end-user auth. A Lambda (Node 20, 1 GB) generates thumbnails when media is uploaded to S3. CloudWatch collects logs and metrics.",
    excerpt:
      "resource \"aws_lb\" \"app\" { name = \"app-alb\" load_balancer_type = \"application\" ... }\nresource \"aws_db_instance\" \"app\" { engine = \"postgres\" instance_class = \"db.r6g.large\" multi_az = true ... }\nresource \"aws_s3_bucket\" \"media\" { ... }\nresource \"aws_lambda_function\" \"thumbnail\" { runtime = \"nodejs20.x\" memory_size = 1024 ... }",
    sourcePath: "samples/aws/3-tier-webapp.tf",
    exampleRunId: "run_01HXYZ7K3M2QA8",
  },
  {
    id: "aws-serverless-api",
    title: "AWS — serverless orders API",
    cloud: "aws",
    defaultRegion: "swedencentral",
    format: "terraform",
    prose:
      "An HTTP API Gateway routes ANY /{proxy+} to a Node.js 20 Lambda (orders-api, 512 MB, 15s timeout) that reads and writes a DynamoDB single-table store (`orders`, on-demand, PITR, encryption). The API enqueues fulfillment messages to SQS, and a second Lambda worker (1 GB, 60s, batch of 10) consumes them. A dead-letter queue catches failures. Cognito User Pool handles auth. Everything pay-per-use.",
    excerpt:
      "resource \"aws_apigatewayv2_api\" \"main\" { protocol_type = \"HTTP\" }\nresource \"aws_lambda_function\" \"api\" { runtime = \"nodejs20.x\" memory_size = 512 ... }\nresource \"aws_dynamodb_table\" \"main\" { billing_mode = \"PAY_PER_REQUEST\" ... }\nresource \"aws_sqs_queue\" \"fulfillment\" { ... }",
    sourcePath: "samples/aws/serverless-api.tf",
    exampleRunId: "run_01HXX8N4Q9L7DM",
  },
  {
    id: "gcp-data-pipeline",
    title: "GCP — streaming data pipeline",
    cloud: "gcp",
    defaultRegion: "swedencentral",
    format: "terraform",
    prose:
      "Events land on Pub/Sub (`events` topic, 24h retention), a Dataflow streaming flex-template job reads from the subscription and writes into a BigQuery table partitioned by event_time. A Cloud Run service produces events, another Cloud Run service serves analytics queries. Raw events are archived to Cloud Storage with a Nearline lifecycle rule after 30 days. GitHub Actions authenticates via Workload Identity Federation.",
    excerpt:
      "resource \"google_pubsub_topic\" \"events\" { name = \"events\" message_retention_duration = \"86400s\" }\nresource \"google_dataflow_flex_template_job\" \"stream\" { ... }\nresource \"google_bigquery_table\" \"events\" { time_partitioning { type = \"DAY\" field = \"event_time\" } ... }\nresource \"google_cloud_run_v2_service\" \"producer\" { ... }",
    sourcePath: "samples/gcp/data-pipeline.tf",
    exampleRunId: "run_01HXY9P3R7K2BC",
  },
  {
    id: "gcp-gke-microservice",
    title: "GCP — GKE checkout microservice",
    cloud: "gcp",
    defaultRegion: "swedencentral",
    format: "kubernetes",
    prose:
      "A `checkout` microservice on GKE Autopilot: 3-replica Deployment (Node container + cloud-sql-proxy sidecar for PostgreSQL), HPA scaling 3-20 on 60% CPU, exposed via a LoadBalancer Service fronted by Google Cloud Load Balancing. Uses Workload Identity (binds the `checkout` KSA to a GCP service account) to read/write a GCS artifact bucket. Readiness and liveness probes on /healthz.",
    excerpt:
      "apiVersion: apps/v1\nkind: Deployment\nmetadata: { name: checkout, namespace: checkout }\nspec:\n  replicas: 3\n  template:\n    spec:\n      serviceAccountName: checkout\n      containers:\n        - name: app\n          image: .../checkout:1.4.0\n        - name: cloud-sql-proxy\n          image: gcr.io/cloud-sql-connectors/cloud-sql-proxy:2.11.0",
    sourcePath: "samples/gcp/gke-cluster.yaml",
    exampleRunId: "run_01HXV2C7B6F3GH",
  },
];

export function getSample(id: string): Sample | undefined {
  return SAMPLES.find((s) => s.id === id);
}
