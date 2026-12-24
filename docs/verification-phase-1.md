# Phase 1 verification report

Date: 2026-12-23 (Europe/Istanbul). This report supersedes the original pause checkpoint in DEV_STATUS.md.

## Verified environment

Windows, project-local .NET SDK 10.0.405 with ASP.NET Core/.NET runtime 10.0.16, PostgreSQL 18, Node 24.15.0 and the existing Microsoft Edge browser. The normal system SDK is .NET 9; commands used the local .NET 10 SDK. No system SDK or existing PostgreSQL service was replaced.

An isolated development cluster was created in `.local/postgres`, bound to 127.0.0.1:55432, with generated credentials kept in ignored `.local/devsettings.json`. Initial migration `20261223185924_InitialCreate` was applied, Identity roles and the initial administrator were provisioned, and opt-in Development sample data was inserted. Real PostgreSQL connections, not in-memory substitutes, were used for the app and integration tests.

## Executed checks

| Check | Result |
|---|---|
| `dotnet --info` using local SDK | SDK 10.0.405 / runtime 10.0.16 |
| `dotnet restore SAUYMT.sln --configfile NuGet.Config` | Passed for all six projects |
| `dotnet tool restore` | dotnet-ef 10.0.16 restored |
| `npm install --no-audit --no-fund` / `npm run vendor` | Passed; pinned client assets copied |
| `dotnet build SAUYMT.sln --no-restore` | Passed, zero warnings/errors |
| `dotnet build SAUYMT.sln --no-restore --configuration Release` | Passed, zero warnings/errors |
| `dotnet publish src/SAUYMT.Web --no-restore --configuration Release --output .local/publish` | Passed |
| Initial migration and explicit provisioning | Applied to local PostgreSQL |
| `dotnet ef migrations has-pending-model-changes --no-build ...` | No pending model changes |
| `dotnet ef migrations script --idempotent --no-build ...` | Generated `.local/migration.sql` |
| `dotnet test SAUYMT.sln --no-restore --configuration Release --logger trx` | **37 passed, 0 failed, 0 skipped** |
| `docker compose config --quiet` with temporary non-secret validation values | Passed |
| Real web host at http://localhost:5080 | Started successfully, final preview uses Release build / Development environment |
| Edge browser end-to-end smoke | Passed; details below |

The final Release tests rebuilt the updated code after a final timezone presentation correction. Publish was then refreshed with `dotnet publish src/SAUYMT.Web --no-build --no-restore --configuration Release --output .local/publish`; source, Release output and local publish artifacts are current.

Restore initially failed inside the sandbox because the user-level NuGet.Config was unreadable; using the project config in an approved restore completed successfully. Earlier package selection 10.0.13 was blocked by NuGet security audit, then replaced with patched Identity/EF 10.0.16. A task reassignment tracking defect and a mobile drawer close-button obstruction were found and fixed before final verification. A temporary model-table naming mismatch was corrected without changing the initial schema. All final test results above include these fixes.

## Test coverage actually executed

16 unit cases cover applicable checklist percentages, all-inapplicable/empty cases, rounding, terminal task states, overdue boundaries, Istanbul conversion and UTC date rollover.

21 PostgreSQL/HTTP integration tests cover:

- Initial event/checklist creation, UTC persistence and audit records.
- Invalid event dates, required checklist/readiness rules and stale/concurrent edits.
- Role versus committee/term isolation; member read-only scope and board access.
- Task assignment validation/deduplication, replacing assignees, assignment notifications, status/history/completion and deduplicated reminders.
- Membership uniqueness and the composite FK blocking cross-committee event/task links.
- Archived event and archived-term write protection.
- Real Identity login/logout, CSRF rejection, inactive session revocation, initial password change and five-attempt account lockout.
- HTTP authorization on resources/documents/admin pages, spoofed file rejection, storage key path-traversal rejection, core Razor page rendering and calendar feed.

Each integration run created a uniquely named `sauymt_tests_<guid>` database, migrated it and removed that fixture-owned database after the run. TRX reports are under the ignored test-project TestResults directories. Test tooling emits an informational `VSTEST_ARTIFACTS_DIRECTORY` fallback notice with Microsoft.NET.Test.Sdk 17.14.1; all cases execute successfully. Updating that tooling can be done separately.

## Browser verification

Playwright 1.57.0 was installed only under ignored `.local/browser` and used the existing Edge executable in headless mode. Verified actual form submissions for login and initial password replacement, administrator-created user, dynamic committee, leadership assignment, event creation with Turkish decimal input, checklist completion (7% after one of fourteen items), task creation, completion/history and PDF upload. Also checked authenticated dashboard/calendar loading, theme switching, mobile width without horizontal overflow and opening/closing the mobile menu. No page JavaScript errors or failed HTTP resource responses occurred in the passing smoke run.

A final read-only browser check against the updated Release preview also passed. Screenshots remain locally in `.local/screenshots`: login.png, dashboard.png, dashboard-dark.png, mobile.png and work-details.png. Browser-created development records are fictional and labelled “Örnek”. They are not club operational data.

The browser run changed the local administrator's initial password. Its generated current value is stored only in the `CurrentPassword` field of ignored `.local/devsettings.json`. Fresh provisioning does not create that field or assume a default password.

## Unverified and deferred

- Docker daemon is unavailable (`npipe docker_engine` not found); actual image build, container startup, Docker-volume behavior and Linux container runtime have **not** been verified locally. Compose syntax/interpolation is verified. CI includes a Docker image build, but that workflow has not been run remotely.
- GitHub Actions configuration is created but not triggered. No GitHub push, remote repository change or deployment was performed. The initial folder was not a Git repository.
- Production TLS/proxy/key encryption, backup/restore, malware scanning, distributed notification delivery, load testing and a full accessibility audit are Phase 6 gates. This is a verified local Phase 1 foundation, not a claim of production certification.
- Finance, sponsorship, media, competitions, SKS, meetings, guest pool and cross-module request idempotency are not implemented; no tests for those future features are claimed.
- Invitations/email/password-reset delivery, profile photo workflow, reusable checklist templates, full announcement CRUD, general document search/retention, reports and PDF/Excel export remain deferred. Current announcements are seed/read only; current documents attach only to tasks.
- The Kanban is a paged view of up to twenty tasks, not drag-and-drop. Notification listing shows the latest one hundred entries. Local file validation checks file headers but does not parse or scan full content.

Next delivery: Phase 2 sponsorship CRM and authorized, idempotent cross-committee workflows as described in development-roadmap.md.
