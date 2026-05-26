# CLAUDE.md

Architecture and development rules for VolleyManager.

This project is a web platform for organizing, managing, monitoring, and archiving volleyball tournaments. Keep the system simple, explicit, and focused on the MVP.

## Stack

- Backend: .NET 10, ASP.NET Core, C#.
- Architecture: modular monolith with Clean Architecture inside modules where useful.
- Application style: Vertical Slices for use cases.
- Database: PostgreSQL.
- Persistence: EF Core for writes, Dapper for read models and optimized queries.
- Frontend: Next.js, React, TypeScript, Feature-Sliced Design.
- Forms and validation: React Hook Form, Zod, FluentValidation.
- Styling: Tailwind CSS, shadcn/ui, lucide-react.
- Testing: xUnit, Testcontainers where useful, Vitest, Testing Library, Playwright.

SDK is pinned via `global.json`. NuGet versions are pinned in `backend/Directory.Packages.props` with Central Package Management.

Do not turn the MVP into microservices. One deployable backend application is the default.

## Product Scope

Primary UI language: Ukrainian.

Core users:

- Public visitor: browses tournaments, schedules, results, standings, teams, and match pages.
- Team representative: creates a team, manages roster, submits tournament applications, and pays registration fees.
- Referee or match secretary: enters match results from a mobile device.
- Tournament organizer: creates tournaments, manages applications, schedules matches, confirms results, and monitors standings.
- Super administrator: manages users, tournaments, settings, and moderation.

MVP capabilities:

- Public tournament catalog.
- SEO-friendly tournament pages.
- Team creation and roster management.
- Team registration for tournaments.
- Hosted registration fee checkout.
- Organizer dashboard.
- Manual match scheduling.
- Mobile-friendly result entry.
- Automatic winner detection from set scores.
- Automatic standings recalculation.
- Media upload for logos, player photos, and tournament assets.
- Excel archive import for already played tournaments.

Deferred unless explicitly requested:

- Full real-time live scoring.
- Advanced player statistics.
- PDF or Excel export.
- Dark theme.
- White-label branding.
- Mobile app.
- Complex multi-language support.

## Modular Monolith Architecture

Use one ASP.NET Core host with explicit business modules.

Recommended backend layout:

```text
backend/
  App/
    VolleyManager.Api/
      Program.cs
      Configuration/
  Modules/
    Identity/
      Contracts/
      Domain/
      Application/
      Infrastructure/
      Presentation/
    Tournaments/
      Contracts/
      Domain/
      Application/
      Infrastructure/
      Presentation/
    Matches/
      Contracts/
      Domain/
      Application/
      Infrastructure/
      Presentation/
  Shared/
    SharedKernel/
    Core/
    Framework/
```

Recommended modules:

- Identity.
- Tournaments.
- Teams.
- Registrations.
- Scheduling.
- Matches.
- Standings.
- Payments.
- Media.
- Notifications.
- ArchiveImport.

Dependency direction:

- `VolleyManager.Api` composes modules and owns host-level configuration.
- Module `Presentation` maps HTTP endpoints and references `Application` and `Contracts`.
- Module `Application` contains use cases, validators, interfaces, and orchestration.
- Module `Domain` contains entities, value objects, domain services, domain errors, and domain events.
- Module `Infrastructure` implements persistence, external providers, and module-specific infrastructure.
- Module `Contracts` contains DTOs only.
- `Domain` must not reference infrastructure, EF Core, ASP.NET Core, or another module's internals.

Cross-module rules:

- Prefer contracts, domain events, or application-level services over direct module-to-module data access.
- Do not query another module's tables from application code unless the dependency is intentional and documented.
- Keep shared code truly shared. Do not place module-specific business rules in `Shared`.
- Add abstractions only when they reduce real coupling or duplication.

## Backend Vertical Slices

Each use case should be easy to find and easy to delete.

A typical feature slice contains:

1. Request and response DTOs in `Contracts`.
2. Command or query record in `Application`.
3. FluentValidation validator.
4. Handler.
5. Endpoint mapping in `Presentation` or beside the slice if the project convention supports endpoint discovery.

Command structure:

```csharp
public sealed record CreateTournamentCommand(CreateTournamentRequest Request) : ICommand;

public sealed record UpdateTournamentCommand(
    Guid TournamentId,
    UpdateTournamentRequest Request) : ICommand;
```

Rules:

- Commands wrap request DTOs instead of duplicating fields.
- Route parameters sit next to the request DTO.
- User context comes from the authenticated user/session, not from client-provided request fields.
- Handlers unpack `command.Request` early and use explicit local variables when it improves readability.
- Endpoints stay thin: map input, call a handler, return the standardized result.
- Domain rules belong in domain/application code, not endpoints.

## Result And Error Handling

Expected failures return `Result<T, Error>` or `UnitResult<Error>`.

Do not throw for business errors such as validation failures, missing entities, conflicts, authorization failures, payment state mismatches, or invalid match scores.

Use stable error codes:

```csharp
public static class TournamentErrors
{
    public static Error NotFound(Guid tournamentId) =>
        Error.NotFound(
            "tournament.not_found",
            $"Tournament '{tournamentId}' was not found.");

    public static Error RegistrationClosed() =>
        Error.Validation(
            "tournament.registration_closed",
            "Registration for this tournament is closed.");
}
```

Rules:

- Error code is an API contract. Use lowercase dot-separated codes.
- Error message is user-facing and should be ready for Ukrainian UI translation.
- Use exceptions only for unexpected infrastructure failures or paths that must throw.
- Middleware should convert known exceptions into structured API responses.
- Validation errors should be structured and field-aware where practical.

## Domain Model

Use rich domain models for business-heavy areas: tournaments, registrations, matches, standings, payments, and archive imports.

Aggregates:

- Use private constructors for EF Core.
- Use static `Create(...)` factories when creation has rules.
- Keep invariants inside methods on the aggregate.
- Raise domain events for important in-process reactions.
- Use `Guid.CreateVersion7()` for new IDs.
- Use UTC timestamps in storage.

Example:

```csharp
public sealed class Tournament : Aggregate
{
    public Guid Id { get; private set; }
    public TournamentStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Tournament()
    {
    }

    public static Result<Tournament, Error> Create(DateTime nowUtc)
    {
        var tournament = new Tournament
        {
            Id = Guid.CreateVersion7(),
            Status = TournamentStatus.DRAFT,
            CreatedAtUtc = nowUtc
        };

        return tournament;
    }
}
```

Value objects:

- Use sealed records or sealed classes.
- Validate in static factories such as `Of(...)` or `Create(...)`.
- Trim and normalize input at the boundary.
- Keep length constants close to the value object or domain concept.

## Domain Rules

Important tournament statuses:

- `DRAFT`.
- `REGISTRATION_OPEN`.
- `REGISTRATION_CLOSED`.
- `IN_PROGRESS`.
- `COMPLETED`.
- `ARCHIVED`.

Important registration statuses:

- `DRAFT`.
- `SUBMITTED`.
- `PENDING_PAYMENT`.
- `APPROVED`.
- `REJECTED`.
- `CANCELLED`.

Important match statuses:

- `SCHEDULED`.
- `IN_PROGRESS`.
- `COMPLETED`.
- `POSTPONED`.
- `CANCELLED`.

Player positions:

- `SETTER`.
- `OUTSIDE_HITTER`.
- `OPPOSITE`.
- `MIDDLE_BLOCKER`.
- `LIBERO`.
- `UNIVERSAL`.

Default volleyball points:

- Win 3:0 or 3:1 gives 3 tournament points.
- Win 3:2 gives 2 tournament points.
- Loss 2:3 gives 1 tournament point.
- Loss 0:3 or 1:3 gives 0 tournament points.

Default standings sorting:

- Tournament points.
- Wins.
- Set difference.
- Point difference.
- Head-to-head result.

Match results and set scores are the source of truth. Stored standings are a read model/materialized projection, not the authority.

## Reads And Writes

Use a clear split between query and command paths.

Queries:

- Use Dapper for list/detail/read-model queries.
- Return DTOs directly.
- Write explicit SQL with explicit columns.
- Use pagination for public and admin lists.
- Keep SQL in the owning module.

Commands:

- Use EF Core and domain entities.
- Use module-specific repositories where useful.
- Persist through a transaction manager or unit-of-work boundary.
- Rely on database constraints for uniqueness and integrity.
- Map database constraint failures to structured errors.

Avoid generic repositories unless the codebase already uses them consistently and they remove real duplication.

Add specialized repository methods only when they encapsulate a real domain rule, batch operation, projection, count, aggregation, or optimized query.

## Database Conventions

- PostgreSQL is the primary database.
- Use `snake_case` table and column names.
- Use UUID primary keys, preferably version 7 UUIDs.
- Store timestamps in UTC.
- Display dates in Ukrainian locale and tournament timezone, usually `Europe/Kyiv`.
- Use optimistic concurrency for important aggregates.
- Keep migrations immutable once committed.
- Fix schema mistakes with new corrective migrations.
- Add indexes through EF configuration for simple indexes.
- Use raw SQL migrations for filtered/partial indexes if needed.

Enum convention:

- Store enums as strings.
- Use `UPPER_SNAKE_CASE` values consistently across C#, database, JSON, and TypeScript.
- Set enum defaults in domain constructors/factories, not through database defaults.

Recommended indexes:

- Tournament slug.
- Match tournament/date/status.
- Team registration tournament/team/status.
- Payment provider IDs.
- Public lookup fields.

## Transactions And Domain Events

Use transactions when one use case changes more than one aggregate, writes audit entries, or coordinates payments/imports/results.

Recommended command flow:

1. Validate input.
2. Load aggregates.
3. Execute domain methods.
4. Add audit entries or domain events.
5. Save changes once.
6. Return a result.

Domain events are in-process and should not imply a separate service or message broker. If async work becomes necessary later, use an outbox pattern inside the monolith before introducing external messaging.

## Payments

Use hosted checkout only. Never store card data.

Payment providers must be behind an interface:

```csharp
public interface IPaymentProvider
{
    Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(
        CreateCheckoutSessionRequest request,
        CancellationToken cancellationToken);

    Task<PaymentWebhookResult> HandleWebhookAsync(
        PaymentWebhookRequest request,
        CancellationToken cancellationToken);

    Task<PaymentStatusResult> GetPaymentStatusAsync(
        string providerPaymentId,
        CancellationToken cancellationToken);
}
```

Rules:

- Prefer WayForPay or Fondy for Ukraine-focused payments.
- Use Stripe Checkout only if the business entity can legally use Stripe.
- Always verify webhook signatures.
- Store webhook events.
- Process webhooks idempotently.
- Keep payment audit history.
- Never trust client-side payment status as final.

## Media

Do not store binary files in PostgreSQL.

Store metadata only:

- Bucket.
- Object key.
- File name.
- Content type.
- Size.
- Uploaded by.
- Created at.

Preferred storage:

- Cloudflare R2 for production.
- MinIO for local development if needed.

Validate content type, extension, size, and ownership on the server. Use signed URLs for private files if private media is added later.

## Archive Import

Excel archive import must be safe, previewable, and auditable.

Flow:

1. Upload `.xlsx`.
2. Parse on the backend.
3. Validate teams, matches, scores, dates, and standings.
4. Store validation errors.
5. Show preview in the UI.
6. Require explicit confirmation.
7. Create archived tournament data transactionally.
8. Store import job history.

For MVP, use one fixed template. Add column mapping later only if real tournament files require it.

Do not partially create archived data without a clear import job status and recovery path.

## Authorization

Prefer permission checks over direct role checks.

Endpoint rules:

- Public pages and public tournament data may allow anonymous access.
- Organizer actions require organizer permissions for the target tournament.
- Referee result entry requires assignment or explicit permission.
- Team management requires team ownership or elevated permission.
- Admin actions require admin permissions.

Never trust IDs from the client as proof of ownership. Load the resource and verify access.

Use constants for permissions:

```csharp
public static class Permissions
{
    public static class Tournaments
    {
        public const string MANAGE = "tournaments.manage";
    }
}
```

## Frontend Architecture

Use Feature-Sliced Design:

```text
src/
  app/
  pages/
  widgets/
  features/
  entities/
  shared/
```

Import direction:

- `app` can import from all lower layers.
- `pages` can import from `widgets`, `features`, `entities`, `shared`.
- `widgets` can import from `features`, `entities`, `shared`.
- `features` can import from `entities`, `shared`.
- `entities` can import from `shared`.
- `shared` imports nothing from upper layers.

Rules:

- No cross-slice imports within the same layer.
- Expose public APIs through `index.ts`.
- Keep server state in TanStack Query.
- Do not store server state in Zustand or Redux.
- Keep business logic out of JSX.
- Use generated API types from OpenAPI when possible.
- Centralize date, time, currency, status, role, permission, and validation labels.
- Keep all visible UI text Ukrainian.

Entity query pattern:

```typescript
export const tournamentDetailQueryOptions = (slug: string) =>
  queryOptions({
    queryKey: ["tournaments", slug, "detail"],
    queryFn: ({ signal }) => tournamentsApi.getDetail(slug, { signal }),
    select: (data) => data.result,
  });
```

Mutation pattern:

```typescript
export function useSubmitTeamRegistration() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (request: SubmitTeamRegistrationRequest) =>
      registrationsApi.submit(request),
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: ["registrations"] }),
  });
}
```

Frontend error rules:

- Do not display raw `error.message` directly.
- Use a shared `getErrorMessage(...)` helper.
- Map server validation errors to React Hook Form fields.
- Show loading, empty, error, disabled, and success states from the start.

React rules:

- Do not mutate objects or arrays in place.
- Prefer clear component boundaries over premature memoization.
- Use stable route constants instead of hard-coded paths.
- Use `import type` for type-only imports.

## Public Pages And UX

Public routes:

- `/tournaments`.
- `/tournaments/[slug]`.
- `/tournaments/[slug]/schedule`.
- `/tournaments/[slug]/standings`.
- `/tournaments/[slug]/matches/[matchId]`.
- `/teams/[teamId]`.

Public pages should have:

- Title.
- Description.
- Open Graph metadata.
- Canonical URL.
- Human-readable slug where applicable.

Admin pages must not be indexed.

UX priorities:

- Readable schedules.
- Clear match statuses.
- Fast score entry.
- Mobile-friendly referee flow.
- Dense but clean organizer dashboards.
- Public tournament pages that are easy to scan.
- Tables that remain usable on phones.

Do not invent a marketing landing page unless explicitly requested. The first screen should be useful, usually tournament discovery or the relevant dashboard.

## Code Quality

Analyzer stack:

- Built-in .NET analyzers with `AnalysisLevel=latest` and `AnalysisMode=All`.
- Roslynator.Analyzers.
- Meziantou.Analyzer.
- Microsoft.CodeAnalysis.BannedApiAnalyzers.
- AsyncFixer.
- SonarAnalyzer.CSharp.

Build rules:

- `TreatWarningsAsErrors=true`.
- `EnforceCodeStyleInBuild=true`.
- Nullable reference types enabled.
- Zero-warning build policy.
- Fix analyzer warnings instead of suppressing them.
- If suppression is necessary, keep it narrow and justify it.

Banned APIs:

- `Guid.NewGuid()` in production code: use `Guid.CreateVersion7()`.
- `Thread.Sleep`: use `Task.Delay`.
- `Console.Write*`: use `ILogger`.
- Raw `Exception(string)` for business errors: use Result/Error.

Naming:

- Private fields: `_camelCase`.
- Public constants: `UPPER_SNAKE_CASE`.
- Async methods: `Async` suffix.
- Boolean properties: `Is`, `Has`, `Can` prefixes.
- Prefer explicit names over short ambiguous names.

Formatting:

- 4-space indentation.
- UTF-8.
- File-scoped namespaces.
- `using` directives outside namespaces.
- Minimal global usings.

## Testing

Backend tests should cover:

- Domain rules.
- Standings calculation.
- Match result confirmation and audit.
- Registration approval flow.
- Payment webhook signature verification and idempotency.
- Excel import validation and confirmation.
- Important API endpoints.

Frontend tests should cover:

- Important forms.
- Complex widgets.
- Referee mobile result entry.
- Critical public pages.

Use Testcontainers for infrastructure integration tests when the behavior depends on PostgreSQL, object storage, or provider-like infrastructure. Docker must be running for those tests.

Critical flows:

- Submit team registration.
- Pay registration fee.
- Approve registration.
- Schedule match.
- Enter match result from mobile viewport.
- Recalculate standings.
- Import archived tournament from Excel.

## Configuration

Configuration priority:

1. Environment variables and secrets.
2. `appsettings.{Environment}.json`.
3. `appsettings.json`.

Rules:

- Secrets go to environment variables or a secret manager.
- Non-secret URLs and feature switches can live in appsettings.
- Business constants belong in domain/application code unless they are operational settings.
- Never commit secrets.
- Use `__` for environment variable nesting in ASP.NET Core.

## Deployment

Recommended MVP infrastructure:

- One ASP.NET Core application.
- PostgreSQL.
- Cloudflare R2 for object storage.
- Cloudflare DNS and CDN.
- Background jobs in-process or as one worker only if needed.
- Daily database backups.
- Offsite backup storage.

Avoid Redis, RabbitMQ, distributed tracing stacks, or extra workers until there is a clear reason.

## Common Commands

```bash
dotnet restore backend/backend.slnx
dotnet build backend/backend.slnx
dotnet test backend/backend.slnx
```

Frontend commands should follow the package manager already used by the project. Do not introduce a new package manager without agreement.

## Git Workflow

- Use conventional commits: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`, `ci:`.
- Keep changes scoped to the current feature.
- Do not mix unrelated refactors with feature work.
- Never commit secrets.
- Never delete or modify committed migrations; add corrective migrations.

## Post-Change Checklist

Backend:

- `dotnet build backend/backend.slnx` passes.
- Relevant tests pass.
- API contracts updated when endpoints change.
- Result/Error pattern used for expected failures.
- Authorization checked for protected operations.
- Migration added if schema changed.

Frontend:

- Build passes.
- Lint passes.
- FSD import direction respected.
- No raw `any` in application/domain-facing code.
- Loading, empty, error, disabled, and success states handled.

Both:

- No secrets in commits.
- Ukrainian UI text.
- Docs updated when domain model, module boundaries, or public contracts change.

