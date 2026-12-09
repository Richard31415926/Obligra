// Embed shared host scripts into Lightsail user data so bootstrap can run without a repository checkout.
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

const assetMarker = '# __PORTFOLIO_ASSETS__';
const bootstrapDelimiter = '__PORTFOLIO_BOOTSTRAP_SCRIPT__';

const assets = [
  { source: 'platform.compose.yml', target: '/opt/portfolio/platform.compose.yml', mode: '0640' },
  { source: 'Caddyfile', target: '/opt/portfolio/Caddyfile', mode: '0640' },
  { source: 'bin/deploy-app', target: '/opt/portfolio/bin/deploy-app', mode: '0750' },
  { source: 'bin/backup-postgres', target: '/opt/portfolio/bin/backup-postgres', mode: '0750' },
] as const;

export function buildSharedDemoUserData(): string {
  const assetsDirectory = resolve(__dirname, '../../../deploy/shared-host');
  const bootstrap = readFileSync(resolve(assetsDirectory, 'bootstrap.sh'), 'utf8');

  if (!bootstrap.includes(assetMarker)) {
    throw new Error(`Shared demo bootstrap is missing marker: ${assetMarker}`);
  }

  const assetCommands = assets.map(asset => {
    const content = readFileSync(resolve(assetsDirectory, asset.source));
    const encoded = content.toString('base64');
    return [
      `printf '%s' '${encoded}' | base64 --decode > '${asset.target}'`,
      `chmod ${asset.mode} '${asset.target}'`,
    ].join('\n');
  }).join('\n');

  const renderedBootstrap = bootstrap.replace(assetMarker, assetCommands);
  if (renderedBootstrap.includes(bootstrapDelimiter)) {
    throw new Error(`Shared demo bootstrap contains reserved delimiter: ${bootstrapDelimiter}`);
  }

  // Lightsail prepends its own /bin/sh initialization. Persist and invoke the
  // application bootstrap explicitly so Bash-only safety flags remain valid.
  return [
    `cat > /usr/local/sbin/portfolio-bootstrap <<'${bootstrapDelimiter}'`,
    renderedBootstrap,
    bootstrapDelimiter,
    'chmod 0700 /usr/local/sbin/portfolio-bootstrap',
    '/usr/bin/env bash /usr/local/sbin/portfolio-bootstrap',
  ].join('\n');
}
