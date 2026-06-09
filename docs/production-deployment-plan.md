# Production Deployment Plan

## Current Readiness Notes

- The app is a deployable modular monolith: one ASP.NET Core API, one Next.js frontend, PostgreSQL, S3-compatible object storage, and nginx.
- Production should not use committed local credentials from `appsettings.json`, `appsettings.Docker.json`, or `docker-compose.yml`.
- Production migrations are disabled by default through `Database:ApplyMigrationsOnStartup=false`; run migrations as a controlled release step.
- DataProtection keys must be persisted outside the API container so auth cookies survive restarts and rolling deploys.
- S3 bucket creation is disabled by default in `Production`; create buckets in infrastructure and grant the app limited access.

## Required Production Settings

Set these through the host secret manager, CI/CD variables, or an untracked environment file:

```text
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__VolleyManager=...
Database__ApplyMigrationsOnStartup=false
DataProtection__KeysPath=/var/lib/volleymanager/data-protection-keys
S3Options__Endpoint=...
S3Options__AccessKey=...
S3Options__SecretKey=...
S3Options__WithSsl=true
S3Options__InitializeBucketsOnStartup=false
API_BASE_URL=http://api:8080/api
NEXT_PUBLIC_API_BASE_URL=/api
```

Use `.env.production.example` as the variable checklist, not as a real secret file.

## Release Checklist

1. Build and test:

```bash
dotnet restore backend/backend.slnx
dotnet build backend/backend.slnx
dotnet test backend/backend.slnx
cd frontend
npm ci
npm run typecheck
npm run build
```

2. Build immutable images:

```bash
docker build -t volleymanager-api:<version> backend
docker build -t volleymanager-frontend:<version> frontend
```

3. Prepare infrastructure:

- PostgreSQL with daily backups and point-in-time recovery if available.
- Durable S3-compatible storage buckets: `videos`, `previews`, `avatars`, `documents`.
- Persistent volume or mounted secret-backed storage for DataProtection keys.
- HTTPS termination through Cloudflare, a load balancer, or nginx with certificates.

4. Run database migrations before replacing the running app:

```bash
dotnet ef database update --project backend/src/VolleyManager.Api/VolleyManager.Api.csproj
```

If you prefer containerized migrations, run a one-off API container with `Database__ApplyMigrationsOnStartup=true`, wait for success, then start normal production containers with it set back to `false`.

5. Deploy:

- Start PostgreSQL and object storage or point the app at managed services.
- Start the API with production secrets.
- Start the frontend with `API_BASE_URL` pointing at the API's internal service URL.
- Put nginx or the platform router in front of both services.

6. Verify after deploy:

```text
GET /health/live
GET /health/ready
GET /api/health/ready
```

Then verify login, tournament list, player profile, media avatar upload, match score update, and a public tournament page.

## Next Hardening Steps

- Replace local Docker Compose credentials with deployment-managed secrets.
- Add a CI pipeline that runs backend build/tests and frontend typecheck/build on every PR.
- Add structured request logging and error correlation IDs.
- Add backup restore rehearsal for PostgreSQL and object storage.
- Add rate limiting for auth endpoints and upload endpoints.
- Add API endpoint authorization audit before opening organizer/admin features publicly.
- Add smoke tests against the deployed `/health/ready`, `/tournaments`, login, and media upload flows.
