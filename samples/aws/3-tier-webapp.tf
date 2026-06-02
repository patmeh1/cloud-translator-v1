# AWS 3-tier web app — Terraform sample input for Cloud Translator.
# A Node.js API on EC2 behind an ALB, talking to RDS Postgres and S3 for media.
# Cognito for end-user auth, CloudWatch for logs.

terraform {
  required_version = ">= 1.5"
  required_providers {
    aws = { source = "hashicorp/aws", version = "~> 5.0" }
  }
}

provider "aws" {
  region = "us-east-1"
}

# --- Network ---
resource "aws_vpc" "main" {
  cidr_block           = "10.20.0.0/16"
  enable_dns_hostnames = true
  tags                 = { Name = "app-vpc" }
}

resource "aws_subnet" "public" {
  count                   = 3
  vpc_id                  = aws_vpc.main.id
  cidr_block              = "10.20.${count.index}.0/24"
  availability_zone       = element(["us-east-1a", "us-east-1b", "us-east-1c"], count.index)
  map_public_ip_on_launch = true
}

# --- Compute: EC2 behind an ALB ---
resource "aws_launch_template" "app" {
  name_prefix   = "app-"
  image_id      = "ami-0c0c8a8c4f0c4d3e2"
  instance_type = "m6i.large"

  user_data = base64encode(<<-EOT
    #!/bin/bash
    curl -sL https://rpm.nodesource.com/setup_20.x | sudo bash -
    sudo yum install -y nodejs
    sudo systemctl enable amazon-cloudwatch-agent
  EOT
  )
}

resource "aws_autoscaling_group" "app" {
  name                = "app-asg"
  vpc_zone_identifier = aws_subnet.public[*].id
  min_size            = 2
  max_size            = 6
  desired_capacity    = 4

  launch_template {
    id      = aws_launch_template.app.id
    version = "$Latest"
  }
}

resource "aws_lb" "app" {
  name               = "app-alb"
  internal           = false
  load_balancer_type = "application"
  subnets            = aws_subnet.public[*].id
}

# --- Data: RDS Postgres ---
resource "aws_db_subnet_group" "app" {
  name       = "app-db-subnet"
  subnet_ids = aws_subnet.public[*].id
}

resource "aws_db_instance" "app" {
  identifier               = "app-postgres"
  engine                   = "postgres"
  engine_version           = "15.5"
  instance_class           = "db.r6g.large"
  allocated_storage        = 100
  storage_encrypted        = true
  db_subnet_group_name     = aws_db_subnet_group.app.name
  multi_az                 = true
  backup_retention_period  = 7
  deletion_protection      = true
  performance_insights_enabled = true
}

# --- Object storage ---
resource "aws_s3_bucket" "media" {
  bucket = "app-media-${data.aws_caller_identity.current.account_id}"
}

resource "aws_s3_bucket" "logs" {
  bucket = "app-logs-${data.aws_caller_identity.current.account_id}"
}

resource "aws_s3_bucket" "backups" {
  bucket = "app-backups-${data.aws_caller_identity.current.account_id}"
}

data "aws_caller_identity" "current" {}

# --- DNS + edge ---
resource "aws_route53_zone" "primary" {
  name = "example.com"
}

resource "aws_route53_record" "alb" {
  zone_id = aws_route53_zone.primary.zone_id
  name    = "app.example.com"
  type    = "A"
  alias {
    name                   = aws_lb.app.dns_name
    zone_id                = aws_lb.app.zone_id
    evaluate_target_health = true
  }
}

# --- Auth ---
resource "aws_cognito_user_pool" "users" {
  name = "app-users"
  password_policy {
    minimum_length    = 12
    require_numbers   = true
    require_symbols   = true
    require_uppercase = true
  }
}

# --- Async work: Lambda triggered off S3 uploads ---
resource "aws_lambda_function" "thumbnail" {
  function_name = "media-thumbnail"
  runtime       = "nodejs20.x"
  handler       = "index.handler"
  filename      = "thumbnail.zip"
  role          = aws_iam_role.lambda.arn
  memory_size   = 1024
  timeout       = 30
}

resource "aws_iam_role" "lambda" {
  name = "media-thumbnail-role"
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Service = "lambda.amazonaws.com" }
      Action    = "sts:AssumeRole"
    }]
  })
}
