# Obligra Angular Client

This is the AWS reference client for Obligra. It provides permission-aware operations and management surfaces over the ASP.NET Core API.

## Architecture

- Angular 22 standalone components and lazy-loaded feature routes
- Signals for authenticated session state
- RxJS for API workflows and debounced server-side search
- Reactive Forms for authentication and review decisions
- Functional route guard and JWT/refresh-token interceptor
- Strict TypeScript and `OnPush` change detection
- Same-origin `/api` and `/health` proxying in development, Docker and CloudFront

Feature areas live under `src/app/features`; shared API contracts and platform services live under `src/app/core`.

## Development

Start PostgreSQL, Redis and the API from the repository root:

```bash
docker compose up -d postgres redis api
```

Then start Angular:

```bash
npm ci
npm start
```

Open `http://localhost:4200`. The development proxy targets `http://localhost:8081`.

Vite treats `#` as a URL fragment in filesystem paths. Use a checkout path without `#` for host-based development, or use the repository's Docker workflow, which is not affected by the host path name.

## Quality Checks

```bash
npm run build
npm test
```

The production output is written to `dist/angular/browser` and is published to private S3 by the AWS deployment workflow.
