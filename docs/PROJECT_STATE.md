# Project state

## Production migration to sg-gcv

- On December 1, 2026, production moved to `sg-gcv` (`172.93.209.123`). The five proxied Cloudflare A records point to the new origin. The five proxied `www` CNAME records still follow their respective root domains.
- Restored the `linuxatlas` PostgreSQL 18 database and both application roles from `sg-gcp`. Compared the final snapshot with the restored database, including the administrator account and role credentials. Verified administrator sign-in, Data Protection keys, public HTTPS for all ten names, and the read-only preview on port 15432.
- The shared Nginx on `sg-gcp` forwards residual domain traffic to `sg-gcv` over verified TLS. The old app is stopped. The old database and pre-cutover Nginx configuration are retained for recovery. New writes belong to `sg-gcv`; reconcile them before any database rollback.
- The cutover database and key archives are in `/data/postgresql/backups/linuxatlas` on both hosts.

## HTTPS configuration

- The five Linux Atlas domains and their `www` names serve the app through Cloudflare and the shared Nginx. The app upstream remains on the private Docker network.
- The Cloudflare Origin CA certificate covers all ten names and expires November 26, 2041 UTC. Public HTTPS, HTTP redirects, and the origin certificate were checked on all ten names.
- Cloudflare currently uses Full encryption. Switching the five zones to Full (strict) is pending a token with Zone Settings Edit. Nginx redirects HTTP to HTTPS.

## December 2026 catalogue update

- Public navigation uses an accessible globe link to switch languages. English public pages localize the surrounding UI, installation labels and fallback messages. User-authored community posts retain their original language.
- The public catalogue uses separate editorial starting lists for English and Simplified Chinese. Searches prioritize exact names. The rankings are editorial choices, with no traffic data behind them.
- Five manually checked upstream Linux releases and two projects whose maintainers disclose AI-assisted development are recorded in the catalogue seed. For updates on an initialized database, run `--seed-applications` in a one-off app container. It adds catalogue records and reviewed release channels without reimporting articles or overwriting existing translations.

Verified snapshot: 2026-10-09. Current milestone: **v0.13 — user toolbox, sharing and moderated community**, with incremental catalogue additions.

## Completed

- .NET 10 modular monolith, Npgsql/PostgreSQL, bilingual static front end, authenticated administration, CSRF, audit and revision checks.
- Catalogue/category/install-channel/media management; official support labels, carousel, related software, category sidebar and light/dark theme.
- Editorial news, guides, distributions, desktop galleries, contact/join pages, contributor applications/invitations and submissions.
- Review-first RSS news collection and deterministic software update monitoring with optional AI assistance.
- **New:** browser-local favourites for software/news/guides/distros/desktops, shareable lists and recipient import; public `/saved` and `/community` navigation.
- **New:** anonymous topics/replies with pending/published/rejected review workflow, paginated localized lists, private pending content, admin review UI, audit/version checks and parent-topic visibility enforcement.
- Migration 17 applied to the configured remote database. Temporary API-test accounts/posts were removed after verification.
- Production releases target `sg-gcv` from GitHub `master` in `/data/linuxatlas`. The independent PostgreSQL service uses `/data/postgresql` and the internal `linuxatlas-db` network. `.env`, keys and generated artifacts are ignored.

## Verified operational data

| Item | Value |
| --- | --- |
| Schema | 17 |
| Published software | 356 |
| Enabled news feeds | 17 |
| Pending news candidates | 133 |
| Desktop environments | 8, each with 20 visuals |
| Join page | Present |
| Public email / WeChat / Telegram / Knowledge Planet | All unconfigured |

## Validation

- 2026-10-09: Linux Affinity Installer (AffinityOnLinux) added to graphics, with bilingual descriptions, two community installation channels and one upstream screenshot reference. Explicitly classified as Wine compatibility, not official native Affinity support; upstream future-development halt and unconfirmed installer license are disclosed. Seed added one application; both public locales and operations count (356) verified. Image rendering remains unverified: local GitHub HTTPS requests failed with Schannel credentials/TLS errors.

- 2026-10-09: PhotoCraft added to graphics with bilingual text, MIT OR Apache-2.0 license, native Linux support, five v0.5.0 installation channels and nine upstream screenshots. Its early-alpha status and Wayland drag/drop limitation are explicit. Weekly RSS monitoring added; updates still require review. Seed reported one new application; public API verified both locales, channels and screenshots.

- Community API: 18 checks passed, including admin review browser flow, anonymous denial, CSRF, pending visibility, publication, stale review, replies, unpublishing and hidden-parent rejection; only temporary self-created rows were changed and cleaned up.
- Browser: 12 checks passed for persistence, actual shared-list URL generation, recipient import, invalid list types, English community, HTML escaping, mobile layout and runtime errors. Mobile screenshot inspected.
- Existing desktop-gallery/join regression: 11 checks passed.
- Build compiled successfully. NuGet vulnerability metadata could not be fetched from `api.nuget.org` (NU1900); compilation is verified but dependency advisory lookup remains incomplete.
- Docker Engine is not running in this session. Container execution has not been verified; local .NET development host was used.

## Remaining work / limits

- Owner must configure a real public contact channel; the working site feedback form and public community submission remain available meanwhile.
- No public user accounts, cloud favourites, email notifications, submission-status lookup, anonymous edits, verified contributor identity, payment or analytics system.
- Collections are shareable URL lists; no server-stored public profile or permanent collection ownership yet.
- Community starts empty; no fabricated engagement or moderator identity was seeded. Owner should post true experience topics and review/reply routinely.
- 133 news candidates need editorial selection. External media/source accuracy and attribution remain continuing work.
- Existing historical `VERIFICATION.md` sections and growth-roadmap proposals are not claims that all features shipped.
- Development uses the owner-authorized shared remote database; TLS/least-privilege/backup and mutation-test separation need review before public launch.

## Next stage

1. Configure public email/WeChat/Telegram in admin “社群与加入”.
2. Start the daily review cadence and publish 3—5 real starter topics; publish a weekly shareable toolbox and news digest.
3. Observe repeated questions, useful answers and backlog rather than claim unimplemented retention analytics.
4. Choose one follow-up from structured install reports, feedback handling closure or confirmed-identity moderator answers; see `COMMUNITY_OPERATIONS.md`.
