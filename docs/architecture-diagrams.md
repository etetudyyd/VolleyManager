# Architecture Diagrams

Документ описывает целевую архитектуру VolleyManager как набора микросервисов.

Главный принцип: каждый сервис владеет своей схемой данных. Между сервисами нет прямых foreign key и прямого доступа к чужим таблицам. Для связей используются `Guid`-идентификаторы и доменные события.

## Modular Monolith Alternative

Для старта проекта более практичная архитектура - модульный монолит. Это одно backend-приложение, одна база данных и один деплой, но код разделен на бизнес-модули с явными границами.

```mermaid
flowchart LR
    Web[Next.js Web App]
    Api[VolleyManager.Api<br/>ASP.NET Core]

    Web --> Api

    subgraph ApiApp[Modular Monolith]
        Identity[Identity Module]
        Tournaments[Tournaments Module]
        Teams[Teams Module]
        Registrations[Registrations Module]
        Payments[Payments Module]
        Matches[Matches Module]
        Live[Live Scoring Module]
        Standings[Standings Module]
        Stats[Statistics Module]
        Media[Media Module]
        Import[Archive Import Module]
        Export[Export Module]
        Notifications[Notifications Module]
        Shared[Shared Kernel / Framework]
        Jobs[Background Jobs]
        Events[In-process Domain Events]
    end

    Api --> Identity
    Api --> Tournaments
    Api --> Teams
    Api --> Registrations
    Api --> Payments
    Api --> Matches
    Api --> Live
    Api --> Standings
    Api --> Stats
    Api --> Media
    Api --> Import
    Api --> Export
    Api --> Notifications

    Identity <--> Events
    Tournaments <--> Events
    Teams <--> Events
    Registrations <--> Events
    Payments <--> Events
    Matches <--> Events
    Live <--> Events
    Standings <--> Events
    Stats <--> Events
    Media <--> Events
    Import <--> Events
    Export <--> Events
    Notifications <--> Events

    Shared -. used by .- Identity
    Shared -. used by .- Tournaments
    Shared -. used by .- Teams
    Shared -. used by .- Registrations
    Shared -. used by .- Payments
    Shared -. used by .- Matches
    Shared -. used by .- Live
    Shared -. used by .- Standings
    Shared -. used by .- Stats
    Shared -. used by .- Media
    Shared -. used by .- Import
    Shared -. used by .- Export
    Shared -. used by .- Notifications

    Api --> Db[(PostgreSQL)]
    Media --> Storage[Cloudflare R2 / S3-compatible Storage]
    Payments --> Provider[Hosted Payment Provider]
    Jobs --> Db
```

## Modular Monolith Database

В модульном монолите можно использовать одну PostgreSQL database и отдельные схемы под модули. Это сохраняет границы, но не требует распределенной системы.

```mermaid
flowchart TB
    subgraph PostgreSQL
        identity[(identity schema)]
        tournaments[(tournaments schema)]
        teams[(teams schema)]
        registrations[(registrations schema)]
        payments[(payments schema)]
        matches[(matches schema)]
        live[(live_scoring schema)]
        standings[(standings schema)]
        statistics[(statistics schema)]
        media[(media schema)]
        imports[(archive_import schema)]
        exports[(exports schema)]
        notifications[(notifications schema)]
        audit[(audit schema)]
        outbox[(outbox schema)]
    end

    IdentityModule --> identity
    TournamentModule --> tournaments
    TeamModule --> teams
    RegistrationModule --> registrations
    PaymentModule --> payments
    MatchModule --> matches
    LiveScoringModule --> live
    StandingModule --> standings
    StatisticsModule --> statistics
    MediaModule --> media
    ArchiveImportModule --> imports
    ExportModule --> exports
    NotificationModule --> notifications
    AuditModule --> audit

    IdentityModule --> outbox
    TournamentModule --> outbox
    TeamModule --> outbox
    RegistrationModule --> outbox
    PaymentModule --> outbox
    MatchModule --> outbox
```

## Modular Monolith Backend Structure

```mermaid
flowchart TB
    Root[backend]

    Root --> Api[App/VolleyManager.Api]
    Root --> Modules[Modules]
    Root --> Shared[Shared]
    Root --> Tests[Tests]

    Modules --> Identity[Identity]
    Modules --> Tournament[Tournaments]
    Modules --> Team[Teams]
    Modules --> Registration[Registrations]
    Modules --> Payment[Payments]
    Modules --> Match[Matches]
    Modules --> Live[LiveScoring]
    Modules --> Standing[Standings]
    Modules --> Statistics[Statistics]
    Modules --> Media[Media]
    Modules --> Import[ArchiveImport]
    Modules --> Export[Export]
    Modules --> Notification[Notifications]

    Tournament --> TDomain[Domain]
    Tournament --> TApplication[Application / Vertical Slices]
    Tournament --> TInfrastructure[Infrastructure]
    Tournament --> TPresentation[Presentation]

    Shared --> SharedKernel[SharedKernel]
    Shared --> Core[Core]
    Shared --> Framework[Framework]
```

## Modular Monolith Module Dependencies

```mermaid
flowchart LR
    Contracts[Module Contracts]
    Events[Domain / Integration Events]

    Identity[Identity]
    Tournament[Tournaments]
    Team[Teams]
    Registration[Registrations]
    Payment[Payments]
    Match[Matches]
    Live[LiveScoring]
    Standing[Standings]
    Statistics[Statistics]
    Media[Media]
    Import[ArchiveImport]
    Export[Export]
    Notification[Notifications]

    Tournament --> Contracts
    Team --> Contracts
    Registration --> Contracts
    Payment --> Contracts
    Match --> Contracts
    Live --> Contracts
    Standing --> Contracts
    Statistics --> Contracts

    Registration -->|uses TournamentId, TeamId| Tournament
    Registration -->|uses TeamId| Team
    Payment -->|PaymentPaid event| Registration
    Match -->|uses TournamentId, TeamIds| Tournament
    Match -->|uses TeamIds| Team
    Live -->|publishes result proposal| Match
    Match -->|MatchResultConfirmed| Standing
    Match -->|MatchResultConfirmed| Statistics
    Import -->|creates archive data via application contracts| Tournament
    Import -->|creates teams via application contracts| Team
    Import -->|creates matches via application contracts| Match
    Export -->|reads projections| Standing
    Export -->|reads projections| Statistics
    Notification -->|subscribes| Events
```

## Modular Monolith Event Flow

```mermaid
sequenceDiagram
    participant Team as Teams Module
    participant Registration as Registrations Module
    participant Payment as Payments Module
    participant Match as Matches Module
    participant Live as LiveScoring Module
    participant Standing as Standings Module
    participant Stats as Statistics Module
    participant Notify as Notifications Module

    Team->>Registration: TeamRegistrationSubmitted
    Registration->>Payment: CreateRegistrationPayment
    Payment->>Registration: PaymentPaid
    Registration->>Match: RegistrationApproved
    Match->>Live: MatchScheduled
    Live->>Live: PointScored / SetCompleted
    Live->>Match: SubmitMatchResult
    Match->>Standing: MatchResultConfirmed
    Match->>Stats: MatchResultConfirmed
    Standing->>Notify: StandingsRecalculated
    Stats->>Notify: TournamentStatsUpdated
```

## Modular Monolith Recommendation

Для VolleyManager модульный монолит выглядит более правильной первой архитектурой:

- одна команда разработки;
- один продуктовый домен;
- ожидаемая нагрузка не требует независимого масштабирования сервисов;
- много бизнес-логики еще будет меняться;
- важнее быстро менять модель турниров, матчей, регистраций и статистики;
- проще делать транзакции, тесты, локальный запуск и деплой;
- меньше инфраструктуры: без message broker, service discovery, distributed tracing и сетевых отказов между сервисами.

Микросервисы имеет смысл выделять позже, когда появится реальная причина:

- отдельная команда владеет конкретным сервисом;
- сервис нужно масштабировать независимо;
- есть жесткая изоляция данных или безопасности;
- сервис имеет отдельный жизненный цикл релизов;
- интеграция с внешними системами стала достаточно сложной;
- модульный монолит уже показывает конкретную боль в одном месте.

Практичный путь: проектировать модули так, чтобы их можно было вынести в микросервис позже, но не платить цену микросервисов с первого дня.

## Microservices

```mermaid
flowchart LR
    Web[Next.js Web App]
    Gateway[API Gateway / BFF]

    Web --> Gateway

    Gateway --> Identity[IdentityService]
    Gateway --> Tournaments[TournamentService]
    Gateway --> Teams[TeamService]
    Gateway --> Registrations[RegistrationService]
    Gateway --> Payments[PaymentService]
    Gateway --> Matches[MatchService]
    Gateway --> Live[LiveScoringService]
    Gateway --> Standings[StandingService]
    Gateway --> Stats[StatisticsService]
    Gateway --> Media[MediaService]
    Gateway --> Import[ArchiveImportService]
    Gateway --> Export[ExportService]
    Gateway --> Notifications[NotificationService]

    Payments --> Provider[Hosted Payment Provider]
    Media --> Storage[Cloudflare R2 / S3-compatible Storage]

    subgraph Platform
        Bus[Message Bus]
        Shared[Shared Libraries]
        Observability[Logs / Metrics / Traces]
    end

    Identity <--> Bus
    Tournaments <--> Bus
    Teams <--> Bus
    Registrations <--> Bus
    Payments <--> Bus
    Matches <--> Bus
    Live <--> Bus
    Standings <--> Bus
    Stats <--> Bus
    Media <--> Bus
    Import <--> Bus
    Export <--> Bus
    Notifications <--> Bus

    Shared -. used by .- Identity
    Shared -. used by .- Tournaments
    Shared -. used by .- Teams
    Shared -. used by .- Registrations
    Shared -. used by .- Payments
    Shared -. used by .- Matches
    Shared -. used by .- Live
    Shared -. used by .- Standings
    Shared -. used by .- Stats
    Shared -. used by .- Media
    Shared -. used by .- Import
    Shared -. used by .- Export
    Shared -. used by .- Notifications

    Observability -. collects .- Identity
    Observability -. collects .- Tournaments
    Observability -. collects .- Matches
    Observability -. collects .- Payments
```

## Database Ownership

PostgreSQL может быть одним физическим кластером, но логически данные разделены по схемам или отдельным базам.

```mermaid
flowchart TB
    subgraph PostgreSQL
        identity[(identity schema)]
        tournaments[(tournaments schema)]
        teams[(teams schema)]
        registrations[(registrations schema)]
        payments[(payments schema)]
        matches[(matches schema)]
        live[(live_scoring schema)]
        standings[(standings schema)]
        statistics[(statistics schema)]
        media[(media schema)]
        imports[(archive_import schema)]
        exports[(exports schema)]
        notifications[(notifications schema)]
        audit[(audit schema)]
    end

    IdentityService --> identity
    TournamentService --> tournaments
    TeamService --> teams
    RegistrationService --> registrations
    PaymentService --> payments
    MatchService --> matches
    LiveScoringService --> live
    StandingService --> standings
    StatisticsService --> statistics
    MediaService --> media
    ArchiveImportService --> imports
    ExportService --> exports
    NotificationService --> notifications
    AuditService --> audit
```

## Service Boundaries

```mermaid
flowchart LR
    Identity[IdentityService<br/>users, roles, permissions]
    Tournament[TournamentService<br/>tournaments, groups, venues, rules]
    Team[TeamService<br/>teams, players, rosters]
    Registration[RegistrationService<br/>applications, approvals]
    Payment[PaymentService<br/>checkout, payments, webhooks]
    Match[MatchService<br/>schedule, sets, confirmed results]
    Live[LiveScoringService<br/>point events, live state]
    Standing[StandingService<br/>standings projections]
    Statistics[StatisticsService<br/>player/team stats]
    Media[MediaService<br/>assets, uploads, object keys]
    Import[ArchiveImportService<br/>Excel import, validation]
    Export[ExportService<br/>PDF/XLSX exports]
    Notification[NotificationService<br/>emails, messages]

    Tournament -->|TournamentId| Registration
    Team -->|TeamId| Registration
    Registration -->|RegistrationApproved| Match
    Registration -->|PaymentRequired| Payment
    Payment -->|PaymentPaid| Registration
    Tournament -->|TournamentRulesChanged| Match
    Match -->|MatchScheduled| Live
    Live -->|MatchCompleted| Match
    Match -->|MatchResultConfirmed| Standing
    Match -->|MatchResultConfirmed| Statistics
    Team -->|TeamUpdated| Standing
    Team -->|PlayerUpdated| Statistics
    Media -->|MediaUploaded| Tournament
    Media -->|MediaUploaded| Team
    Import -->|ArchiveImportConfirmed| Tournament
    Import -->|ArchiveImportConfirmed| Match
    Standing -->|StandingsRecalculated| Notification
    Export -->|ExportReady| Notification
```

## Identity Schema

```mermaid
erDiagram
    users {
        uuid id PK
        text email
        text user_name
        text phone_number
        text password_hash
        text status
        timestamptz created_at
        timestamptz updated_at
    }

    roles {
        uuid id PK
        text code
        text name
    }

    permissions {
        uuid id PK
        text code
        text description
    }

    user_roles {
        uuid user_id
        uuid role_id
    }

    role_permissions {
        uuid role_id
        uuid permission_id
    }

    external_logins {
        uuid id PK
        uuid user_id
        text provider
        text provider_user_id
    }

    refresh_tokens {
        uuid id PK
        uuid user_id
        text token_hash
        timestamptz expires_at
        timestamptz revoked_at
    }

    users ||--o{ user_roles : has
    roles ||--o{ user_roles : assigned
    roles ||--o{ role_permissions : grants
    permissions ||--o{ role_permissions : included
    users ||--o{ external_logins : has
    users ||--o{ refresh_tokens : has
```

## Tournament Schema

```mermaid
erDiagram
    tournaments {
        uuid id PK
        text slug
        text title
        text description
        text status
        text format
        timestamptz starts_at
        timestamptz ends_at
        timestamptz registration_deadline
        text timezone
        uuid organizer_user_id
        timestamptz created_at
        timestamptz updated_at
        bytea row_version
    }

    tournament_settings {
        uuid tournament_id PK
        int max_teams
        int max_players_per_team
        numeric registration_fee
        text currency
        bool is_public
        bool requires_approval
    }

    tournament_groups {
        uuid id PK
        uuid tournament_id
        text name
        int sort_order
    }

    venues {
        uuid id PK
        uuid tournament_id
        text name
        text address
        text city
        int court_count
    }

    points_rules {
        uuid id PK
        uuid tournament_id
        int win_3_0_points
        int win_3_1_points
        int win_3_2_points
        int loss_2_3_points
        int loss_1_3_points
        int loss_0_3_points
    }

    tiebreaker_rules {
        uuid id PK
        uuid tournament_id
        text rule_code
        int priority
    }

    tournaments ||--|| tournament_settings : has
    tournaments ||--o{ tournament_groups : contains
    tournaments ||--o{ venues : uses
    tournaments ||--o{ points_rules : defines
    tournaments ||--o{ tiebreaker_rules : defines
```

## Team Schema

```mermaid
erDiagram
    teams {
        uuid id PK
        text name
        text city
        uuid logo_media_id
        uuid created_by_user_id
        timestamptz created_at
        timestamptz updated_at
        bytea row_version
    }

    players {
        uuid id PK
        text first_name
        text last_name
        date birth_date
        text gender
        int height_cm
        text position
        uuid photo_media_id
        timestamptz created_at
        timestamptz updated_at
    }

    team_players {
        uuid id PK
        uuid team_id
        uuid player_id
        int shirt_number
        text roster_status
        timestamptz joined_at
        timestamptz left_at
    }

    team_representatives {
        uuid id PK
        uuid team_id
        uuid user_id
        text role
        timestamptz assigned_at
    }

    teams ||--o{ team_players : has
    players ||--o{ team_players : joins
    teams ||--o{ team_representatives : managed_by
```

## Registration And Payment Schemas

```mermaid
erDiagram
    team_registrations {
        uuid id PK
        uuid tournament_id
        uuid team_id
        uuid submitted_by_user_id
        text status
        text rejection_reason
        timestamptz submitted_at
        timestamptz approved_at
        timestamptz cancelled_at
        bytea row_version
    }

    registration_audit_entries {
        uuid id PK
        uuid registration_id
        uuid actor_user_id
        text action
        text comment
        timestamptz created_at
    }

    payments {
        uuid id PK
        uuid purpose_id
        text purpose
        uuid payer_user_id
        text provider
        text provider_payment_id
        numeric amount
        text currency
        text status
        timestamptz created_at
        timestamptz paid_at
        bytea row_version
    }

    checkout_sessions {
        uuid id PK
        uuid payment_id
        text provider_session_id
        text checkout_url
        timestamptz expires_at
    }

    payment_webhook_events {
        uuid id PK
        text provider
        text provider_event_id
        text signature_hash
        text processing_status
        jsonb payload
        timestamptz received_at
        timestamptz processed_at
    }

    refunds {
        uuid id PK
        uuid payment_id
        text provider_refund_id
        numeric amount
        text status
        timestamptz created_at
    }

    team_registrations ||--o{ registration_audit_entries : audited_by
    payments ||--o{ checkout_sessions : creates
    payments ||--o{ refunds : refunded_by
```

## Match And Live Scoring Schemas

```mermaid
erDiagram
    matches {
        uuid id PK
        uuid tournament_id
        uuid group_id
        uuid venue_id
        uuid home_team_id
        uuid away_team_id
        text stage
        text status
        timestamptz scheduled_at
        uuid winner_team_id
        timestamptz completed_at
        bytea row_version
    }

    match_sets {
        uuid id PK
        uuid match_id
        int set_number
        int home_points
        int away_points
        uuid winner_team_id
    }

    match_officials {
        uuid id PK
        uuid match_id
        uuid user_id
        text role
    }

    match_result_audit_entries {
        uuid id PK
        uuid match_id
        uuid actor_user_id
        jsonb previous_result
        jsonb new_result
        text reason
        timestamptz created_at
    }

    live_matches {
        uuid match_id PK
        text status
        int current_set_number
        int home_points
        int away_points
        uuid serving_team_id
        timestamptz updated_at
    }

    live_score_events {
        uuid id PK
        uuid match_id
        int sequence_number
        int set_number
        uuid team_id
        text event_type
        int home_points_after
        int away_points_after
        uuid created_by_user_id
        timestamptz created_at
    }

    live_scoreboard_snapshots {
        uuid id PK
        uuid match_id
        jsonb state
        timestamptz created_at
    }

    matches ||--o{ match_sets : contains
    matches ||--o{ match_officials : assigned_to
    matches ||--o{ match_result_audit_entries : audited_by
    live_matches ||--o{ live_score_events : records
    live_matches ||--o{ live_scoreboard_snapshots : snapshots
```

## Standings And Statistics Schemas

```mermaid
erDiagram
    standing_tables {
        uuid id PK
        uuid tournament_id
        uuid group_id
        int version
        timestamptz calculated_at
    }

    standing_rows {
        uuid id PK
        uuid standing_table_id
        uuid team_id
        int position
        int matches_played
        int wins
        int losses
        int tournament_points
        int sets_won
        int sets_lost
        int points_won
        int points_lost
    }

    standing_recalculation_jobs {
        uuid id PK
        uuid tournament_id
        text status
        text reason
        timestamptz requested_at
        timestamptz completed_at
    }

    player_match_stats {
        uuid id PK
        uuid match_id
        uuid team_id
        uuid player_id
        int attacks_all
        int attacks_success
        int serves_all
        int serves_success
        int receives_all
        int receives_success
        int blocks_all
        int blocks_success
        int sets_all
        int sets_success
        int vibe
    }

    team_match_stats {
        uuid id PK
        uuid match_id
        uuid team_id
        int attacks_all
        int attacks_success
        int serves_all
        int serves_success
        int receives_all
        int receives_success
        int blocks_all
        int blocks_success
        int sets_all
        int sets_success
    }

    player_tournament_stats {
        uuid id PK
        uuid tournament_id
        uuid player_id
        jsonb totals
        numeric rating
        int mvp_count
    }

    team_tournament_stats {
        uuid id PK
        uuid tournament_id
        uuid team_id
        jsonb totals
        numeric rating
    }

    standing_tables ||--o{ standing_rows : has
```

## Media, Import, Export And Notifications

```mermaid
erDiagram
    media_assets {
        uuid id PK
        text bucket
        text object_key
        text file_name
        text content_type
        bigint size_bytes
        uuid uploaded_by_user_id
        text visibility
        timestamptz created_at
    }

    upload_sessions {
        uuid id PK
        uuid uploaded_by_user_id
        text target_service
        text status
        timestamptz expires_at
    }

    import_jobs {
        uuid id PK
        uuid uploaded_by_user_id
        uuid file_media_id
        text status
        text template_version
        timestamptz created_at
        timestamptz confirmed_at
    }

    import_rows {
        uuid id PK
        uuid import_job_id
        int row_number
        text row_type
        jsonb raw_data
        jsonb normalized_data
    }

    import_validation_errors {
        uuid id PK
        uuid import_job_id
        uuid import_row_id
        text field_name
        text message
    }

    export_jobs {
        uuid id PK
        uuid requested_by_user_id
        text export_type
        jsonb parameters
        text status
        uuid result_media_id
        timestamptz created_at
        timestamptz completed_at
    }

    notifications {
        uuid id PK
        uuid recipient_user_id
        text channel
        text subject
        text body
        text status
        timestamptz created_at
        timestamptz sent_at
    }

    delivery_attempts {
        uuid id PK
        uuid notification_id
        text provider
        text status
        text error_message
        timestamptz created_at
    }

    import_jobs ||--o{ import_rows : contains
    import_jobs ||--o{ import_validation_errors : reports
    import_rows ||--o{ import_validation_errors : has
    notifications ||--o{ delivery_attempts : delivered_by
```

## Main Event Flow

```mermaid
sequenceDiagram
    participant Team as TeamService
    participant Registration as RegistrationService
    participant Payment as PaymentService
    participant Match as MatchService
    participant Live as LiveScoringService
    participant Standing as StandingService
    participant Stats as StatisticsService
    participant Notify as NotificationService

    Team->>Registration: TeamRegistrationSubmitted
    Registration->>Payment: PaymentRequired
    Payment->>Registration: PaymentPaid
    Registration->>Match: RegistrationApproved
    Match->>Live: MatchScheduled
    Live->>Live: PointScored / SetCompleted
    Live->>Match: MatchCompleted
    Match->>Standing: MatchResultConfirmed
    Match->>Stats: MatchResultConfirmed
    Standing->>Notify: StandingsRecalculated
    Stats->>Notify: TournamentStatsUpdated
```

## Design Notes

- `MatchService` хранит расписание и подтвержденные результаты. Это источник правды по сетам и победителю.
- `LiveScoringService` хранит live-состояние и point-by-point события. После завершения матча результат передается в `MatchService` на подтверждение.
- `StandingService` и `StatisticsService` являются проекциями. Их можно пересчитать из событий и подтвержденных результатов.
- `PaymentService` обрабатывает hosted checkout и webhook-и. Webhook events должны быть идемпотентными.
- `MediaService` хранит только метаданные файлов. Бинарные файлы лежат в Cloudflare R2 или другом S3-compatible storage.
- `ArchiveImportService` не пишет напрямую в чужие таблицы. После подтверждения импорта он публикует команды или события для создания турнира, команд, матчей и статистики.
- `Shared` остается технической библиотекой для общих контрактов, ошибок, endpoint helpers, logging, validation и handler infrastructure. Доменная логика туда не попадает.
