# VolleyManager

VolleyManager is a web platform for organizing and managing volleyball tournaments.

The application is built as a modular monolith: one ASP.NET Core backend application with explicit business modules, plus a Next.js frontend. The primary UI language is Ukrainian.

## Features

- Tournament catalog and tournament detail pages.
- Team registration and tournament team management.
- Player management and team roster management.
- Match list, filtering, manual creation, editing, deletion, and score entry.
- Schedule generation for group matches and playoff templates.
- Playoff stages: 1/8, 1/4, semifinals, final, and 3rd-place match.
- Match rotation: swap two games in the schedule.
- Manual and date-based status updates for tournaments and matches.
- Match set scores and winners.
- Media/avatar upload support through S3-compatible storage.
- Demo data seed endpoint for local manual testing.

## Tech Stack

Backend:

- .NET 10
- ASP.NET Core
- EF Core
- PostgreSQL
- ASP.NET Core Identity
- Modular monolith architecture

Frontend:

- Next.js 15
- React 19
- TypeScript
- TanStack Query
- Tailwind CSS
- Radix/shadcn-style UI primitives
- lucide-react icons

Infrastructure:

- Docker Compose
- PostgreSQL
- MinIO
- Nginx reverse proxy

## Repository Layout

```text
backend/
  src/VolleyManager.Api/          ASP.NET Core composition root
  Modules/
    Auth/
    Matches/
    MediaFiles/
    Players/
    Tournaments/
    TournamentTeams/
  Shared/
    Core/
    Framework/
    SharedKernel/
  tests/VolleyManager.IntegrationTests/

frontend/
  src/app/                        Next.js app routes
  src/features/
  src/entities/
  src/shared/
  src/widgets/

nginx/
docker-compose.yml
```

## Quick Start With Docker

From the repository root:

```bash
docker compose up --build
```

The full application is exposed through Nginx:

- Web app: `http://localhost:8080`
- API through proxy: `http://localhost:8080/api`
- MinIO console: `http://localhost:9001`

Default local MinIO credentials:

```text
minioadmin / minioadmin
```

## Local Development

Start infrastructure:

```bash
docker compose up postgres minio
```

Run the backend:

```bash
dotnet restore backend/backend.slnx
dotnet run --project backend/src/VolleyManager.Api/VolleyManager.Api.csproj --launch-profile http
```

Backend default URL:

```text
http://localhost:5000
```

Run the frontend:

```bash
cd frontend
npm install
npm run dev
```

Frontend default URL:

```text
http://localhost:3000
```

If the frontend should call a different API URL, set:

```text
NEXT_PUBLIC_API_BASE_URL=http://localhost:5000/api
```

## Useful Local Endpoints

Backend documentation is available in development through Scalar:

```text
http://localhost:5000/scalar/v1
```

Health check:

```text
GET /health
```

Seed demo data in development:

```text
POST /dev/seed-demo-data?reset=true
```

The seed endpoint creates demo users, tournaments, teams, players, rosters, and matches for manual UI testing.

## Main API Areas

- `/api/auth`
- `/api/tournaments`
- `/api/tournament-teams`
- `/api/players`
- `/api/matches`
- `/api/media-files`

Notable match operations:

- `GET /api/matches`
- `POST /api/matches`
- `PUT /api/matches/{id}`
- `DELETE /api/matches/{id}`
- `PUT /api/matches/{id}/score`
- `PUT /api/matches/{id}/status`
- `POST /api/matches/generate`
- `PUT /api/matches/rotate`
- `POST /api/matches/sync-statuses`

`GET /api/matches` supports filtering by a single `tournamentId` or by CSV `tournamentIds`.

## Schedule Generation

Match generation creates:

- Group-stage round-robin matches.
- Optional playoff templates.
- Future placeholder games for playoff stages.
- Final and 3rd-place match templates.

Generated playoff templates can later be edited manually by assigning real teams, dates, courts, and statuses.

## Verification

Backend:

```bash
dotnet build backend/backend.slnx
dotnet test backend/backend.slnx
```

Run only match integration tests:

```bash
dotnet test backend/tests/VolleyManager.IntegrationTests/VolleyManager.IntegrationTests.csproj --filter FullyQualifiedName~Matches
```

Frontend:

```bash
cd frontend
npm run typecheck
npm run build
```

## Production

Use [docs/production-deployment-plan.md](docs/production-deployment-plan.md) as the deployment checklist.
Use `.env.production.example` only as a list of required variables; keep real production secrets outside git.

## Notes

- The .NET SDK version is pinned in `global.json`.
- Backend warnings are treated as errors.
- PostgreSQL runs on host port `5433` in Docker Compose.
- Local development may lock backend DLLs if `VolleyManager.Api` is running while building; stop the running API process before rebuilding if file-copy errors appear.
