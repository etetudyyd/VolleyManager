# VolleyManager

Web platform for organizing and managing volleyball tournaments.

## MVP

Current MVP includes:

- ASP.NET Core `TournamentService` microservice.
- Public tournament catalog.
- Tournament details with teams.
- Tournament schedule.
- Match details.
- Standings recalculated from confirmed match scores.
- Team registration endpoint with hosted-checkout placeholder.
- Next.js public frontend in Ukrainian.

## Backend

Requires the .NET SDK version pinned in `global.json`.

```bash
dotnet restore backend/backend.slnx
dotnet build backend/backend.slnx
dotnet run --project backend/TournamentService/src/TournamentService.Web
```

API routes:

- `GET /health`
- `GET /api/tournaments`
- `GET /api/tournaments/{slug}`
- `GET /api/tournaments/{slug}/schedule`
- `GET /api/tournaments/{slug}/standings`
- `GET /api/tournaments/{slug}/matches/{matchId}`
- `POST /api/registrations`
- `POST /api/matches/{matchId}/result`

OpenAPI is available in non-production environments at:

- `/openapi/v1.json`

## Frontend

```bash
cd frontend
npm install
npm run build
npm run dev
```

Set `NEXT_PUBLIC_API_BASE_URL` if the API is not running at `http://localhost:5000/api`.
