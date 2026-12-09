# Shared Low-Cost Demo Architecture

Obligra keeps its ECS, RDS, ElastiCache, SQS and CloudFront deployment as the production reference architecture. The shared demo architecture is a separate cost-optimized runtime for portfolio traffic. It deliberately trades managed-service isolation and high availability for a fixed monthly bill and the ability to host applications written in .NET, Java, Node.js or any other containerized runtime.

## Architecture

```mermaid
flowchart LR
    Internet[Portfolio visitors] --> DNS[Wildcard or app DNS records]
    DNS --> IP[Lightsail static IPv4]
    IP --> Caddy[Caddy automatic HTTPS]

    Caddy --> Obligra[Obligra Angular + .NET API]
    Caddy --> Pedro[PEDro application]
    Caddy --> Other[Java / TypeScript projects]

    Obligra --> PG[(Shared PostgreSQL)]
    Pedro --> PG
    Other --> PG
    Obligra --> Redis[(Shared Redis)]

    subgraph Lightsail[One fixed-price Lightsail host]
        Caddy
        Obligra
        Pedro
        Other
        PG
        Redis
    end
```

The shared platform exposes only ports 80, 443 and SSH. PostgreSQL and Redis run on an internal Docker network and are not published on the host. Each application receives a dedicated PostgreSQL database, login and randomly generated password. Caddy routes each subdomain to a unique container network alias and obtains TLS certificates automatically.

## Cost profiles

| Bundle | Monthly list price | Capacity guidance |
| --- | ---: | --- |
| `small_3_2` | USD 12 | 2 GB RAM; one backend application plus static sites |
| `medium_3_2` | USD 24 | 4 GB RAM; recommended for several mixed-runtime portfolio applications |

The 4 GB plan includes 2 vCPUs, 80 GB SSD and up to 4 TB transfer. A static IPv4 attached to the instance has no separate charge. Optional automatic snapshots are disabled by default because snapshot storage is billed separately. DNS registration, optional Route 53 hosting and tax are not included.

Pricing is based on the official [Lightsail bundle table](https://docs.aws.amazon.com/lightsail/latest/userguide/amazon-lightsail-bundles.html). AWS documents attached static IPv4 addresses as free and charges for addresses left unattached; see [Lightsail static IP billing](https://docs.aws.amazon.com/lightsail/latest/userguide/amazon-lightsail-frequently-asked-questions-faq-billing-and-account-management.html#lightsail-faq-static-ip-price).

Practical capacity on the 4 GB plan is approximately two or three backend-heavy applications plus several static frontends. Java services should set a container memory limit and `JAVA_TOOL_OPTIONS=-XX:MaxRAMPercentage=70 -XX:+UseSerialGC`. Static TypeScript applications generally need only 64-128 MB behind Nginx. If every application is active and backend-heavy, use the 8 GB plan rather than allowing the host to swap continuously.

## One-time AWS setup

1. Create a Lightsail key pair named `portfolio-deploy` in `ap-southeast-2` and store its private key securely.
2. Redeploy `infrastructure/aws/github-oidc-role.yml` so the role trusts the `shared-demo` GitHub environment.
3. Create a GitHub environment named `shared-demo`.
4. Add `AWS_DEPLOY_ROLE_ARN` to that environment using the existing repository-scoped OIDC role ARN.
5. Run `Provision Shared Demo Host` with the `medium` size and the key pair name. The workflow resolves the active regional bundle ID at deployment time.
6. Wait for cloud-init to create `/var/lib/portfolio-bootstrap-complete`.

The equivalent local deployment is:

```bash
cd infrastructure/aws
npm ci
npx cdk deploy Portfolio-SharedDemoHost \
  --app "node --import tsx bin/shared-demo.ts" \
  --require-approval never \
  -c demoHostBundle=medium_3_2 \
  -c demoHostKeyPairName=portfolio-deploy
```

The instance and static IP use `Retain` deletion policies because they are shared by multiple repositories. Deleting the CloudFormation stack does not delete the host. Intentional teardown must be performed from the Lightsail console after backups and DNS have been reviewed.

## DNS

Create one A record per application or a wildcard record pointing to the stack's `StaticIpAddress` output:

```text
obligra.apps.example.com  A  <static-ip>
pedro.apps.example.com    A  <static-ip>
*.apps.example.com        A  <static-ip>
```

Using DNS from the existing registrar avoids another hosted-zone charge. Caddy issues and renews public certificates after the DNS record resolves to the server.

## Obligra GitHub configuration

Set these repository variables:

```text
SHARED_DEMO_ENABLED=true
SHARED_DEMO_HOST=<static-ip-or-hostname>
SHARED_DEMO_DOMAIN=obligra.apps.example.com
SHARED_DEMO_SSH_USER=ubuntu
```

Set these environment secrets in `shared-demo`:

```text
SHARED_DEMO_SSH_PRIVATE_KEY=<portfolio-deploy private key>
SHARED_DEMO_KNOWN_HOSTS=<verified ssh-keyscan output>
```

Verify the SSH fingerprint through the Lightsail browser terminal before storing `SHARED_DEMO_KNOWN_HOSTS`. Do not disable strict host checking.

New CDK hosts default to browser SSH only. If you explicitly open TCP 22 for deployments from changing networks, keep public-key authentication enabled, password and root login disabled, and security updates active. The public Obligra route serves the Angular client and proxies workflow requests; writes require a signed-in account with the appropriate backend permissions. Do not put real contracts or credentials in this seeded demo.

Account creation is invitation-only: an administrator shares a signed, email- and role-bound link expiring after 24 hours. The database unique email constraint makes redemption single-use. Invitation links are never logged by the application and must be sent privately. They cannot issue platform administrator accounts.

The Angular ingress enforces per-source and shared rate limits on API requests, with lower limits for sign-in and invitations. The per-source limits use a client address overwritten by Caddy on the private Docker network. Nginx also caps connection concurrency, body size and request durations. These measures bound application work; they do not guarantee availability under a volumetric attack or replace network-level mitigation.

The public login does not include preset credentials. Provision unique passwords privately for the accounts you want to use. Non-development seeding generates an unpublished, random password per account; it does not use the shared local-development password. Store demo credentials in a password manager and share only the lowest-privilege account needed for a demo.

The `Deploy Shared Demo` workflow builds multi-architecture .NET and Angular images, publishes them to GHCR, copies a release manifest over SSH, provisions the application's database on first deployment, performs a health-gated Compose rollout and reloads Caddy without restarting other projects. Database and JWT secrets are generated on the server and never stored in GitHub.

## Onboarding another repository

Each project needs four elements:

1. A production Dockerfile for each deployable process.
2. A Compose file that joins `portfolio-edge` for web ingress and `portfolio-data` only for services requiring PostgreSQL or Redis.
3. A unique edge alias such as `pedro-web`, referenced by a Caddy route file.
4. A deployment workflow that uploads `compose.yml`, `release.env` and `<slug>.caddy`, then calls `/opt/portfolio/bin/deploy-app <slug>`.

Runnable starting points for static TypeScript, Node.js API and Spring Boot/Java containers are provided in `deploy/shared-host/templates`. Each template follows the same edge/data network boundary and memory-budget conventions.

Use the standard runtime variables generated by `deploy-app`:

```text
APP_DB_NAME
APP_DB_USER
APP_DB_PASSWORD
JWT_SIGNING_KEY
REDIS_PASSWORD
```

For a static-only project, set `APP_DATABASE_ENABLED=false` in `release.env`; backend projects can omit it and receive a database by default. `APP_SLUG`, `APP_IMAGE`, `APP_DOMAIN` and any project-specific image tags belong in the non-secret release manifest.

Do not publish application, PostgreSQL or Redis ports directly. Only Caddy should bind host ports. Apply explicit `mem_limit`, CPU limits, health checks, `restart: unless-stopped` and `no-new-privileges` to every service.

## Operations

Useful commands from the host:

```bash
docker compose -f /opt/portfolio/platform.compose.yml --env-file /opt/portfolio/secrets/platform.env ps
docker compose --project-name obligra --env-file /opt/portfolio/apps/obligra/runtime.env --env-file /opt/portfolio/apps/obligra/release.env -f /opt/portfolio/apps/obligra/compose.yml ps
docker stats --no-stream
sudo /opt/portfolio/bin/backup-postgres
sudo tail -f /var/log/portfolio-backup.log
```

The host keeps seven days of compressed logical PostgreSQL backups on the local disk. This protects against application mistakes but not instance loss. Enable billable Lightsail snapshots or copy encrypted backups off-host if the environment starts storing non-demo data.

## Tradeoffs

The low-cost host is intentionally single-node and does not claim production high availability. A host failure affects every portfolio application. Shared PostgreSQL and Redis are resource-efficient but have a larger failure domain. These constraints are acceptable for portfolio demonstrations and are explicitly contrasted with the production reference architecture, where managed data services, service isolation, deployment rollback and multi-AZ controls are available.
