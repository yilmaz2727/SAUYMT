# Verification — Phase 2

Date: 2026-12-24. Detailed results, browser scenario, preservation evidence and known limits: [Phase 2 report](phase-2-report.md). The earlier [Phase 1 report](verification-phase-1.md) is retained as historical evidence.

| Check | Result |
|---|---|
| Phase 1 baseline | 37 passed after restarting the existing local PostgreSQL cluster |
| .NET SDK / database | Project-local SDK 10.0.405, runtime 10.0.16, PostgreSQL 18 |
| Restore | Passed using project NuGet.Config; sandbox-required approval used for configuration access |
| Debug build | Passed, zero warnings/errors |
| Release build | Passed, zero warnings/errors |
| Final Release tests | **72 passed, 0 failed, 0 skipped** (30 unit + 42 real PostgreSQL/HTTP integration) |
| Existing database migration | 20261224090337_SponsorshipWorkflows applied successfully |
| Original data preservation | All pre-upgrade member/event/task/document/membership IDs retained before development seeding |
| Pending model changes | None |
| Idempotent SQL migration script | Generated locally |
| Release publish | Passed |
| Docker Compose configuration | Passed |
| Docker image/container tests | Not run; daemon unavailable |
| Six-account browser scenario | Passed: requests, assigned CRM, drag/drop and rollback, history, board approval, checklist, obligation, partial/full receipt |
| Final read-only Release browser | Passed: sponsor pages/company contact form, completed vs partial calendar deliveries, themes/mobile |

The browser scenario created only fictional, labelled development data. Original records were not reset. A local ignored pg_dump backup and pre/post record-ID snapshots were retained. Per-event reports were tested to allocate a shared 5,000 TRY commitment as 2,500 to each event rather than counting 5,000 twice; currencies remain separate.

No remote GitHub workflow was executed and no push/deployment occurred. Docker configuration validation does not establish container-runtime success. Production hardening, receipt reversal/finance, full media/competition management, external messaging and exports remain outside this delivery. See [roadmap](development-roadmap.md) and [sponsorship scope](modules/sponsorship.md).

Artifacts remain under ignored .local and test-project TestResults directories. Local sample credentials and browser cookie states must never be committed or uploaded. Existing VSTest artifact-directory and some EF multi-collection query notices are documented in the detailed report.
