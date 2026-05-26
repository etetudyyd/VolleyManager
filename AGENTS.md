# AGENTS.md

## Project

VolleyManager is a web platform for organizing, managing, monitoring, and archiving volleyball tournaments.

The product must support public visitors, team representatives, referees or match secretaries, tournament organizers, and super administrators. The MVP focuses on public tournament pages, team registration, match scheduling, result entry, standings calculation, hosted payments, media uploads, and Excel archive import.

Primary UI language: Ukrainian.

## Architecture

Use a modular monolith.

The backend is deployed as one ASP.NET Core application, but the code is split into explicit business modules with clear boundaries. Do not introduce microservices for the MVP. The expected scale is about 1000 total users, not 1000 concurrent users, so operational simplicity matters more than distributed architecture.

Recommended backend stack:

- .NET 10, ASP.NET Core, C#.
- PostgreSQL as the primary database.
- EF Core for writes and persistence.
- Dapper for optimized read models and list/detail queries.
- REST API.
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
- Standings.
- Payments.
- Media.
- Notifications.
- ArchiveImport.

Each module owns its domain model, application use cases, persistence mapping, and intentional contracts. Application code must not reach directly into another module's tables or internals unless the dependency is explicit and accepted.

Prefer this layout inside the backend application:

```text
backend/
  App/
    VolleyManager.Api/
  Modules/
    Tournaments/
      Contracts/
      Domain/
      Application/
      Infrastructure/
      Presentation/
    Teams/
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

Dependency direction:

- `Api` references module `Presentation`/registration entry points and shared framework.
- Module `Presentation` references module `Application` and contracts.
- Module `Infrastructure` references module `Application` and `Domain`.
- Module `Application` references `Domain`, contracts, and shared core abstractions.
- Module `Domain` references only `SharedKernel`.
- Module `Contracts` contains DTOs only and must not contain business logic.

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

Use vertical slices for use cases.

A feature slice normally contains:

1. Request/response contract.
2. Command or query record.
3. Endpoint mapping.
4. Validator.
5. Handler.

Keep endpoints thin. Endpoints map HTTP input to a command/query, call the handler, and return the standardized response. Domain rules belong in domain or application code, not controllers/endpoints.

Use `CancellationToken` in all async backend operations.

Use FluentValidation for input validation. Validation errors should become structured API errors, not unhandled exceptions.

Use a Result pattern for expected business failures. Return errors such as validation, not found, conflict, authorization, and failure as values. Throw exceptions only for truly unexpected conditions or infrastructure paths that must throw.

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

Preferred object storage: Cloudflare R2. MinIO is acceptable for local development. Use signed URLs for private files if private media is added later.

Validate file type, size, and ownership on the server.

## Archive Import

The system must support importing already played tournaments from Excel files.

MVP import flow:

1. Upload `.xlsx`.
2. Parse the file on the backend.
3. Validate teams, matches, scores, dates, and standings.
4. Show preview and validation errors in the UI.
5. Require confirmation before creating archived tournament data.
6. Store import job history.

A fixed Excel template is acceptable for MVP. Add column mapping later only if real files require it.

Import must be auditable and repeat-safe. Do not partially create tournament data without a clear import job status.

## Frontend

Use only a web frontend for MVP. Do not build a mobile app.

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
- Do not implement dark theme in MVP, but keep colors as CSS variables.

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

For MVP live scoring, use periodic refetch or manual refresh. Design components so they can later be upgraded to SignalR without rewriting the UI.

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

Recommended MVP infrastructure:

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

