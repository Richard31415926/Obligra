import {
  CfnOutput,
  Duration,
  RemovalPolicy,
  Stack,
  StackProps,
  aws_ec2 as ec2,
  aws_ecr as ecr,
  aws_ecs as ecs,
  aws_elasticache as elasticache,
  aws_rds as rds,
  aws_secretsmanager as secretsmanager,
  aws_sqs as sqs,
} from 'aws-cdk-lib';
import { Construct } from 'constructs';

export interface ObligraFoundationStackProps extends StackProps {
  stageName: string;
}

// Provision shared networking, data stores and messaging separately from application releases.
export class ObligraFoundationStack extends Stack {
  readonly vpc: ec2.Vpc;
  readonly cluster: ecs.Cluster;
  readonly apiRepository: ecr.Repository;
  readonly database: rds.DatabaseInstance;
  readonly databaseSecurityGroup: ec2.SecurityGroup;
  readonly redisSecurityGroup: ec2.SecurityGroup;
  readonly taskSecurityGroup: ec2.SecurityGroup;
  readonly loadBalancerSecurityGroup: ec2.SecurityGroup;
  readonly redis: elasticache.CfnReplicationGroup;
  readonly redisAuthSecret: secretsmanager.Secret;
  readonly jwtSecret: secretsmanager.Secret;
  readonly eventQueue: sqs.Queue;

  constructor(scope: Construct, id: string, props: ObligraFoundationStackProps) {
    super(scope, id, props);
    const isProduction = props.stageName === 'prod';
    // Retain stateful production resources while allowing reference demo stages to be torn down.
    const removalPolicy = isProduction ? RemovalPolicy.RETAIN : RemovalPolicy.DESTROY;

    this.vpc = new ec2.Vpc(this, 'Vpc', {
      maxAzs: 2,
      natGateways: 0,
      subnetConfiguration: [
        { name: 'PublicApplication', subnetType: ec2.SubnetType.PUBLIC, cidrMask: 24 },
        { name: 'IsolatedData', subnetType: ec2.SubnetType.PRIVATE_ISOLATED, cidrMask: 24 },
      ],
    });

    this.loadBalancerSecurityGroup = new ec2.SecurityGroup(this, 'LoadBalancerSecurityGroup', {
      vpc: this.vpc,
      description: 'CloudFront origin load balancer boundary',
      allowAllOutbound: true,
    });
    this.loadBalancerSecurityGroup.addIngressRule(ec2.Peer.anyIpv4(), ec2.Port.tcp(80), 'CloudFront origin traffic');
    this.taskSecurityGroup = new ec2.SecurityGroup(this, 'TaskSecurityGroup', {
      vpc: this.vpc,
      description: 'Network boundary for Obligra ECS tasks',
      allowAllOutbound: true,
    });
    this.taskSecurityGroup.addIngressRule(this.loadBalancerSecurityGroup, ec2.Port.tcp(8080), 'Application load balancer to API');
    this.databaseSecurityGroup = new ec2.SecurityGroup(this, 'DatabaseSecurityGroup', {
      vpc: this.vpc,
      description: 'PostgreSQL access from Obligra tasks only',
      allowAllOutbound: false,
    });
    this.redisSecurityGroup = new ec2.SecurityGroup(this, 'RedisSecurityGroup', {
      vpc: this.vpc,
      description: 'Redis access from Obligra tasks only',
      allowAllOutbound: false,
    });
    // Allow persistence traffic from the API task security group rather than the public internet.
    this.databaseSecurityGroup.addIngressRule(this.taskSecurityGroup, ec2.Port.tcp(5432), 'ECS tasks to PostgreSQL');
    this.redisSecurityGroup.addIngressRule(this.taskSecurityGroup, ec2.Port.tcp(6379), 'ECS tasks to Redis');

    this.database = new rds.DatabaseInstance(this, 'Database', {
      engine: rds.DatabaseInstanceEngine.postgres({ version: rds.PostgresEngineVersion.of('17.6', '17') }),
      vpc: this.vpc,
      vpcSubnets: { subnetType: ec2.SubnetType.PRIVATE_ISOLATED },
      securityGroups: [this.databaseSecurityGroup],
      credentials: rds.Credentials.fromGeneratedSecret('obligra_admin'),
      databaseName: 'obligra',
      instanceType: ec2.InstanceType.of(ec2.InstanceClass.BURSTABLE4_GRAVITON, ec2.InstanceSize.MICRO),
      allocatedStorage: 20,
      maxAllocatedStorage: 100,
      storageEncrypted: true,
      multiAz: isProduction,
      backupRetention: Duration.days(isProduction ? 14 : 3),
      deletionProtection: isProduction,
      removalPolicy,
      publiclyAccessible: false,
      cloudwatchLogsExports: ['postgresql'],
      enablePerformanceInsights: true,
    });

    this.redisAuthSecret = new secretsmanager.Secret(this, 'RedisAuthSecret', {
      generateSecretString: { passwordLength: 40, excludePunctuation: true },
      removalPolicy,
    });
    const cacheSubnetGroup = new elasticache.CfnSubnetGroup(this, 'CacheSubnetGroup', {
      description: 'Obligra isolated Redis subnets',
      subnetIds: this.vpc.selectSubnets({ subnetType: ec2.SubnetType.PRIVATE_ISOLATED }).subnetIds,
    });
    this.redis = new elasticache.CfnReplicationGroup(this, 'Redis', {
      replicationGroupDescription: 'Obligra distributed cache',
      engine: 'redis',
      engineVersion: '7.1',
      cacheNodeType: 'cache.t4g.micro',
      numCacheClusters: isProduction ? 2 : 1,
      automaticFailoverEnabled: isProduction,
      atRestEncryptionEnabled: true,
      transitEncryptionEnabled: true,
      authToken: this.redisAuthSecret.secretValue.unsafeUnwrap(),
      cacheSubnetGroupName: cacheSubnetGroup.ref,
      securityGroupIds: [this.redisSecurityGroup.securityGroupId],
      snapshotRetentionLimit: isProduction ? 7 : 1,
    });
    this.redis.addResourceDependency(cacheSubnetGroup);

    // Keep messages that exceed the queue retry policy available for investigation.
    const deadLetterQueue = new sqs.Queue(this, 'EventDeadLetterQueue', {
      encryption: sqs.QueueEncryption.SQS_MANAGED,
      retentionPeriod: Duration.days(14),
    });
    this.eventQueue = new sqs.Queue(this, 'EventQueue', {
      encryption: sqs.QueueEncryption.SQS_MANAGED,
      visibilityTimeout: Duration.seconds(90),
      retentionPeriod: Duration.days(7),
      deadLetterQueue: { queue: deadLetterQueue, maxReceiveCount: 5 },
    });

    this.jwtSecret = new secretsmanager.Secret(this, 'JwtSigningSecret', {
      generateSecretString: { passwordLength: 64, excludePunctuation: true },
      removalPolicy,
    });
    this.apiRepository = new ecr.Repository(this, 'ApiRepository', {
      repositoryName: `obligra-${props.stageName}-api`,
      imageScanOnPush: true,
      lifecycleRules: [{ maxImageCount: 12, description: 'Retain recent deployable images' }],
      removalPolicy,
      emptyOnDelete: !isProduction,
    });
    this.cluster = new ecs.Cluster(this, 'Cluster', {
      vpc: this.vpc,
      containerInsightsV2: ecs.ContainerInsights.ENABLED,
    });

    new CfnOutput(this, 'ApiRepositoryUri', { value: this.apiRepository.repositoryUri });
    new CfnOutput(this, 'EventQueueUrl', { value: this.eventQueue.queueUrl });
  }
}
