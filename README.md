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

## Architecture Diagrams

### Module Structure

```mermaid
flowchart TD
    API["VolleyManager.Api<br/>composition root"]
    Shared["Shared<br/>SharedKernel / Core / Framework"]
    Database[("PostgreSQL")]
    Storage[("S3-compatible storage<br/>MinIO / R2")]

    API --> Auth["Auth module"]
    API --> Tournaments["Tournaments module"]
    API --> Players["Players module"]
    API --> TournamentTeams["TournamentTeams module"]
    API --> Matches["Matches module"]
    API --> MediaFiles["MediaFiles module"]

    Auth --> Shared
    Tournaments --> Shared
    Players --> Shared
    TournamentTeams --> Shared
    Matches --> Shared
    MediaFiles --> Shared

    Auth --> AuthDb[("auth schema")]
    Tournaments --> TournamentsDb[("tournaments schema")]
    Players --> PlayersDb[("players schema")]
    TournamentTeams --> TeamsDb[("tournament_teams schema")]
    Matches --> MatchesDb[("matches schema")]
    MediaFiles --> MediaDb[("media_files schema")]
    MediaFiles --> Storage

    AuthDb --> Database
    TournamentsDb --> Database
    PlayersDb --> Database
    TeamsDb --> Database
    MatchesDb --> Database
    MediaDb --> Database
```

### Database Structure

The diagram shows current tables and logical cross-module references. Most modules store references to other modules as UUID values to keep module ownership explicit.

```mermaid
erDiagram
    AUTH_USERS {
        uuid id PK
        string email
        string first_name
        string last_name
        datetime created_at
        datetime updated_at
    }

    AUTH_ROLES {
        uuid id PK
        string name
    }

    AUTH_USER_ROLES {
        uuid user_id FK
        uuid role_id FK
    }

    TOURNAMENTS {
        uuid id PK
        string title
        string slug UK
        string description
        string status
        datetime starts_at
        datetime ends_at
        datetime registration_deadline
        int max_teams
        int max_players_per_team
        int max_groups_per_team
        string tournament_type
        decimal registration_fee
        datetime created_at
        datetime updated_at
        uint xmin
    }

    PLAYERS {
        uuid id PK
        uuid user_id UK
        string first_name
        string last_name
        date birth_date
        string position
        string gender
        int height_cm
        datetime created_at
        datetime updated_at
    }

    TOURNAMENT_TEAMS {
        uuid id PK
        uuid tournament_id
        string name
        uuid captain_player_id
        string status
        string payment_status
        datetime created_at
        datetime updated_at
    }

    TOURNAMENT_TEAM_PLAYERS {
        uuid id PK
        uuid tournament_id
        uuid tournament_team_id
        uuid player_id
        bool is_captain
        string tournament_position
        datetime created_at
    }

    TOURNAMENT_TEAM_JOIN_REQUESTS {
        uuid id PK
        uuid tournament_id
        uuid tournament_team_id
        uuid player_id
        string status
        datetime created_at
        datetime updated_at
    }

    MATCHES {
        uuid id PK
        uuid tournament_id
        uuid home_tournament_team_id
        uuid away_tournament_team_id
        datetime scheduled_at
        string court
        string stage
        int round_number
        int bracket_position
        string home_placeholder
        string away_placeholder
        string status
        int home_sets_won
        int away_sets_won
        uuid winner_tournament_team_id
        datetime created_at
        datetime updated_at
    }

    MATCH_SETS {
        uuid id PK
        uuid match_id FK
        int set_number
        int home_points
        int away_points
    }

    MEDIA_ASSETS {
        uuid id PK
        string asset_type
        string status
        jsonb media_data
        jsonb raw_key
        jsonb final_key
        string context
        uuid entity_id
        datetime created_at
        datetime updated_at
    }

    AUTH_USERS ||--o{ AUTH_USER_ROLES : has
    AUTH_ROLES ||--o{ AUTH_USER_ROLES : grants
    AUTH_USERS ||--o| PLAYERS : "owns profile"
    TOURNAMENTS ||--o{ TOURNAMENT_TEAMS : contains
    PLAYERS ||--o{ TOURNAMENT_TEAMS : captains
    TOURNAMENTS ||--o{ TOURNAMENT_TEAM_PLAYERS : scopes
    TOURNAMENT_TEAMS ||--o{ TOURNAMENT_TEAM_PLAYERS : has
    PLAYERS ||--o{ TOURNAMENT_TEAM_PLAYERS : joins
    TOURNAMENTS ||--o{ TOURNAMENT_TEAM_JOIN_REQUESTS : scopes
    TOURNAMENT_TEAMS ||--o{ TOURNAMENT_TEAM_JOIN_REQUESTS : receives
    PLAYERS ||--o{ TOURNAMENT_TEAM_JOIN_REQUESTS : requests
    TOURNAMENTS ||--o{ MATCHES : schedules
    TOURNAMENT_TEAMS ||--o{ MATCHES : "home team"
    TOURNAMENT_TEAMS ||--o{ MATCHES : "away team"
    TOURNAMENT_TEAMS ||--o{ MATCHES : winner
    MATCHES ||--o{ MATCH_SETS : records
    AUTH_USERS ||--o{ MEDIA_ASSETS : "avatar owner"
    TOURNAMENTS ||--o{ MEDIA_ASSETS : "avatar owner"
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

All controller requests use the standard `Envelope` response wrapper.

### Auth

Base route: `/api/auth`

| Method | Route | What it does |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Registers a new user and returns authentication data. |
| `POST` | `/api/auth/login` | Logs in an existing user and returns authentication data. |
| `POST` | `/api/auth/logout` | Logs out the current authenticated user. Requires authentication. |
| `GET` | `/api/auth/me` | Returns the current authenticated user profile and roles. Requires authentication. |
| `PUT` | `/api/auth/me` | Validates and returns the current user profile. First and last name are immutable after registration. Requires authentication. |

### Tournaments

Base route: `/api/tournaments`

| Method | Route | What it does |
| --- | --- | --- |
| `POST` | `/api/tournaments` | Creates a tournament. Requires the `Admin` role. |
| `GET` | `/api/tournaments` | Returns a paginated tournament list with query filters. |
| `GET` | `/api/tournaments/dictionary` | Returns a paginated lightweight tournament dictionary for selectors. |
| `GET` | `/api/tournaments/{slug}` | Returns tournament details by public slug. |
| `PUT` | `/api/tournaments/{id}` | Updates tournament details. Requires the `Admin` role. |
| `DELETE` | `/api/tournaments/{id}` | Deletes a tournament. Requires the `Admin` role. |
| `PUT` | `/api/tournaments/{id}/status` | Changes tournament status manually. Requires the `Admin` role. |
| `POST` | `/api/tournaments/sync-statuses` | Applies date-based tournament status changes and returns the number of changed records. Requires the `Admin` role. |

### Players

Base route: `/api/players`

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/players` | Returns a paginated player list with query filters. |
| `GET` | `/api/players/{id}` | Returns player details by id. |
| `GET` | `/api/players/me` | Returns the player profile linked to the current user. Requires authentication. |
| `POST` | `/api/players` | Creates a player profile. Requires the `Admin` role. |
| `PUT` | `/api/players/{id}` | Updates a player profile by id. Requires the `Admin` role. |
| `PUT` | `/api/players/me` | Updates the current user's player profile. Identity fields cannot be changed here. Requires authentication. |
| `DELETE` | `/api/players/{id}` | Deletes a player profile. Requires the `Admin` role. |

### Tournament Teams

Base route: `/api/tournament-teams`

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/tournament-teams/players/{playerId}/tournaments` | Returns tournaments where the player participated in at least one completed match. |
| `GET` | `/api/tournament-teams` | Returns a paginated list of tournament teams with tournament, search, status, sorting, and pagination filters. |
| `GET` | `/api/tournament-teams/tournaments/{tournamentId}/rosters` | Returns all team rosters for a tournament, including roster validation flags. |
| `POST` | `/api/tournament-teams` | Creates a tournament team. Normal users become the captain of their team; admins may specify a captain. Requires authentication. |
| `PUT` | `/api/tournament-teams/{teamId}` | Renames a team. Allowed for admins or the team captain. Requires authentication. |
| `PUT` | `/api/tournament-teams/{teamId}/payment-status` | Updates team payment status. Requires the `Admin` role. |
| `POST` | `/api/tournament-teams/{teamId}/players` | Adds a player to a team roster. Allowed for admins or the team captain. Requires authentication. |
| `DELETE` | `/api/tournament-teams/{teamId}` | Deletes a team with its roster and join requests. Requires the `Admin` role. |
| `DELETE` | `/api/tournament-teams/{teamId}/players/{playerId}` | Removes a player from a team roster. Allowed for admins or the team captain. Requires authentication. |
| `PUT` | `/api/tournament-teams/{teamId}/players/{playerId}/position` | Updates a player's tournament-specific roster position. Allowed for admins or the team captain. Requires authentication. |
| `POST` | `/api/tournament-teams/{teamId}/join-requests` | Creates a request for the current player to join a team. Requires authentication. |
| `GET` | `/api/tournament-teams/{teamId}/join-requests` | Returns join requests for a team. Allowed for admins or the team captain. Requires authentication. |
| `POST` | `/api/tournament-teams/join-requests/{requestId}/approve` | Approves a join request and adds the player to the roster. Allowed for admins or the team captain. Requires authentication. |
| `POST` | `/api/tournament-teams/join-requests/{requestId}/reject` | Rejects a join request. Allowed for admins or the team captain. Requires authentication. |
| `GET` | `/api/tournament-teams/notifications` | Returns team join-request notifications for the current player and teams they captain. Requires authentication. |

### Matches

Base route: `/api/matches`

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/matches` | Returns a paginated match list with filtering by `tournamentId`, CSV `tournamentIds`, status, sorting, and pagination. |
| `POST` | `/api/matches` | Creates a match manually. Requires the `Admin` role. |
| `POST` | `/api/matches/generate` | Generates group-stage and optional playoff matches from a tournament schedule request. Requires the `Admin` role. |
| `PUT` | `/api/matches/{id}/score` | Confirms or updates match set scores and winner. Requires the `Admin` role. |
| `PUT` | `/api/matches/{id}` | Updates match teams, scheduled time, and court. Requires the `Admin` role. |
| `PUT` | `/api/matches/{id}/status` | Changes match status manually. Requires the `Admin` role. |
| `DELETE` | `/api/matches/{id}` | Deletes a match. Requires the `Admin` role. |
| `PUT` | `/api/matches/rotate` | Swaps schedule data between two matches. Requires the `Admin` role. |
| `POST` | `/api/matches/sync-statuses` | Applies date-based match status changes and returns the number of changed records. Requires the `Admin` role. |

### Files

Base route: `/api/files`

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/files/avatars/users/{userId}` | Returns the current avatar metadata for a user. |
| `POST` | `/api/files/avatars/users/{userId}` | Uploads or replaces a user avatar from multipart form data. |
| `DELETE` | `/api/files/avatars/users/{userId}` | Deletes the current user avatar. |
| `GET` | `/api/files/avatars/tournaments/{tournamentId}` | Returns the current avatar metadata for a tournament. |
| `POST` | `/api/files/avatars/tournaments/{tournamentId}` | Uploads or replaces a tournament avatar from multipart form data. Requires the `Admin` role. |
| `DELETE` | `/api/files/avatars/tournaments/{tournamentId}` | Deletes the current tournament avatar. Requires the `Admin` role. |
| `POST` | `/api/files/upload` | Uploads a regular file from multipart form data and returns its media asset id. |
| `PUT` | `/api/files/upload/url/{id}` | Generates an upload URL for an existing media asset. |
| `GET` | `/api/files/download/{id}` | Returns a download URL or path for a media asset by id. |
| `GET` | `/api/files/download/url/{path}` | Generates a download URL for an object-storage path. |
| `GET` | `/api/files/download/urls` | Generates download URLs for multiple object-storage paths. |
| `GET` | `/api/files/{mediaAssetId}` | Returns metadata for one media asset. |
| `POST` | `/api/files/batch` | Returns metadata for multiple media assets. |
| `POST` | `/api/files/multipart/start` | Starts a multipart upload and returns upload session data. |
| `POST` | `/api/files/multipart/url` | Generates an upload URL for one multipart chunk. |
| `POST` | `/api/files/multipart/complete` | Completes a multipart upload. |
| `POST` | `/api/files/multipart/abort` | Aborts a multipart upload in object storage. |
| `POST` | `/api/files/multipart/cancel` | Cancels multipart upload tracking in the application. |
| `DELETE` | `/api/files/delete/{id}` | Deletes a media asset by id. |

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
