# Decisions

This file records decisions that are demonstrable from the current codebase or prior project documents. Dates are only supplied where the repository documentation establishes them; `Unconfirmed` means the original decision date is not available in this checkout.

## ADR-001 — Use a .NET modular monolith

- **Decision:** Build Linux Atlas as one .NET 10 ASP.NET Core application divided into feature modules rather than independent services.
- **Reason:** The catalogue, editorial workflows, review gates, and operations need a shared transactional control plane while the project remains operable by a small team.
- **Alternatives considered:** Microservices are not selected in the current implementation; no recorded formal comparison is available.
- **Status:** Accepted and implemented.
- **Date:** Unconfirmed; documented as the intended architecture by 2026-09-10.

## ADR-002 — Use PostgreSQL with explicit, versioned SQL

- **Decision:** Store application data in PostgreSQL schema `linuxatlas`, access it through Npgsql, and evolve it through append-only numbered SQL migrations.
- **Reason:** Explicit SQL makes the schema, review workflows, operational inspection, and migrations visible without adding an ORM layer.
- **Alternatives considered:** An ORM is not used; no formal alternative evaluation is recorded.
- **Status:** Accepted and implemented.
- **Date:** Unconfirmed.

## ADR-003 — Design for Chinese and English at the data layer

- **Decision:** Keep Chinese as base content and store English through locale/translation records, with a Chinese fallback when English is absent.
- **Reason:** Linux Atlas serves Chinese and English users; localization cannot be a later front-end-only retrofit.
- **Alternatives considered:** Duplicated per-language pages or a Chinese-only first release are not selected.
- **Status:** Accepted and implemented.
- **Date:** Documented by 2026-09-07 (v0.3 project verification).

## ADR-004 — Be a curated Linux catalogue, not a package host

- **Decision:** Present factual Linux support levels, install formats/channels, official links, screenshots, and editorial context; do not mirror packages or claim unsupported software is native.
- **Reason:** Trust and maintainability depend on official-source attribution and accurate native/web/compatibility labeling.
- **Alternatives considered:** Building a package repository or presenting every listing as native Linux support is not selected.
- **Status:** Accepted and implemented.
- **Date:** Unconfirmed; reflected in the content operations rules and current data model.

## ADR-005 — Keep user-generated and automated changes under human review

- **Decision:** Contributor submissions, correction reports, monitored update candidates, and collected news become reviewable records or drafts; they do not publish themselves.
- **Reason:** It reduces misinformation, copyright/republication risk, spam, and accidental catalogue regressions.
- **Alternatives considered:** Fully automated publication was explicitly rejected by the product roadmap and current workflow design.
- **Status:** Accepted and implemented.
- **Date:** Documented by 2026-09-10.

## ADR-006 — Use deterministic update detectors first; use AI as optional assistance

- **Decision:** Check approved official sources through deterministic GitHub/RSS/Flathub/metadata detectors first. Use an OpenAI-compatible AI provider only for ambiguous evidence, with budget controls and human review.
- **Reason:** Deterministic checks are cheaper, reproducible, and easier to audit; AI is useful as an assistant but should not become a mandatory or autonomous dependency.
- **Alternatives considered:** AI-only monitoring and automatic AI-driven publishing are not selected.
- **Status:** Accepted and implemented.
- **Date:** Documented by 2026-09-10.

## ADR-007 — Collect news metadata, then edit and attribute it

- **Decision:** Poll RSS/Atom feeds into candidates, permit draft import, and require editorial publication with source links instead of copying external articles automatically.
- **Reason:** This creates a sustainable daily-news workflow without making the site an unreviewed scraper or reprint service.
- **Alternatives considered:** Manual-only discovery and automatic full-text republishing are not selected.
- **Status:** Accepted and implemented.
- **Date:** Documented by 2026-09-10.

## ADR-008 — Link to official documentation instead of duplicating it

- **Decision:** Beginner guidance stays concise and links readers to distribution/project documentation for exhaustive instructions.
- **Reason:** Distribution documentation changes often; duplicating it creates maintenance cost and inaccurate guidance.
- **Alternatives considered:** Maintaining complete replacement documentation for every distribution is not selected.
- **Status:** Accepted in product direction; partially implemented through the Start/editorial content model.
- **Date:** Documented by 2026-09-10.

## ADR-009 — Prefer official colourful brand assets where rights permit

- **Decision:** For catalogue listings, prefer local or official colourful logos and documented sources over generic monochrome icon substitutions.
- **Reason:** Users recognize familiar software through official visual identity, and image provenance must remain defensible.
- **Alternatives considered:** Broad replacement with Simple Icons monochrome SVGs is not selected for branded catalogue cards.
- **Status:** Accepted and partially implemented; asset coverage remains an operational task.
- **Date:** Documented by 2026-09-11.

## ADR-010 — Keep secrets outside source and database configuration records

- **Decision:** Database and AI-provider secrets are supplied through environment configuration or user secrets, not seed files, documentation, source control, or database-stored provider configuration.
- **Reason:** Credentials are operational secrets and must be rotatable without code/data changes.
- **Alternatives considered:** Storing provider/database credentials in catalogue settings is not selected.
- **Status:** Accepted and implemented.
- **Date:** Unconfirmed.

## ADR-011 — Build daily news from a tiered source portfolio

- **Decision:** Combine selected Linux media with official distribution, desktop, kernel, and application-ecosystem feeds. Poll each according to its publishing cadence and send every item to the existing candidate/review queue.
- **Reason:** A small set of media feeds cannot reliably sustain a daily Linux news destination. Primary sources improve release coverage and reduce dependence on a single publisher, while editorial review preserves quality and attribution.
- **Alternatives considered:** Manual daily browsing alone and automatic publication/republication are not selected.
- **Status:** Accepted and implemented with the Schema 16 source expansion.
- **Date:** 2026-09-19.

## ADR-012 — Local toolbox and moderated community before public accounts

- **Decision:** Implement browser-local favourites and shareable software/content lists, plus anonymous nickname-based topics and replies that require administrative review before public display. Use existing contact and externally configured community channels for private contact.
- **Reason:** Users can save, return, share and communicate immediately without account onboarding; review keeps the editorial operating model consistent. The operator can learn which questions and software stacks recur before investing in notifications or paid services.
- **Alternatives considered:** Public account/cloud sync, open unmoderated comments and a separate full forum. Deferred because the current request can be fulfilled with smaller operational scope.
- **Status:** Accepted and implemented as v0.13 / Schema 17.
- **Date:** 2026-10-04.

## ADR-013 — Shared remote catalogue during development

- **Decision:** Before launch, local Docker and development instances deliberately use the remote database whose curated records will become the launch dataset. Reassess test-data isolation at launch.
- **Reason:** The owner explicitly requested that local software additions become final remote catalogue records and that development not duplicate databases.
- **Status:** Accepted; development-only operational policy. Automated verification must remove its own temporary records.
- **Date:** Confirmed in the conversation on 2026-09-19; documented on 2026-10-04.
