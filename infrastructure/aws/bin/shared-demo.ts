#!/usr/bin/env node
// Select shared-host sizing and settings from CDK context before creating the stack.
import 'source-map-support/register.js';
import { App } from 'aws-cdk-lib';
import { SharedDemoHostStack } from '../lib/shared-demo-host-stack.js';

const app = new App();
const region = process.env.CDK_DEFAULT_REGION ?? process.env.AWS_REGION ?? 'ap-southeast-2';
const account = process.env.CDK_DEFAULT_ACCOUNT;
const bundleId = app.node.tryGetContext('demoHostBundle') ?? 'medium_3_2';
const blueprintId = app.node.tryGetContext('demoHostBlueprint') ?? 'ubuntu_24_04';
const availabilityZone = app.node.tryGetContext('demoHostAvailabilityZone') ?? `${region}a`;
const keyPairName = app.node.tryGetContext('demoHostKeyPairName');
const enableAutomaticSnapshots = app.node.tryGetContext('demoHostSnapshots') === 'true';

new SharedDemoHostStack(app, 'Portfolio-SharedDemoHost', {
  env: { account, region },
  description: 'Fixed-price Lightsail host shared by low-traffic portfolio applications',
  availabilityZone,
  blueprintId,
  bundleId,
  keyPairName,
  enableAutomaticSnapshots,
});

app.synth();
