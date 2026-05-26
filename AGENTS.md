# AGENTS.md

## Project

VolleyManager is a web platform for organizing, managing, monitoring, and archiving volleyball tournaments.

The product must support public visitors, team representatives, referees or match secretaries, tournament organizers, and super administrators. The full product includes public tournament pages, team registration, match scheduling, result entry, standings calculation, hosted payments, media uploads, Excel archive import, statistics, live scoring, notifications, and exports.

Primary UI language: Ukrainian.

## Architecture

Use a modular monolith.

The backend is deployed as one ASP.NET Core application, while the code is split into explicit business modules with strong boundaries. Design modules so they can be extracted into microservices later if there is a real operational reason, but do not introduce microservice complexity up front.

Use the local `DirectoryService` project as a source of coding practices, not as a reason to split VolleyManager into distributed services.

Recommended backend stack:

- .NET 10, ASP.NET Core, C#.
- PostgreSQL as the primary database.
- EF Core for writes and persistence.
- Dapper for optimized read models and list/detail queries.
- REST API.
- In-process domain events for module integration where useful.
- Outbox pattern only when integration with external systems requires reliable async processing.
- Background jobs with Quartz.NET or Hangfire only when needed.
- SignalR only when live updates become necessary.

Recommended frontend stack:

- Next.js, React, TypeScript.
- Feature-Sliced Design.
- TanStack Query for server state.
- React Hook Form and Zod for forms.
- Tailwind CSS, shadcn/ui, lucide-react.
- Vitest, Testing Library, Playwright.

## Backend Modules

Start with these modules:

- Identity.
- Tournaments.
- Teams.
- Registrations.
- Scheduling.
- Matches.
- LiveScoring.
- Standings.
- Statistics.
- Payments.
- Media.
- Notifications.
- ArchiveImport.
- Export.

Each module owns its domain model, application use cases, persistence mapping, database schema, presentation endpoints, and intentional contracts. Application code must not reach directly into another module's infrastructure, DbContext, tables, or internals.

Prefer this backend layout:

```text
backend/
  App/
    VolleyManager.Api/

  Modules/
    Tournaments/
      Contracts/
      Domain/
      Application/
        Features/
      Infrastructure/
        Persistence/
        Integrations/
      Presentation/
        Endpoints/
      ModuleRegistration.cs

    Teams/
      Contracts/
      Domain/
      Application/
        Features/
      Infrastructure/
      Presentation/
        Endpoints/
      ModuleRegistration.cs

    Matches/
      Contracts/
      Domain/
      Application/
        Features/
      Infrastructure/
      Presentation/
        Endpoints/
      ModuleRegistration.cs

  Shared/
    SharedKernel/
    Core/
    Framework/
```

Dependency direction:

- `VolleyManager.Api` is the composition root. It registers modules, middleware, OpenAPI, auth, health checks, logging, and background jobs.
- `Presentation` references `Application`, `Contracts`, and Shared `Framework`.
- `Infrastructure` references `Application`, `Domain`, and Shared infrastructure abstractions.
- `Application` references `Contracts`, `Domain`, Shared `Core`, and Shared `SharedKernel`.
- `Domain` references only Shared `SharedKernel`.
- `Contracts` contains DTOs and module contracts only. It must not contain business logic.

`VolleyManager.Api` must not contain business logic, domain entities, EF Core mappings for module tables, standings calculations, payment logic, or Excel import logic.

`backend/Shared` is the platform foundation, analogous to the Shared service/folder in `DirectoryService`.
Use it before creating new cross-cutting abstractions:

- `SharedKernel`: `Error`, `Envelope`, common errors, exceptions, pagination primitives.
- `Core`: CQS contracts, command/query handler contracts, handler scanning, validation helpers, transaction abstractions, database helpers.
- `Framework`: `EndpointResult<T>`, endpoint response wrappers, exception middleware, OpenAPI helpers, logging helpers.

Modules should reference Shared projects instead of reimplementing envelopes, result wrappers, validation-to-error mapping, handler registration, middleware, or transaction primitives.
Only add to `Shared` when the code is genuinely reusable across modules and not tied to one business area.

Follow the local `DirectoryService` project style for backend implementation:

- HTTP endpoints live in each module's `Presentation/Endpoints`.
- Endpoints only map route/body/query data into commands or queries and return `EndpointResult<T>` or the project-standard response wrapper.
- Use cases live in each module's `Application/Features` folders as vertical slices.
- Contracts contain request/response DTOs used by endpoints and handlers.
- Domain contains entities, value objects, domain errors, and invariants.
- Infrastructure contains EF Core DbContext, entity configurations, module-specific repositories, Dapper queries, transaction manager implementation, external providers, background services, and migrations.
- Register application handlers and validators by assembly scanning.
- Register infrastructure dependencies separately.
- Each module exposes one DI entry point, usually `Add{ModuleName}Module(...)`, from `ModuleRegistration.cs`.
- Do not create hidden DI side effects. Module registration should be explicit and easy to find.

Preferred DI convention:

```csharp
public static class ModuleRegistration
{
    public static IServiceCollection AddTournamentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddTournamentsApplication();
        services.AddTournamentsInfrastructure(configuration);
        services.AddTournamentsPresentation();

        return services;
    }
}
```

`VolleyManager.Api` should call module registration methods explicitly:

```csharp
builder.Services.AddTournamentsModule(builder.Configuration);
builder.Services.AddTeamsModule(builder.Configuration);
builder.Services.AddMatchesModule(builder.Configuration);
```

Endpoint registration should also be explicit and discoverable. Prefer an endpoint contract such as `IEndpoint` from Shared `Framework` and module-level endpoint mapping:

```csharp
app.MapTournamentsEndpoints();
app.MapTeamsEndpoints();
app.MapMatchesEndpoints();
```

## Build And Tooling

The SDK is pinned in `global.json`. When changing .NET SDK versions, update `global.json`; do not rely on whatever SDK is installed on the host.

Common commands:

```bash
dotnet restore backend/backend.slnx
dotnet build backend/backend.slnx
dotnet test backend/backend.slnx
```

`backend/Directory.Build.props` is intentionally strict:

- Warnings are treated as errors.
- Nullable reference types are enabled.
- Code analysis is enabled.
- Analyzer rules should be fixed instead of suppressed.
- If a rule must be disabled, add a narrow justification near the configuration.

Central package management is enabled. Add package versions in `backend/Directory.Packages.props`, then reference packages in `.csproj` files without a `Version` attribute.

Use the banned API list in `backend/BannedSymbols.txt`. In particular:

- Use `Guid.CreateVersion7()` instead of `Guid.NewGuid()`.
- Use `Task.Delay(...)` instead of `Thread.Sleep(...)`.
- Use `ILogger` instead of `Console.Write*`.
- Do not throw raw `Exception(string)` for expected failures.

Naming and style:

- Public constants use `ALL_UPPER_SNAKE_CASE`.
- Private and internal fields use `_camelCase`.
- Prefer file-scoped namespaces.
- Keep `using` directives outside namespaces.
- Prefer explicit names over ambiguous short names.

Each new project should keep global usings minimal. Do not add broad global usings just for convenience.

## Application Style

Use CQS and vertical slices for use cases.

A feature slice normally contains:

1. Request/response contract.
2. Command or query record.
3. Endpoint.
4. FluentValidation validator.
5. Handler.
6. Optional mapper or read model.

Preferred feature layout:

```text
Application/
  Features/
    CreateTournament/
      CreateTournamentCommand.cs
      CreateTournamentCommandValidator.cs
      CreateTournamentHandler.cs
      CreateTournamentResponse.cs

    GetTournamentDetails/
      GetTournamentDetailsQuery.cs
      GetTournamentDetailsHandler.cs
      TournamentDetailsResponse.cs

Presentation/
  Endpoints/
    CreateTournamentEndpoint.cs
    GetTournamentDetailsEndpoint.cs
```

Commands change state. Queries read state. Do not put write logic in queries or read-model shaping in commands unless there is a narrow reason.

Keep endpoints thin. Endpoints map HTTP input to a command/query, call the handler, and return the standardized response. Domain rules belong in domain or application code, not controllers/endpoints.

Use `CancellationToken` in all async backend operations.

Use FluentValidation for input validation. Validation errors should become structured API errors, not unhandled exceptions.

Use a Result pattern for expected business failures. Return errors such as validation, not found, conflict, authorization, and failure as values. Throw exceptions only for truly unexpected conditions or infrastructure paths that must throw.

Prefer Shared CQS abstractions and result-returning handlers.

Command without response:

```csharp
public sealed record CreateTournamentCommand(...) : ICommand;

public sealed class CreateTournamentHandler
    : ICommandHandler<CreateTournamentCommand>
{
    public async Task<UnitResult<Error>> Handle(
        CreateTournamentCommand command,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Command with response:

```csharp
public sealed record CreateTournamentCommand(...) : ICommand;

public sealed class CreateTournamentHandler
    : ICommandHandler<CreateTournamentResponse, CreateTournamentCommand>
{
    public async Task<Result<CreateTournamentResponse, Error>> Handle(
        CreateTournamentCommand command,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Query with plain response:

```csharp
public sealed record GetTournamentsQuery(...) : IQuery;

public sealed class GetTournamentsHandler
    : IQueryHandler<GetTournamentsResponse, GetTournamentsQuery>
{
    public async Task<GetTournamentsResponse> Handle(
        GetTournamentsQuery query,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Query with expected not-found/conflict/failure result:

```csharp
public sealed record GetTournamentDetailsQuery(...) : IQuery;

public sealed class GetTournamentDetailsHandler
    : IQueryHandlerWithResult<TournamentDetailsResponse, GetTournamentDetailsQuery>
{
    public async Task<Result<TournamentDetailsResponse, Error>> Handle(
        GetTournamentDetailsQuery query,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

Use the existing Shared result/envelope/error primitives before adding a new result abstraction.

Return examples:

```csharp
return Error.Failure("database", "Failed to create tournament");
return UnitResult.Success<Error>();
return new CreateTournamentResponse(id);
```

## Domain Model Style

Use rich domain models for business-heavy modules.

Domain entities should protect their invariants:

- Do not create invalid aggregates.
- Do not expose public setters for business state.
- Do not put domain rules only in handlers or endpoints.
- Prefer value objects for meaningful concepts such as slugs, scores, money, tournament rules, and date ranges.
- Prefer explicit methods such as `OpenRegistration`, `CloseRegistration`, `ScheduleMatch`, `ConfirmResult`, and `CancelRegistration`.

Aggregate creation should go through factory methods such as `Create(...)`, not direct `new` from application code.

Example:

```csharp
public sealed class Tournament
{
    private Tournament()
    {
    }

    public static Result<Tournament> Create(
        TournamentTitle title,
        TournamentSlug slug,
        DateRange dates,
        Guid organizerUserId,
        TimeProvider timeProvider)
    {
        if (dates.StartsAt <= timeProvider.GetUtcNow())
        {
            return Error.Validation("tournament", "Tournament date is invalid");
        }

        return new Tournament(
            Guid.CreateVersion7(),
            title,
            slug,
            dates,
            organizerUserId);
    }
}
```

Private constructors are allowed for EF Core. Application code should use domain factories and domain methods.

Domain validation and FluentValidation are different layers:

- FluentValidation validates input shape and user-facing request rules.
- Domain validation protects invariants and must run regardless of transport or caller.
- Database constraints protect uniqueness and concurrency.

## Transactions

Use a transaction manager where a use case needs atomic writes, multiple repositories, outbox records, audit records, or consistency across several tables in the same module.

Do not wrap every query or trivial single-table read in an explicit transaction.

Command handlers that change important state should usually follow this shape:

1. Validate input with FluentValidation pipeline.
2. Load aggregate or read required state.
3. Call domain factory/methods.
4. Persist changes.
5. Add audit/outbox records where needed.
6. Commit through the transaction manager.
7. Return a Result value.

Map database constraint violations and concurrency conflicts to structured errors.

## Reads And Writes

Separate read and write paths.

Queries:

- Use Dapper through the current database connection or transaction manager.
- Return DTO/read models directly.
- Write SQL with explicit column names.
- Use pagination for public and admin lists.

Commands:

- Use domain entities, repositories where useful, and EF Core.
- Persist through a transaction manager or unit-of-work boundary.
- Enforce uniqueness with database unique indexes, not only pre-checks.
- Map database constraint violations to structured errors.

Do not create generic repositories unless the codebase already uses them consistently and they reduce real duplication. Prefer module-specific repository interfaces for aggregate access.

## Database

Use PostgreSQL.

Use UUID primary keys unless there is a strong reason not to. Prefer version 7 UUIDs for new records.

Store timestamps in UTC. Display dates and times with Ukrainian locale and the tournament timezone, usually `Europe/Kyiv`. Use 24-hour time.

Use optimistic concurrency for important aggregates:

- Tournament.
- Match.
- TeamRegistration.
- Payment.

Keep audit history for:

- Match result changes.
- Payment webhook processing.
- Registration approval or rejection.
- Important organizer actions.
- Archive import confirmation.

Recommended indexes:

- Tournament slug.
- Match tournament/date/status.
- Team registration tournament/team/status.
- Payment provider IDs.
- Public lookup fields.

Standings may be stored as a read model or materialized table, but confirmed match results and set scores are the source of truth.

## Domain Rules

### Slugs

A slug is a stable, human-readable URL identifier.

Example:

```text
/tournaments/kyiv-open-2026
```

`kyiv-open-2026` is the tournament slug.

Use slugs for public SEO-friendly pages where users may share links. Do not use slugs as primary keys. Store both `Id` and `Slug`: `Id` is the internal identity, `Slug` is the public URL identity.

Slug rules:

- Slugs must be unique within their public scope.
- Slugs should be lowercase.
- Slugs should use Latin letters, numbers, and hyphens.
- Slugs should not contain spaces.
- Slugs should not change after publication unless there is a redirect strategy.
- Generate slugs from title by default, but allow organizer/admin override where useful.

Important tournament statuses:

- Draft.
- RegistrationOpen.
- RegistrationClosed.
- InProgress.
- Completed.
- Archived.

Important registration statuses:

- Draft.
- Submitted.
- PendingPayment.
- Approved.
- Rejected.
- Cancelled.

Important match statuses:

- Scheduled.
- InProgress.
- Completed.
- Postponed.
- Cancelled.

Player positions:

- Setter.
- OutsideHitter.
- Opposite.
- MiddleBlocker.
- Libero.
- Universal.

Default volleyball standings points:

- Win 3:0 or 3:1 gives 3 tournament points.
- Win 3:2 gives 2 tournament points.
- Loss 2:3 gives 1 tournament point.
- Loss 0:3 or 1:3 gives 0 tournament points.

or

- Win 2:0 gives 3 tournament points.
- Win 2:1 gives 2 tournament points.
- Loss 1:2 gives 1 tournament point.
- Loss 0:2 gives 0 tournament points.

depends on amount of sets (sets amount must be optional).

Default standings sorting:

- Tournament points.
- Wins.
- Set difference.
- Point difference.
- Head-to-head result.

## Payments

Use hosted checkout. Never store card data.

Payment provider integration must be abstracted behind an interface similar to:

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

Prefer WayForPay or Fondy for Ukraine-focused payments. Stripe Checkout is acceptable only if the business entity can legally use Stripe.

Always verify webhook signatures. Store webhook events and process them idempotently.

## Media

Store only metadata in PostgreSQL:

- Bucket.
- Object key.
- File name.
- Content type.
- Size.
- Uploaded by.
- Created at.

Do not store binary files in PostgreSQL.

Preferred object storage for production: Cloudflare R2.

MinIO is acceptable and recommended for local development because it is S3-compatible and easy to run in Docker. MinIO can also be used in production if the deployment is intentionally self-hosted and the team accepts responsibility for backups, monitoring, storage durability, upgrades, and public delivery/CDN setup.

Keep the media module behind an object storage abstraction so switching between MinIO, Cloudflare R2, Backblaze B2, or AWS S3 does not affect application code.

Use signed URLs for private files if private media is added later.

Validate file type, size, and ownership on the server.

## Archive Import

The system must support importing already played tournaments from Excel files.

Initial import flow:

1. Upload `.xlsx`.
2. Parse the file on the backend.
3. Validate teams, matches, scores, dates, and standings.
4. Show preview and validation errors in the UI.
5. Require confirmation before creating archived tournament data.
6. Store import job history.

A fixed Excel template is acceptable for the first implementation. Add column mapping later only if real files require it.

Import must be auditable and repeat-safe. Do not partially create tournament data without a clear import job status.

## Frontend

Use only a web frontend. Do not build a mobile app unless it is explicitly requested later.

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

Frontend rules:

- Use strict TypeScript.
- Avoid `any` in application and domain-facing code.
- Generate API types from OpenAPI when possible.
- Use TanStack Query for server state.
- Do not store server state in Zustand or Redux.
- Use React Hook Form and Zod for forms.
- Keep business logic out of JSX.
- Use permission checks instead of direct role checks where possible.
- Centralize date, time, currency, status, role, and validation labels.
- Build loading, empty, error, disabled, and success states from the start.
- Do not implement dark theme initially, but keep colors as CSS variables.

Public pages should be server-rendered where practical and SEO-aware:

- `/tournaments`.
- `/tournaments/[slug]`.
- `/tournaments/[slug]/schedule`.
- `/tournaments/[slug]/standings`.
- `/tournaments/[slug]/matches/[matchId]`.
- `/teams/[teamId]`.

Each public page should have a proper title, description, Open Graph metadata, canonical URL, and human-readable slug where applicable.

Admin pages must not be indexed.

## UX Priorities

The product is a working tournament management interface, not a marketing site.

Prioritize:

- Readable schedules.
- Clear match statuses.
- Fast score entry.
- Mobile-friendly referee flow.
- Dense but clean organizer dashboards.
- Public tournament pages that are easy to scan.
- Tables that remain usable on phones.

The referee match control screen must be convenient on a smartphone.

For the first live scoring implementation, use periodic refetch or manual refresh. Design components so they can later be upgraded to SignalR without rewriting the UI.

Do not invent a landing page unless explicitly requested. The first screen should be useful, usually tournament discovery or the relevant dashboard.

Keep UI text in Ukrainian.

## Security

- Use HTTPS in production.
- Use secure cookies for auth where applicable.
- Validate all inputs server-side.
- Protect admin and organizer actions with authorization policies.
- Prefer permission checks over hard-coded role checks.
- Log security-relevant actions.
- Do not expose private object storage keys.
- Verify payment webhook signatures.
- Process webhooks idempotently.
- Validate uploaded file content type and size.

## Testing

Backend tests should cover:

- Domain rules.
- Standings calculation.
- Match result confirmation and audit.
- Registration approval flow.
- Payment webhook idempotency and signature handling.
- Excel import validation.
- Important API endpoints.

Frontend tests should cover:

- Important forms.
- Complex widgets.
- Referee mobile result entry.
- Critical public pages.

Critical flows:

- Submit team registration.
- Pay registration fee.
- Approve registration.
- Schedule match.
- Enter match result from mobile viewport.
- Recalculate standings.
- Import archived tournament from Excel.

Run relevant tests before considering a feature done. If tests cannot be run, say why.

## Deployment

Recommended initial infrastructure:

- One ASP.NET Core application.
- PostgreSQL.
- Cloudflare R2 for object storage.
- Cloudflare DNS and CDN.
- Background jobs in-process or as a separate worker.
- Daily database backups.
- Offsite backup storage.

Use Docker if it simplifies local development and deployment. Avoid adding Redis, message brokers, separate workers, or observability stacks until there is a clear need.

## Definition Of Done

A feature is done when:

- It satisfies the user-facing scenario.
- It respects module boundaries.
- It has server-side validation.
- It has authorization where required.
- It handles loading, empty, error, disabled, and success states in the UI.
- It has relevant tests for its risk level.
- Public pages are SEO-aware when applicable.
- Mobile behavior is checked for referee-facing flows.
- Payment and import features have auditability and idempotency where needed.
- `dotnet build` and relevant tests pass.
