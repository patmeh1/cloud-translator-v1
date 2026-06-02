# AWS serverless API — Terraform sample input for Cloud Translator.
# API Gateway + Lambda (Node 20) + DynamoDB, with SQS for async work and
# Cognito for end-user auth. Logs to CloudWatch.

terraform {
  required_version = ">= 1.5"
  required_providers {
    aws = { source = "hashicorp/aws", version = "~> 5.0" }
  }
}

provider "aws" {
  region = "us-west-2"
}

# --- DynamoDB single-table store ---
resource "aws_dynamodb_table" "main" {
  name           = "orders"
  billing_mode   = "PAY_PER_REQUEST"
  hash_key       = "pk"
  range_key      = "sk"

  attribute {
    name = "pk"
    type = "S"
  }
  attribute {
    name = "sk"
    type = "S"
  }

  point_in_time_recovery { enabled = true }
  server_side_encryption { enabled = true }
}

# --- SQS for async fulfillment ---
resource "aws_sqs_queue" "fulfillment" {
  name                       = "fulfillment"
  visibility_timeout_seconds = 60
  message_retention_seconds  = 1209600
}

resource "aws_sqs_queue" "fulfillment_dlq" {
  name = "fulfillment-dlq"
}

# --- Lambda handlers ---
resource "aws_lambda_function" "api" {
  function_name = "orders-api"
  runtime       = "nodejs20.x"
  handler       = "index.handler"
  filename      = "api.zip"
  role          = aws_iam_role.lambda.arn
  memory_size   = 512
  timeout       = 15

  environment {
    variables = {
      TABLE_NAME = aws_dynamodb_table.main.name
      QUEUE_URL  = aws_sqs_queue.fulfillment.url
    }
  }
}

resource "aws_lambda_function" "worker" {
  function_name = "orders-worker"
  runtime       = "nodejs20.x"
  handler       = "index.handler"
  filename      = "worker.zip"
  role          = aws_iam_role.lambda.arn
  memory_size   = 1024
  timeout       = 60
}

resource "aws_lambda_event_source_mapping" "sqs_to_worker" {
  event_source_arn = aws_sqs_queue.fulfillment.arn
  function_name    = aws_lambda_function.worker.function_name
  batch_size       = 10
}

# --- API Gateway ---
resource "aws_apigatewayv2_api" "main" {
  name          = "orders"
  protocol_type = "HTTP"
}

resource "aws_apigatewayv2_integration" "api" {
  api_id                 = aws_apigatewayv2_api.main.id
  integration_type       = "AWS_PROXY"
  integration_uri        = aws_lambda_function.api.invoke_arn
  payload_format_version = "2.0"
}

resource "aws_apigatewayv2_route" "any" {
  api_id    = aws_apigatewayv2_api.main.id
  route_key = "ANY /{proxy+}"
  target    = "integrations/${aws_apigatewayv2_integration.api.id}"
}

resource "aws_apigatewayv2_stage" "default" {
  api_id      = aws_apigatewayv2_api.main.id
  name        = "$default"
  auto_deploy = true
}

# --- Auth ---
resource "aws_cognito_user_pool" "users" {
  name = "orders-users"
}

# --- IAM ---
resource "aws_iam_role" "lambda" {
  name = "orders-lambda-role"
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Service = "lambda.amazonaws.com" }
      Action    = "sts:AssumeRole"
    }]
  })
}
