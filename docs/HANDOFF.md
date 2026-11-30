# Handoff

Updated: 2026-10-09. Current workspace: `C:\Users\Administrator\Documents\ChatGPT\Linux Atlas`.

## Latest completed work

2026-10-09: Added `linux-affinity-installer` to the remote catalogue (356 published applications). Seeds: `applications-linux-affinity-installer.json` and `application-translations-linux-affinity-installer.json`. This is a community Wine setup, not an official native Affinity release. README announces future development stopped; no standard installer license was confirmed. Two channels (AppImage Wine 10.10 bundle and Python/PyQt6 guide), one upstream screenshot and upstream-provided colour mark are included. JSON, bilingual public API and `--verify-operations` passed; no schema change. Image URLs are repository references, but browser image rendering has not been verified due to local Schannel/TLS failures. No additional scheduled monitor was enabled for this halted project.

2026-10-09: PhotoCraft was published to the remote catalogue (355 applications total). New seeds are `applications-photocraft.json` / `application-translations-photocraft.json`; weekly release RSS was appended to `monitoring-sources.json`. Official README and v0.5.0 release assets establish Linux formats and early-alpha status. Native Linux is accurate; do not label the standalone Flatpak bundle as a Flathub app. Nine screenshots and official colour icon reference upstream repository assets. Public API verification passed for Chinese/English, five channels and nine screenshots; no schema change.

Source/assets/docs were recovered from the previous `outputs/LinuxAtlas` folder into this workspace. The existing empty Git repository remains intact (master, no commits). Local `.env` was copied separately and is ignored; keys/generated output were not imported. Do not resume editing the old source location.

v0.13 implements `/saved` browser-local toolbox, per-detail save/share actions, shareable lists with recipient import, `/community` anonymous topics/replies, and the admin “社区话题审核” panel. Migration `017_community.sql` is applied to the remote database. No real catalogue record or user password was changed by verification.

## Key files

- `Modules/Community/Endpoints.cs`, `Infrastructure/017_community.sql`: reviewed topic/reply storage and APIs.
- `wwwroot/engagement.js`, `community.js`, `admin-discussions.js`, `engagement.css`: toolbox/share/community/admin UI.
- `public.js`, `editorial.js`, `navigation.js`, `admin-community.js`, `shared.js`: existing UI integration.
- `tests/engagement.mjs`, `tests/community-api/`: focused verification, with temporary API records cleaned after testing.
- `tests/community-admin.mjs`: optional browser check launched by the API suite with a temporary admin when `COMMUNITY_BROWSER_CHECK=yes`.
- `Start-Test.ps1`: now includes engagement browser checks in its default browser suite.
- `docs/COMMUNITY_OPERATIONS.md`: daily/weekly operating workflow, limits and follow-up product ideas.

## Current facts and gaps

Verified: Schema 17, 356 published software, 17 enabled news feeds, 133 candidates, eight desktop galleries of 20 images each. Public email/WeChat/Telegram/Knowledge Planet were empty at the 2026-10-04 check; provide real contacts through admin settings. Do not fabricate them or publish invented discussion activity.

The owner explicitly uses the remote catalogue as the shared development/future launch dataset. Local admin writes are intended to persist there. Tests must clean their own temporary records and avoid existing user/password changes. Revisit isolation before public launch.

Favourites have no cloud sync; clearing browser data removes them. Community nicknames have no identity verification. No email/status notifications, anonymous edits, private messages, analytics or payment functionality exists.

Docker Engine was stopped/unavailable; container startup remains unverified. Dependency compilation succeeds, but NuGet vulnerability metadata fetch emitted NU1900. Git has no historical commits, so earlier change chronology comes from documents, not commit history.

## Running and verification

```powershell
dotnet build LinuxAtlas.slnx -c Release
dotnet run --project src/LinuxAtlas.Web -- --migrate
$env:NewsCollection__Enabled='false'
$env:Monitoring__Enabled='false'
dotnet run --project src/LinuxAtlas.Web -- --urls http://127.0.0.1:5083
```

In another terminal (defaults target 5083):

```powershell
dotnet run --project tests/community-api/CommunityApi.csproj
Set-Location tests
npm ci
$env:CHROME_PATH='C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
node engagement.mjs
```

API suite connection uses `ConnectionStrings__Atlas` or existing .NET user secrets. It must match the web host's database. It creates a unique temporary administrator, topic and reply; `finally` removes these plus their audit entries. The browser suite uses local browser data and mock untrusted content, and does not submit community posts.

Docker: start Docker Desktop, then `./Start-Test.ps1` (port 5081) or `./Start-Docker.ps1` (port 5080). Both use `.env`; scheduled workers are disabled only in the test Compose. Do not use the older generic mutation smoke suite as the default verification path for this feature.

Final validation passed: 12 toolbox/community browser checks and 18 community API checks including the admin UI. A development preview was launched at `http://127.0.0.1:5084`; verify availability rather than assuming it persists across sessions. Repeated API-suite runs against one host consume the actual IP submission quota; use a fresh development host between full runs, preserving the production limit.

## Next useful task

Configure a real contact channel, seed real operator-led discussions manually, and operate the review queue for a week. Then select one evidenced improvement (structured install reports, feedback closure, verified moderator replies). Update state/handoff after work and decisions only when actually agreed.
