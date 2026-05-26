# AGENTS.md

## Project

Web platform for organizing, managing, monitoring, and archiving volleyball tournaments.

The product must support tournament organizers, team representatives, referees, and public visitors. The MVP focuses on public tournament pages, team registration, match scheduling, result entry, standings calculation, payments, and archive import from Excel.

Primary language of the UI: Ukrainian.

## Product Scope

### Core Users

- Public visitor: browses tournaments, schedules, results, standings, teams, and match pages.
- Team representative: creates a team, manages roster, submits tournament applications, and pays registration fees.
- Referee or match secretary: opens assigned matches and enters results from a mobile device.
- Tournament organizer: creates tournaments, manages applications, schedules matches, confirms results, and monitors standings.
- Super administrator: manages users, tournaments, settings, and moderation.

### MVP Features

- Public tournament catalog.
- SEO-friendly public tournament pages.
- Tournament overview, schedule, results, standings, teams, and match details.
- User registration and external authentication.
- Team creation and roster management.
- Team application to a tournament.
- Registration fee payment through hosted checkout.
- Organizer dashboard.
- Manual match scheduling.
- Mobile-friendly result entry.
- Automatic winner detection from set scores.
- Automatic standings recalculation.
- Media upload for team logos, player photos, and tournament assets.
- Excel import for already played tournaments to populate the archive.

### Deferred Features

- Full real-time live scoring.
- Advanced player statistics.
- PDF or Excel export.
- Dark theme.
- White-label organizer branding.
- Mobile app.
- Complex multi-language support.

## Architecture

Use a modular monolith.

The system should be deployed as one application, while code is separated into explicit business modules with clear boundaries.

Recommended backend style:

- .NET 10.
- ASP.NET Core.
- C#.
- Modular monolith.
- DDD for business-heavy areas.
- Clean Architecture inside modules where useful.
- Vertical Slices for application use cases.
- PostgreSQL as the primary database.
- EF Core as ORM.
- REST API.
- SignalR only when live updates become necessary.
- Background jobs with Hangfire or Quartz.NET.

Avoid microservices for the MVP. The expected user base is about 1000 total users, not 1000 concurrent users, so operational simplicity is more valuable than distributed complexity.

## Backend Modules

Suggested modules:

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

Each module should expose only intentional contracts to other modules. Avoid direct cross-module data access from application code unless it is explicitly accepted by the architecture.

## Domain Model

### Identity

- User.
- Role.
- ExternalLogin.
- Permission.

Use ASP.NET Core Identity or a compatible identity model. External login providers should include email-based authentication and may include Google and Microsoft.

### Tournament Management

- Tournament.
- TournamentSettings.
- TournamentGroup.
- Venue.
- TournamentStatus.
- TournamentFormat.
- PointsRules.
- TiebreakerRules.

Important statuses:

- Draft.
- RegistrationOpen.
- RegistrationClosed.
- InProgress.
- Completed.
- Archived.

### Teams

- Team.
- Player.
- PlayerPosition.
- TeamLogo.

Player positions:

- Setter.
- OutsideHitter.
- Opposite.
- MiddleBlocker.
- Libero.
- Universal.

### Registrations

- TeamRegistration.
- RegistrationStatus.
- ApprovalDecision.

Important registration statuses:

- Draft.
- Submitted.
- PendingPayment.
- Approved.
- Rejected.
- Cancelled.

### Matches

- Match.
- MatchSet.
- MatchResult.
- MatchStatus.
- MatchStage.
- ResultAuditEntry.

Important match statuses:

- Scheduled.
- InProgress.
- Completed.
- Postponed.
- Cancelled.

The source of truth for results is match data and set scores. Standings should be recalculated from confirmed match results.

### Standings

- StandingRow.
- StandingRules.
- PointsRule.
- TiebreakerRule.

Standings may be stored as a read model or materialized table. Do not treat stored standings as the only source of truth.

Default volleyball scoring rules:

- Win 3:0 or 3:1 gives 3 tournament points.
- Win 3:2 gives 2 tournament points.
- Loss 2:3 gives 1 tournament point.
- Loss 0:3 or 1:3 gives 0 tournament points.

Default sorting:

- Tournament points.
- Wins.
- Set difference.
- Point difference.
- Head-to-head result.

### Payments

- Payment.
- PaymentStatus.
- PaymentPurpose.
- PaymentProvider.
- PaymentWebhookEvent.

Payment statuses:

- Pending.
- Paid.
- Failed.
- Cancelled.
- Refunded.

Use hosted checkout. Do not store card data.

Payment provider should be abstracted behind an interface such as:

```csharp
public interface IPaymentProvider
{
    Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(CreateCheckoutSessionRequest request, CancellationToken cancellationToken);
    Task<PaymentWebhookResult> HandleWebhookAsync(PaymentWebhookRequest request, CancellationToken cancellationToken);
    Task<PaymentStatusResult> GetPaymentStatusAsync(string providerPaymentId, CancellationToken cancellationToken);
}
```

Recommended providers for the initial implementation:

- WayForPay or Fondy for Ukraine-focused payments.
- Stripe Checkout only if the business entity can legally use Stripe.

Always verify webhook signatures. Store webhook events and process them idempotently.

### Media

- MediaAsset.
- StorageObjectKey.
- ContentType.

Recommended object storage: Cloudflare R2.

Reasons:

- S3-compatible API.
- Good fit for team logos, player photos, tournament documents, and public media.
- No egress fee model is attractive for public assets.
- Works well with Cloudflare DNS and CDN.

Alternatives:

- Backblaze B2 for low-cost storage.
- AWS S3 for mature AWS-native infrastructure.
- MinIO for local development or self-hosting.

In the database, store only metadata:

- Bucket.
- Object key.
- File name.
- Content type.
- Size.
- Uploaded by.
- Created at.

Do not store binary files in PostgreSQL.

### Archive Import

- ImportJob.
- ImportFile.
- ImportRow.
- ImportValidationError.
- ImportedTournamentMapping.

The system must support importing already played tournaments from Excel files.

Recommended import flow:

- Upload `.xlsx`.
- Parse the file on the backend.
- Validate teams, matches, scores, dates, and standings.
- Show preview and validation errors in the UI.
- Require confirmation before creating archived tournament data.
- Store import job history.

For MVP, a fixed Excel template is acceptable. Later, add column mapping for files from different sources.

## Database Guidance

Use PostgreSQL.

Use UUID primary keys unless there is a strong reason not to.

Use UTC timestamps in storage. Display dates and times in Ukrainian locale and the tournament timezone, usually `Europe/Kyiv`.

Use optimistic concurrency for important aggregates such as Tournament, Match, TeamRegistration, and Payment.

Keep audit history for:

- Match result changes.
- Payment webhook processing.
- Registration approval or rejection.
- Important organizer actions.

Recommended tables:

- users.
- external_logins.
- roles.
- user_roles.
- tournaments.
- tournament_settings.
- tournament_groups.
- venues.
- teams.
- players.
- team_registrations.
- matches.
- match_sets.
- match_result_audit.
- standings.
- payments.
- payment_webhook_events.
- media_assets.
- notifications.
- news_posts.
- import_jobs.
- import_job_rows.
- import_validation_errors.

## Frontend

Use only web frontend. No mobile app in MVP.

Recommended stack:

- Next.js.
- React.
- TypeScript.
- Feature-Sliced Design.
- TanStack Query.
- React Hook Form.
- Zod.
- Tailwind CSS.
- shadcn/ui.
- lucide-react.
- Playwright.
- Vitest.
- Testing Library.

### Frontend Architecture

Use Feature-Sliced Design.

Suggested structure:

```text
src/
  app/
    (public)/
      tournaments/
      teams/
    (auth)/
      login/
      register/
    (dashboard)/
      admin/
      team/
      referee/

  pages/
    tournament-list/
    tournament-overview/
    tournament-schedule/
    tournament-standings/
    match-details/
    team-details/
    admin-dashboard/
    referee-match-control/
    import-archive/

  widgets/
    public-header/
    tournament-navigation/
    tournament-summary/
    match-calendar/
    standings-table/
    match-scoreboard/
    team-roster/
    registration-panel/
    admin-sidebar/
    import-preview-table/

  features/
    auth-by-provider/
    submit-team-registration/
    edit-team-roster/
    create-tournament/
    approve-registration/
    schedule-match/
    start-match/
    submit-set-score/
    confirm-match-result/
    create-payment-checkout/
    upload-media/
    import-archive-excel/

  entities/
    tournament/
    team/
    player/
    match/
    standing/
    payment/
    user/
    media/
    import-job/

  shared/
    api/
    config/
    ui/
    lib/
    types/
```

### Frontend Rules

- Use strict TypeScript.
- Avoid `any` in application and domain-facing code.
- Generate API types from backend OpenAPI when possible.
- Use TanStack Query for server state.
- Do not store server state in Zustand or Redux.
- Use React Hook Form and Zod for forms and validation.
- Keep business logic out of JSX.
- Use permission checks instead of direct role checks when possible.
- Centralize date, time, currency, and status formatting.
- Build loading, empty, error, disabled, and success states from the start.
- Build public pages with SEO in mind.
- Admin pages must not be indexed.
- Do not implement dark theme in MVP, but keep colors as CSS variables.

### Public SEO Pages

Use Next.js server rendering for public pages where possible.

Important routes:

- `/tournaments`.
- `/tournaments/[slug]`.
- `/tournaments/[slug]/schedule`.
- `/tournaments/[slug]/standings`.
- `/tournaments/[slug]/matches/[matchId]`.
- `/teams/[teamId]`.

Each public page should have:

- Proper title.
- Description.
- Open Graph metadata.
- Canonical URL.
- Human-readable slug where applicable.

### UX Priorities

The product is primarily a working tournament management interface, not a marketing site.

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

## Design Implementation

Frontend may be implemented from Figma designs.

When Figma designs are available:

- Extract design tokens for colors, typography, spacing, radius, and shadows.
- Build reusable components before composing pages.
- Implement desktop and mobile layouts.
- Implement important states: hover, focus, disabled, loading, empty, and error.
- Verify rendered UI against the design using screenshots.
- Keep UI text in Ukrainian.

Do not invent a landing page unless it is explicitly requested. The first screen should be useful for the product, usually tournament discovery or the relevant dashboard.

## Localization

The MVP supports Ukrainian only.

Even without full i18n, keep common labels centralized:

- Status labels.
- Role labels.
- Validation messages.
- Date and time formatting.
- Payment labels.

Use 24-hour time.

Use Ukrainian locale formatting.

## Security

- Use HTTPS in production.
- Use secure cookies for auth where applicable.
- Validate all inputs server-side.
- Validate file content type and file size.
- Verify payment webhook signatures.
- Process payment webhooks idempotently.
- Protect admin and organizer actions with authorization policies.
- Log security-relevant actions.
- Do not expose private object storage keys.
- Use signed URLs for private files if private media is added later.

## Testing

Backend:

- Unit tests for domain rules.
- Integration tests for application slices.
- API tests for important endpoints.
- Payment webhook tests.
- Standings calculation tests.
- Excel import validation tests.

Frontend:

- Component tests for complex widgets.
- Form validation tests for important forms.
- Playwright tests for critical user flows.

Critical flows:

- Submit team registration.
- Pay registration fee.
- Approve registration.
- Schedule match.
- Enter match result from mobile viewport.
- Recalculate standings.
- Import archived tournament from Excel.

## Performance

Expected scale: about 1000 total users, not 1000 concurrent users.

Design for simplicity:

- One backend application instance is acceptable for MVP.
- PostgreSQL can handle the expected load easily.
- Add Redis only when there is a clear need.
- Use pagination for lists.
- Add indexes for tournament slug, match dates, team registrations, payment provider IDs, and public lookup fields.

## Deployment

Recommended MVP infrastructure:

- One ASP.NET Core application.
- PostgreSQL.
- Cloudflare R2 for object storage.
- Cloudflare DNS and CDN.
- Background jobs in-process or as a separate worker.
- Daily database backups.
- Offsite backup storage.

Use Docker if it simplifies deployment.

## Coding Standards

- Prefer clarity over clever abstractions.
- Keep changes scoped to the current feature.
- Keep domain rules in domain/application code, not controllers.
- Keep controllers or endpoints thin.
- Use vertical slices for use cases.
- Add abstractions only when they reduce real coupling or duplication.
- Do not create generic repositories unless the codebase already uses them consistently.
- Prefer explicit names over ambiguous short names.
- Use cancellation tokens in async backend operations.
- Avoid leaking infrastructure concerns into domain models.

## Definition of Done

A feature is done when:

- It satisfies the user-facing scenario.
- It has server-side validation.
- It has authorization where required.
- It handles loading, empty, error, and success states in the UI.
- It has relevant tests for the risk level.
- Public pages are SEO-aware when applicable.
- Mobile behavior is checked for referee-facing flows.
- Payment or import features have auditability and idempotency where needed.

