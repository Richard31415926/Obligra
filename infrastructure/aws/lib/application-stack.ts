import {
  CfnOutput,
  Duration,
  Fn,
  RemovalPolicy,
  Stack,
  StackProps,
  aws_cloudfront as cloudfront,
  aws_cloudfront_origins as origins,
  aws_ec2 as ec2,
  aws_ecs as ecs,
  aws_elasticloadbalancingv2 as elbv2,
  aws_iam as iam,
  aws_logs as logs,
  aws_s3 as s3,
} from 'aws-cdk-lib';
import { Construct } from 'constructs';
import { ObligraFoundationStack } from './foundation-stack.js';

export interface ObligraApplicationStackProps extends StackProps {
  stageName: string;
  imageTag: string;
  foundation: ObligraFoundationStack;
}

// Deploy the containerized API and Angular site on top of the foundation stack.
export class ObligraApplicationStack extends Stack {
  constructor(scope: Construct, id: string, props: ObligraApplicationStackProps) {
    super(scope, id, props);

    const logGroup = new logs.LogGroup(this, 'ApiLogs', {
      retention: logs.RetentionDays.ONE_MONTH,
    });
    const task = new ecs.FargateTaskDefinition(this, 'ApiTask', {
      cpu: 512,
      memoryLimitMiB: 1024,
    });
    // Grant the task the queue operations it uses instead of handing it general SQS access.
    props.foundation.eventQueue.grantSendMessages(task.taskRole);
    props.foundation.eventQueue.grant(task.taskRole, 'sqs:GetQueueAttributes');
    task.taskRole.addToPrincipalPolicy(new iam.PolicyStatement({
      actions: ['cloudwatch:PutMetricData'],
      resources: ['*'],
      conditions: { StringEquals: { 'cloudwatch:namespace': 'Obligra' } },
    }));

    const container = task.addContainer('Api', {
      image: ecs.ContainerImage.fromEcrRepository(props.foundation.apiRepository, props.imageTag),
      logging: ecs.LogDrivers.awsLogs({ logGroup, streamPrefix: 'api' }),
      environment: {
        ASPNETCORE_ENVIRONMENT: 'Production',
        ASPNETCORE_URLS: 'http://+:8080',
        DB_HOST: props.foundation.database.dbInstanceEndpointAddress,
        DB_PORT: props.foundation.database.dbInstanceEndpointPort,
        DB_NAME: 'obligra',
        DB_SSL: 'true',
        REDIS_HOST: props.foundation.redis.attrPrimaryEndPointAddress,
        REDIS_PORT: props.foundation.redis.attrPrimaryEndPointPort,
        REDIS_SSL: 'true',
        Messaging__Enabled: 'true',
        Messaging__Transport: 'AwsSqs',
        Messaging__Region: this.region,
        Messaging__QueueUrl: props.foundation.eventQueue.queueUrl,
        Jwt__Issuer: `obligra-${props.stageName}`,
        Jwt__Audience: 'obligra-angular',
        Seed__RunOnStartup: props.stageName === 'prod' ? 'false' : 'true',
        Cors__AllowedOrigins__0: 'https://placeholder.invalid',
      },
      // Resolve runtime credentials from Secrets Manager instead of embedding their values in the task definition.
      secrets: {
        DB_USERNAME: ecs.Secret.fromSecretsManager(props.foundation.database.secret!, 'username'),
        DB_PASSWORD: ecs.Secret.fromSecretsManager(props.foundation.database.secret!, 'password'),
        REDIS_PASSWORD: ecs.Secret.fromSecretsManager(props.foundation.redisAuthSecret),
        Jwt__SigningKey: ecs.Secret.fromSecretsManager(props.foundation.jwtSecret),
      },
      healthCheck: {
        command: ['CMD-SHELL', 'curl --fail --silent http://localhost:8080/health/live || exit 1'],
        interval: Duration.seconds(30),
        timeout: Duration.seconds(5),
        retries: 3,
        startPeriod: Duration.seconds(60),
      },
    });
    container.addPortMappings({ containerPort: 8080, protocol: ecs.Protocol.TCP });

    const service = new ecs.FargateService(this, 'ApiService', {
      cluster: props.foundation.cluster,
      taskDefinition: task,
      desiredCount: props.stageName === 'prod' ? 2 : 1,
      securityGroups: [props.foundation.taskSecurityGroup],
      vpcSubnets: { subnetType: ec2.SubnetType.PUBLIC },
      assignPublicIp: true,
      enableExecuteCommand: true,
      circuitBreaker: { rollback: true },
      minHealthyPercent: 100,
      maxHealthyPercent: 200,
    });
    const scaling = service.autoScaleTaskCount({ minCapacity: 1, maxCapacity: props.stageName === 'prod' ? 6 : 3 });
    scaling.scaleOnCpuUtilization('CpuScaling', { targetUtilizationPercent: 65, scaleInCooldown: Duration.seconds(120), scaleOutCooldown: Duration.seconds(60) });
    scaling.scaleOnMemoryUtilization('MemoryScaling', { targetUtilizationPercent: 70, scaleInCooldown: Duration.seconds(120), scaleOutCooldown: Duration.seconds(60) });

    const loadBalancer = new elbv2.ApplicationLoadBalancer(this, 'LoadBalancer', {
      vpc: props.foundation.vpc,
      internetFacing: true,
      securityGroup: props.foundation.loadBalancerSecurityGroup,
      vpcSubnets: { subnetType: ec2.SubnetType.PUBLIC },
    });
    // Reject requests by default; the API target rule below requires the expected origin header.
    const listener = loadBalancer.addListener('HttpListener', {
      port: 80,
      defaultAction: elbv2.ListenerAction.fixedResponse(403, { contentType: 'application/json', messageBody: '{"error":"CloudFront origin access required"}' }),
    });
    const originHeaderValue = Fn.join('-', [props.stageName, this.account, this.stackId]);
    listener.addTargets('ApiTargets', {
      port: 8080,
      protocol: elbv2.ApplicationProtocol.HTTP,
      targets: [service],
      priority: 10,
      conditions: [elbv2.ListenerCondition.httpHeader('x-obligra-origin', [originHeaderValue])],
      healthCheck: { path: '/health/live', healthyHttpCodes: '200', interval: Duration.seconds(30) },
      deregistrationDelay: Duration.seconds(30),
    });

    const apiOrigin = new origins.HttpOrigin(loadBalancer.loadBalancerDnsName, {
      protocolPolicy: cloudfront.OriginProtocolPolicy.HTTP_ONLY,
      customHeaders: { 'x-obligra-origin': originHeaderValue },
      connectionAttempts: 3,
      connectionTimeout: Duration.seconds(10),
    });
    // Rewrite frontend route URLs to the SPA entry point, but leave API, health and asset requests alone.
    const spaRewrite = new cloudfront.Function(this, 'SpaRewrite', {
      code: cloudfront.FunctionCode.fromInline(`function handler(event) {
  var request = event.request;
  if (request.uri.startsWith('/api/') || request.uri.startsWith('/health')) return request;
  if (!request.uri.includes('.')) request.uri = '/index.html';
  return request;
}`),
    });
    const isProduction = props.stageName === 'prod';
    const webBucket = new s3.Bucket(this, 'WebBucket', {
      blockPublicAccess: s3.BlockPublicAccess.BLOCK_ALL,
      encryption: s3.BucketEncryption.S3_MANAGED,
      enforceSSL: true,
      versioned: isProduction,
      autoDeleteObjects: !isProduction,
      removalPolicy: isProduction ? RemovalPolicy.RETAIN : RemovalPolicy.DESTROY,
    });
    // Give the client one HTTPS origin for static assets and API requests.
    const distribution = new cloudfront.Distribution(this, 'Distribution', {
      defaultRootObject: 'index.html',
      defaultBehavior: {
        origin: origins.S3BucketOrigin.withOriginAccessControl(webBucket),
        viewerProtocolPolicy: cloudfront.ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
        cachePolicy: cloudfront.CachePolicy.CACHING_OPTIMIZED,
        functionAssociations: [{ function: spaRewrite, eventType: cloudfront.FunctionEventType.VIEWER_REQUEST }],
      },
      additionalBehaviors: {
        // Route API calls separately and disable caching so authenticated responses are not shared.
        '/api/*': {
          origin: apiOrigin,
          viewerProtocolPolicy: cloudfront.ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
          allowedMethods: cloudfront.AllowedMethods.ALLOW_ALL,
          cachePolicy: cloudfront.CachePolicy.CACHING_DISABLED,
          originRequestPolicy: cloudfront.OriginRequestPolicy.ALL_VIEWER_EXCEPT_HOST_HEADER,
        },
        '/health*': {
          origin: apiOrigin,
          viewerProtocolPolicy: cloudfront.ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
          allowedMethods: cloudfront.AllowedMethods.ALLOW_GET_HEAD_OPTIONS,
          cachePolicy: cloudfront.CachePolicy.CACHING_DISABLED,
          originRequestPolicy: cloudfront.OriginRequestPolicy.ALL_VIEWER_EXCEPT_HOST_HEADER,
        },
      },
      enableLogging: false,
      priceClass: cloudfront.PriceClass.PRICE_CLASS_200,
    });

    new CfnOutput(this, 'ApplicationUrl', { value: `https://${distribution.distributionDomainName}` });
    new CfnOutput(this, 'CloudFrontDistributionId', { value: distribution.distributionId });
    new CfnOutput(this, 'LoadBalancerDnsName', { value: loadBalancer.loadBalancerDnsName });
    new CfnOutput(this, 'WebBucketName', { value: webBucket.bucketName });
  }
}
