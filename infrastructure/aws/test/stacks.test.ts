import { App } from 'aws-cdk-lib';
import { Match, Template } from 'aws-cdk-lib/assertions';
import { describe, expect, it } from 'vitest';
import { ObligraApplicationStack } from '../lib/application-stack.js';
import { ObligraFoundationStack } from '../lib/foundation-stack.js';

function createStacks() {
  const app = new App({ context: { stage: 'test', imageTag: 'test' } });
  const foundation = new ObligraFoundationStack(app, 'Foundation', { stageName: 'test' });
  const application = new ObligraApplicationStack(app, 'Application', { stageName: 'test', imageTag: 'test', foundation });
  return { foundation: Template.fromStack(foundation), application: Template.fromStack(application) };
}

describe('Obligra AWS architecture', () => {
  it('isolates persistent data and configures encrypted messaging', () => {
    const { foundation } = createStacks();
    foundation.resourceCountIs('AWS::RDS::DBInstance', 1);
    foundation.hasResourceProperties('AWS::SQS::Queue', { SqsManagedSseEnabled: true });
    foundation.hasResourceProperties('AWS::ElastiCache::ReplicationGroup', {
      AtRestEncryptionEnabled: true,
      TransitEncryptionEnabled: true,
    });
    for (const port of [5432, 6379, 8080]) {
      foundation.hasResourceProperties('AWS::EC2::SecurityGroupIngress', {
        IpProtocol: 'tcp',
        FromPort: port,
        ToPort: port,
        SourceSecurityGroupId: Match.anyValue(),
      });
    }
  });

  it('runs the API on Fargate behind CloudFront with autoscaling', () => {
    const { application } = createStacks();
    application.hasResourceProperties('AWS::ECS::Service', {
      LaunchType: 'FARGATE',
      DeploymentConfiguration: Match.objectLike({ DeploymentCircuitBreaker: { Enable: true, Rollback: true } }),
    });
    application.resourceCountIs('AWS::CloudFront::Distribution', 1);
    application.resourceCountIs('AWS::ApplicationAutoScaling::ScalingPolicy', 2);
  });
});
