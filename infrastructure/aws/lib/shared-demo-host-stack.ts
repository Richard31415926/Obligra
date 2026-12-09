import {
  CfnOutput,
  RemovalPolicy,
  Stack,
  StackProps,
  aws_lightsail as lightsail,
} from 'aws-cdk-lib';
import { Construct } from 'constructs';
import { buildSharedDemoUserData } from './shared-demo-user-data.js';

export interface SharedDemoHostStackProps extends StackProps {
  availabilityZone: string;
  blueprintId: string;
  bundleId: string;
  keyPairName?: string;
  enableAutomaticSnapshots?: boolean;
}

// Provide a lower-cost single-host option without deploying the managed production stack.
export class SharedDemoHostStack extends Stack {
  constructor(scope: Construct, id: string, props: SharedDemoHostStackProps) {
    super(scope, id, props);

    const publicWebPort = (port: number, protocol = 'tcp'): lightsail.CfnInstance.PortProperty => ({
      accessDirection: 'inbound',
      accessFrom: 'Anywhere (0.0.0.0/0)',
      accessType: 'Public',
      cidrs: ['0.0.0.0/0'],
      ipv6Cidrs: ['::/0'],
      fromPort: port,
      toPort: port,
      protocol,
    });

    const instance = new lightsail.CfnInstance(this, 'PortfolioHost', {
      instanceName: 'portfolio-shared-demo-host',
      availabilityZone: props.availabilityZone,
      blueprintId: props.blueprintId,
      bundleId: props.bundleId,
      keyPairName: props.keyPairName,
      userData: buildSharedDemoUserData(),
      addOns: props.enableAutomaticSnapshots
        ? [{
            addOnType: 'AutoSnapshot',
            status: 'Enabled',
            autoSnapshotAddOnRequest: { snapshotTimeOfDay: '16:00' },
          }]
        : undefined,
      networking: {
        ports: [
          {
            accessDirection: 'inbound',
            accessType: 'Public',
            cidrListAliases: ['lightsail-connect'],
            fromPort: 22,
            toPort: 22,
            protocol: 'tcp',
            commonName: 'SSH',
          },
          { ...publicWebPort(80), commonName: 'HTTP' },
          { ...publicWebPort(443), commonName: 'HTTPS' },
          publicWebPort(443, 'udp'),
        ],
      },
      tags: [
        { key: 'Application', value: 'PortfolioSharedDemoHost' },
        { key: 'Environment', value: 'demo' },
        { key: 'CostModel', value: 'shared-fixed-price' },
      ],
    });
    instance.applyRemovalPolicy(RemovalPolicy.RETAIN);

    const staticIp = new lightsail.CfnStaticIp(this, 'PortfolioStaticIp', {
      staticIpName: 'portfolio-shared-demo-ip',
      attachedTo: instance.ref,
    });
    staticIp.addResourceDependency(instance);
    staticIp.applyRemovalPolicy(RemovalPolicy.RETAIN);

    new CfnOutput(this, 'StaticIpAddress', {
      value: staticIp.attrIpAddress,
      description: 'Create wildcard or per-application DNS A records pointing to this address.',
    });
    new CfnOutput(this, 'InstanceName', { value: instance.ref });
    new CfnOutput(this, 'BundleId', { value: props.bundleId });
    new CfnOutput(this, 'EstimatedMonthlyComputeUsd', {
      value: props.bundleId.startsWith('small_') ? '12' : '24',
      description: 'Current list-price estimate; excludes optional snapshots, DNS and tax.',
    });
  }
}
