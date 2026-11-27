# AWS Deployment Runbook

Obligra's AWS reference deployment targets `ap-southeast-2` and uses AWS CDK to provision a two-AZ VPC, ECS Fargate, an Application Load Balancer, RDS PostgreSQL 17, ElastiCache Redis 7, SQS with a dead-letter queue, ECR, Secrets Manager, S3 and CloudFront.

The deployment workflow uses GitHub Actions OIDC. No long-lived AWS access key is stored in GitHub.

## Prerequisites

- An AWS account with permission to bootstrap CDK and create the one-time GitHub OIDC role
- AWS CLI v2 authenticated to the target account
- Node.js 24 and npm
- Docker with `linux/amd64` build support
- Repository environments named `demo` and optionally `prod`

## One-time account bootstrap

Confirm the target account before creating resources:

```bash
aws sts get-caller-identity
export AWS_REGION=ap-southeast-2
export AWS_ACCOUNT_ID=$(aws sts get-caller-identity --query Account --output text)
```

Bootstrap CDK:

```bash
cd infrastructure/aws
npm ci
npx cdk bootstrap "aws://${AWS_ACCOUNT_ID}/${AWS_REGION}"
```

Create the repository-scoped OIDC deployment role:

```bash
aws cloudformation deploy \
  --region "$AWS_REGION" \
  --stack-name obligra-github-oidc \
  --template-file github-oidc-role.yml \
  --capabilities CAPABILITY_NAMED_IAM \
  --parameter-overrides \
    GitHubOwner=Richard31415926 \
    GitHubRepository=Obligra
```

Read the role ARN:

```bash
aws cloudformation describe-stacks \
  --region "$AWS_REGION" \
  --stack-name obligra-github-oidc \
  --query "Stacks[0].Outputs[?OutputKey=='DeploymentRoleArn'].OutputValue" \
  --output text
```

Add that value as the `AWS_DEPLOY_ROLE_ARN` environment variable in the GitHub `demo` and `prod` environments.

## Automated deployment

Run the `Deploy AWS` workflow from GitHub Actions and select `demo` or `prod`. A push to `main` that changes the API, Angular client, AWS CDK code or deployment workflow also deploys the `demo` stage.

The workflow performs these steps:

1. Assumes the AWS deployment role through GitHub OIDC.
2. Deploys the foundation stack.
3. Builds and scans the ASP.NET Core container in ECR.
4. Deploys the Fargate application stack with deployment rollback enabled.
5. Builds Angular in production mode.
6. Publishes immutable assets to private S3 and invalidates CloudFront.

The CloudFront application URL is written to the workflow summary.

## Manual validation

```bash
curl "https://<cloudfront-domain>/health"
curl "https://<cloudfront-domain>/health/ready"
```

Sign in with `admin@obligra.demo` and `Obligra!2026` only in the `demo` stage. Production has seed data disabled.

## Security and availability controls

- RDS and Redis have no public endpoints and run in isolated subnets.
- Security groups restrict RDS and Redis ingress to the ECS task security group.
- The ALB default action returns `403`; CloudFront reaches the API through a custom origin header.
- CloudFront and private S3 provide same-origin Angular and API delivery.
- RDS storage, Redis at-rest storage and SQS messages are encrypted.
- Database, Redis and JWT credentials are generated and injected from Secrets Manager.
- ECS uses least-privilege task permissions for SQS and CloudWatch metrics.
- Fargate health checks, autoscaling and deployment circuit-breaker rollback are enabled.
- The `prod` stage enables two API tasks, Multi-AZ RDS, Redis failover, longer backups and retain policies.

## Cost control

RDS, ElastiCache, ALB and Fargate incur ongoing charges. Use the `demo` stage for interview demonstrations and destroy it when it is no longer needed:

```bash
cd infrastructure/aws
npx cdk destroy Obligra-demo-Application Obligra-demo-Foundation -c stage=demo
```

Do not destroy `prod` without first validating retained data and backup requirements.
