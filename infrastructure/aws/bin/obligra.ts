#!/usr/bin/env node
// Wire the AWS reference stacks together for the selected deployment stage.
import 'source-map-support/register.js';
import { App } from 'aws-cdk-lib';
import { ObligraApplicationStack } from '../lib/application-stack.js';
import { ObligraFoundationStack } from '../lib/foundation-stack.js';

const app = new App();
const stageName = app.node.tryGetContext('stage') ?? 'demo';
const imageTag = app.node.tryGetContext('imageTag') ?? 'latest';
const environment = {
  account: process.env.CDK_DEFAULT_ACCOUNT,
  region: process.env.CDK_DEFAULT_REGION ?? process.env.AWS_REGION ?? 'ap-southeast-2',
};

const foundation = new ObligraFoundationStack(app, `Obligra-${stageName}-Foundation`, {
  env: environment,
  stageName,
  description: 'Obligra shared AWS networking, data, messaging and container foundations',
});

const application = new ObligraApplicationStack(app, `Obligra-${stageName}-Application`, {
  env: environment,
  stageName,
  imageTag,
  foundation,
  description: 'Obligra Angular and ASP.NET Core application delivery plane',
});
app.synth();
