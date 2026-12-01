# Linux Atlas — Agent Guide

## Project purpose

Linux Atlas is a bilingual (Simplified Chinese and English) Linux software discovery and operations site. Its core product is a trustworthy software catalogue: users should be able to understand software, its Linux support level, installation channels, media, and official links before installing it. It also contains curated Linux news, distribution and desktop-environment guides, contributor workflows, and an update/correction workflow.

It is an aggregator and editorial platform, not a package repository, package mirror, or an automatic publisher. Official sources and installation links remain the source of truth.

## Technology and shape

- Backend: C# on .NET 10, ASP.NET Core Minimal APIs, Npgsql 10.
- Database: PostgreSQL, all application tables in the `linuxatlas` schema.
- Front end: server-hosted static HTML, CSS, and vanilla JavaScript in `src/LinuxAtlas.Web/wwwroot`; there is no SPA framework.
- Deployment: Docker multi-stage image, Docker Compose, and optional Caddy reverse proxy.
- Architecture: a modular monolith. `Program.cs` is the composition root; modules expose endpoint-mapping extension methods and share the database infrastructure.

## Important directories

```text
src/LinuxAtlas.Web/
  Program.cs                 composition root, middleware, CLI operations
  Infrastructure/            database access and ordered SQL migrations
  Modules/                   feature modules; keep feature code here
    Catalog/                 applications, categories, channels and metadata
    Editorial/               pages, news, desktop galleries and seed import
    Identity/                cookie authentication and admin authorization
    Contributions/           contributor applications, invitations, submissions
    Community/               anonymous topics/replies and audited moderation
    Monitoring/              source checks, snapshots, update candidates
    AiAssist/                optional OpenAI-compatible analysis provider
  Seed/                      idempotent catalogue/content/source seed data
  wwwroot/                   public and admin web experience
tests/                       Node/Playwright smoke and live regression scripts
docs/                        maintained architecture, decisions, status and handoff
```

Root-level operational files include `Dockerfile`, `compose.yaml`, `compose.local.yaml`, `Caddyfile`, `.env.example`, and the `Start-*.ps1` scripts. `keys/` and `.env` are local operational state and must not be published or committed.

## Domain and architecture constraints

- Keep the modular-monolith boundary. Add a feature module before adding cross-cutting code to `Program.cs`; keep `Program.cs` focused on composition, middleware, and CLI dispatch.
- API endpoints use `/api/v1`; admin APIs use `/api/v1/admin`; contributor APIs use `/api/v1/contributor`. Keep public API JSON camel-cased.
- Use parameterized SQL through `Infrastructure/Database.cs`; never interpolate user-controlled data into SQL.
- Migrations in `Infrastructure/*.sql` are append-only, numerically prefixed, and applied in a transaction under an advisory lock. Never rewrite an already-applied migration; add the next migration instead.
- Tables use plural snake_case names. Use UUIDv7 identifiers and UTC `timestamptz` timestamps for new persisted records.
- Mutations are auditable and use revision/`If-Match` concurrency where the existing endpoint pattern does. Do not turn application unpublishing into destructive deletion.
- Base editorial/catalogue text is Chinese; English belongs in the translation model. Supported locale codes are `zh-CN` and `en`; English may fall back to Chinese when no translation exists.
- Application slugs are unique, lowercase kebab-case. Preserve existing slugs because they are public URLs and seed keys.
- Support-level claims must stay factual (`native`, `official-web`, `compatibility`, or `unavailable`). Do not imply native support when an app only runs through a compatibility layer or web client.
- Seed import is idempotent and preserves existing database application records on slug conflict. Add complete seed data (including translations and source links) rather than treating seed files as a destructive reset mechanism.
- News, contributor submissions, update candidates, and user reports require human review before publication or catalogue mutation. Monitoring and AI may produce evidence or drafts, never automatic publication.
- Only use media that can be lawfully referenced. Prefer local assets or official HTTPS assets, retain source/attribution information where applicable, and do not replace official colourful marks with unrelated monochrome icon sets.
- Monitoring may fetch only approved public sources. Preserve SSRF protections and do not store AI provider keys in the database.

## Coding and naming conventions

- C#: PascalCase for public types/members; feature namespaces follow `LinuxAtlas.Modules.<Feature>`; use records for small request/response contracts when consistent with nearby code.
- Prefer small endpoint mapping classes named `*Endpoints` with a `Map*` extension method. Keep SQL and validation near their module unless it is shared infrastructure.
- JavaScript/CSS should stay framework-free and follow existing page-oriented organization in `wwwroot/js` and `wwwroot/css`. Avoid introducing a bundler or UI framework without an explicit architecture decision.
- Do not add secrets, tokens, database URLs with credentials, or private contact data to source, seed files, test output, documentation, or Git history.

## Build, run, and verification

Run commands from the repository root. Supply the Atlas connection string through .NET user secrets or `ConnectionStrings__Atlas`; never paste secrets into scripts or documentation.

```powershell
dotnet build LinuxAtlas.slnx -c Release
dotnet run --project src/LinuxAtlas.Web -- --migrate
dotnet run --project src/LinuxAtlas.Web -- --seed-content
dotnet run --project src/LinuxAtlas.Web -- --create-admin
dotnet run --project src/LinuxAtlas.Web -- --verify-operations
dotnet run --project src/LinuxAtlas.Web -- --sync-desktop-galleries
dotnet run --project src/LinuxAtlas.Web -- --collect-news
dotnet run --project src/LinuxAtlas.Web -- --urls http://127.0.0.1:5080
```

Operational inspection commands are `--inspect-db` and `--verify-operations`. Docker workflows use `Start-Docker.ps1` / `Stop-Docker.ps1`; read their parameters and `.env.example` before use.

Production releases follow the owner's workflow: commit locally, push to GitHub, then SSH to `sg-gcv` (`172.93.209.123`) and run `git pull --ff-only` from `/data/linuxatlas` before deploying. Inspect and reuse the server's PostgreSQL service. If a standalone PostgreSQL service is needed, manage it under `/data/postgresql` independently of the Linux Atlas Compose project. Keep production credentials on the server.

On `sg-gcv`, use `compose.sg-gcp.yaml` and the shared Nginx under `/data/nginx`. Application updates should target the `app` service so that PostgreSQL and Nginx keep running.

`Start-Test.ps1` starts the dedicated local test host on port `5081` by default. In the current development setup it deliberately uses `ATLAS_CONNECTION_STRING` from `.env`, so migrations, seeds, admin actions, and the optional mutation suite affect the shared development database. Its scheduled workers are disabled. Use `-RunMutationSuite` only when those writes are intended.

The automated browser checks are under `tests/` and require Node, Playwright, a reachable local server, and in some environments an explicit `CHROME_PATH`. During the explicitly authorized development phase, the local host uses the shared remote catalogue database. Tests must identify their own records and clean them up; do not alter real user credentials or leave fabricated public content. After public launch, use isolated databases for mutation tests.

Toolbox favourites use browser storage (`atlas.toolbox.v1`) and never imply account synchronization. Shared toolbox URLs contain only approved content kinds/slugs. Community submissions and replies remain pending until an administrator reviews them; anonymous nicknames are not verified identities.

## Rules for Codex changes

- Inspect the current migration, module, seed, and relevant UI before editing. Preserve unrelated user changes in a dirty working tree.
- Make the smallest coherent change, then build and run proportionate verification. Document material architecture, product-policy, or operational-state changes in `docs/`.
- Treat external URLs, feeds, screenshots, package metadata, and AI output as untrusted input. Validate server-side and retain the review gate.
- Do not silently broaden scope into user accounts, payment, notifications, package hosting, automatic scraping/republication, or infrastructure deployment. These need an explicit product decision.
- Before production deployment, require TLS/private database connectivity, least-privilege database roles, backed-up persistent volumes, and a confirmed reverse-proxy/domain configuration.
