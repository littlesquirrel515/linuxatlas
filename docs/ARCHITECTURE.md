# Architecture

## Overview

Linux Atlas is a .NET 10 modular monolith. A static, page-oriented web front end and Minimal API backend are deployed together and use one PostgreSQL database. This keeps the operating surface small for an editorial catalogue while retaining clear feature boundaries.

```text
Browser
  ├─ static UI: wwwroot HTML/CSS/JavaScript
  └─ JSON/HTTP: /api/v1
                 │
ASP.NET Core host (Program.cs)
  ├─ Identity             ├─ Catalog              ├─ Editorial
  ├─ Contributions        ├─ Monitoring            └─ AI assist (optional)
                 │
       Infrastructure/Database.cs + ordered SQL migrations
                 │
        PostgreSQL schema: linuxatlas
```

`Program.cs` composes the Npgsql data source, services, endpoint modules, authentication/authorization, anti-forgery, rate limits, security headers, static files, background workers, health checks, and command-line operations. It is intentionally not the place for feature business logic.

## Major modules

| Module | Responsibility | Important parts |
| --- | --- | --- |
| `Infrastructure` | Connection lifecycle, migration runner, transaction and audit helpers. | `Database.cs`, `001_initial.sql` … `017_community.sql` |
| `Catalog` | Public catalogue queries and admin management of applications, categories, channels, metadata, translations, media, and related apps. | `CatalogEndpoints.cs`, `CatalogModels.cs` |
| `Editorial` | Public editorial content, distribution and desktop pages, desktop gallery synchronization, news feed collection, and seed import. | `EditorialEndpoints.cs`, `EditorialStore.cs`, `ContentSeeder.cs`, `DesktopGallerySync.cs`, `NewsCollector.cs` |
| `Identity` | Cookie login/logout, current-user route, admin policy and bootstrap admin creation. | `Auth.cs` |
| `Contributions` | Contributor role applications, time-limited invitations, contributor draft submissions, and admin review. | `ContributionsEndpoints.cs` |
| `Community` | Anonymous topic/reply submission, localized public lists, admin moderation with revision checks. | `Modules/Community/Endpoints.cs`, `community_posts` |
| `Monitoring` | Approved software-source checks, release snapshots, update candidates/reports, safe fetching, deterministic detectors, and weekly worker scheduling. | `MonitoringEndpoints.cs`, `MonitoringCoordinator.cs`, `SafeHttpFetcher.cs` |
| `AiAssist` | Optional OpenAI-compatible analysis fallback for ambiguous monitoring evidence. | `OpenAiCompatibleProvider.cs` |
| `Seed` | Versioned, idempotent catalogue/content/source data that establishes the initial operating catalogue. | `applications*.json`, translations, media/distribution/monitoring data |
| `wwwroot` | User-facing pages and the admin/editor experience; no client-side framework or build pipeline. | `index.html`, `admin.html`, `js/`, `css/`, `media/` |

## Persistence model

All product tables live in the `linuxatlas` PostgreSQL schema. Migration state is held in `schema_versions`; the migrator takes an advisory lock and applies numbered SQL files transactionally.

- Catalogue: `applications`, `categories`, `application_categories`, `channels`, and `application_metadata` hold software, taxonomy, install channels, support status, source links, and media-oriented metadata.
- Editorial and localization: `contents`, `locales`, `translations`, and `site_settings` hold news, guides, distro/desktop pages, static operating content, and bilingual text.
- Identity and governance: `admins`, `audit_logs`, `contributor_applications`, `contributor_invitations`, `contributors`, and `contributor_submissions` implement controlled publishing.
- Monitoring: `software_sources`, `software_release_snapshots`, `update_candidates`, `update_reports`, `ai_provider_configs`, and `ai_runs` retain evidence, review state, and optional AI usage information.
- Feedback: `feedback` records user-supplied correction/update reports for review.

The code uses Npgsql and parameterized SQL rather than an ORM. That is deliberate: the schema and queries remain explicit, migrations are portable SQL, and operational debugging is straightforward. Do not add a second persistence abstraction casually.

## Primary data flows

### Catalogue read and edit

1. The public static UI requests localized catalogue data from `/api/v1`.
2. Catalogue endpoints query PostgreSQL and apply the requested `lang`; English fields fall back to Chinese where translations are missing.
3. Admin writes arrive through cookie authentication, anti-forgery validation, authorization, input validation, and revision/`If-Match` checks.
4. The module writes parameterized SQL in a transaction and records an audit entry. Applications are unpublished/soft-hidden rather than permanently deleted.

### Seed and editorial content

1. A CLI seed run scans `Seed` JSON inputs.
2. `ContentSeeder` inserts only missing application slugs, while translations and related seed-managed data are upserted.
3. Existing operational catalogue records are therefore not reset by routine seed runs.
4. Editorial content is stored as content records and exposed through the same localized API family.

### Contribution workflow

1. A visitor applies for an editor/publisher role.
2. An administrator reviews the application and sends a one-time, time-limited invitation.
3. A contributor can submit drafts; contributor publication remains an administrator-controlled review action.

### News workflow

1. `NewsCollectionWorker` and the `--collect-news` command poll enabled RSS/Atom sources.
2. ETag/Last-Modified data and candidate records reduce duplicate work.
3. A candidate can be imported as an editable draft.
4. An editor reviews, attributes, and publishes it. Feed collection never automatically publishes or republishes full third-party articles.

### Software update workflow

1. Administrators approve public official/release sources for an application.
2. `MonitoringWorker`/`MonitoringCoordinator` retrieves them through `SafeHttpFetcher`, which protects against unsafe SSRF-style targets.
3. Deterministic GitHub, RSS, Flathub, and metadata detectors create release snapshots and update candidates.
4. Optional OpenAI-compatible AI can help analyse ambiguous evidence under configured budget controls; credentials are environment/configuration secrets, not database values.
5. A human reviews a candidate before the catalogue is changed. User correction reports enter the same review-oriented operational loop.

## Security and operations

### Toolbox and community (v0.13)

Favourites are stored in browser localStorage under `atlas.toolbox.v1`; they are not database accounts. `/saved` resolves software/content slugs through existing public APIs. Shared links encode at most 30 approved kind/slug pairs; recipients can import available records into their own local toolbox (100-item limit). No raw external URL or arbitrary HTML is imported.

Community requests use `/api/v1/community`. Anonymous topics and replies are inserted into `community_posts` with `pending` status. Public lists require a matching locale and `published` root topic; replies are visible only through a published parent. Admin status changes at `/api/v1/admin/community/posts/{id}` require authorization, CSRF and `If-Match`, and are recorded in the existing audit log. Public submissions are independently rate limited. The self-referential table intentionally supports one reply level, not nested threads. There is no anonymous editing, private messaging, automatic reply notification or identity verification in this version.

- Cookie authentication plus an `admin` policy protect administration routes; anti-forgery applies to state-changing browser requests.
- Public login feedback is rate-limited. Mutation responses disable caching.
- Production mode enables HTTPS redirection/HSTS; `ForwardedHeaders` supports a trusted reverse proxy.
- Data Protection keys are persisted in `keys/` locally/container-side and must be backed up or mounted persistently for stable cookies.
- `/health/live` and `/health/ready` are available for orchestration.
- Docker uses a .NET SDK build stage and runtime stage. `compose.yaml` describes a self-hosted PostgreSQL/app/Caddy topology; `compose.local.yaml` is for local app use with an externally supplied connection string.

## Why this architecture

The product needs one coherent editorial control plane more than independent deployment units. A modular monolith provides one deployable, one database transaction boundary, simple local operations, and a direct path to add catalogue/editorial capabilities. Explicit SQL and static front-end assets lower framework churn and make the product usable on modest infrastructure.

Background collection is intentionally in-process because it has a limited cadence and must write through the same review model. If workload, reliability, or isolation needs change, extract worker execution behind a queue only after keeping the existing source/candidate/review contracts stable.

## Change cautions

- New migrations must be additive and ordered; existing production migration files are historical records.
- Preserve the review gates around publishing, monitoring, and contributor work. An asynchronous worker is not authority to publish.
- Any new locale must update the locale/translation path, seed strategy, public UI selection, and fallback tests together.
- New content types need a clear `contents`/translation contract and an admin workflow, not only a new static page.
- Treat source URLs, media URLs, feeds, and AI responses as hostile until validated. Never loosen `SafeHttpFetcher` just to support one source.
- Keep authentication, audit logging, anti-forgery, revision checks, and rate limits consistent when adding mutations.
