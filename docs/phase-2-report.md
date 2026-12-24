# Phase 2 delivery report

Date: 2026-12-24. Scope: sponsorship management and cross-committee integration on the existing modular monolith. The original request is phase-2-brief.md.

## Delivered

- Real-data sponsorship dashboard with company/stage/request counts, overdue follow-ups, currency-separated money, in-kind support and active visible tasks. Applicable term/event/company/owner/created-date filters are shared across views.
- Company/contact CRUD through creation, detail, editing and controlled archival/deactivation; owner assignment, normalized duplicate-name protection, multiple contacts and one active primary contact. Company records span terms; company images/files remain private.
- Distinct multi-line event requests, required/optional needs, priority, deadlines, benefits, sponsor ownership, statuses and documents. Unique event/operation keys prevent replay duplicates while allowing multiple intentional needs.
- Assigned, term-scoped CRM with multi-event/request associations, list/drag-and-drop Kanban, next actions/dates, cash/in-kind proposals, rejection reasons and actor-attributed status/communication history. Invalid transitions restore the card and show the server's error; detail forms provide a keyboard alternative.
- Pending agreements, multiple support lines, compatible bounded need allocations, board approval/cancellation and separate append-only actual receipts. Partial support and partial receipt remain distinct. A shared support line is not counted at full value in several event reports.
- Sponsor obligations create common tasks, including validated media/other committee destinations. Assignees manage the same task status/proof; private sponsor tasks are hidden from unassigned destination peers.
- Event-safe summaries show needs, owners, conversation counts, approved providers, support shares, expected deliveries and obligations. Required need coverage controls the semantic sponsor checklist; event/need changes flag review without automatically cancelling contracts.
- Private document upload/download through existing size/MIME/header checks and storage abstraction. Typed parent checks extend to companies, requests, conversations, interactions, agreements, deliveries and obligations; authorized company images can render inline.
- Persisted notifications, SignalR refresh, configurable follow-up/proposal/delivery reminders and calendar entries. Obligation deadlines reuse common task notifications/calendar entries. Completed deliveries no longer appear as expected deliveries.
- Explicit Development-only fictional seeding for source/sponsor/media accounts, companies, multiple contacts and research conversations. No sample/default credentials exist in the repository or Production path.

## Model and migration

New entities: Company, CompanyContact, CompanyAssignment, SponsorshipRequest, SponsorshipRequestItem, SponsorshipRequestAssignment, SponsorshipOpportunity, SponsorshipOpportunityAssignment, SponsorshipOpportunityEvent, SponsorshipOpportunityRequest, SponsorshipInteraction, SponsorshipStatusHistory, SponsorshipAgreement, SponsorshipAgreementItem, SponsorshipAgreementAllocation, SponsorshipDelivery and SponsorObligation.

Extended entities: Committee (routing flag), EventChecklistItem (semantic sponsorship flag), WorkItem (typed sponsorship origin and operation key), Document (exactly one typed task/sponsorship parent). No duplicate task or finance subsystem was created.

Migration **20261224090337_SponsorshipWorkflows** was generated, inspected and applied to the existing PostgreSQL database. Before application, an ignored `.local/phase1-before-phase2.dump` backup and record-ID snapshot were created. Before adding examples, all existing **3 members, 2 events, 2 tasks, 1 document and 6 memberships** had identical ID lists after the upgrade. The migration preserved tables/records and only marked one default sponsor checklist row per event without changing its completion state. No database reset was performed.

`dotnet ef migrations has-pending-model-changes` reports no pending changes; an idempotent SQL script is saved locally in `.local/phase2-migration.sql`.

## Authorization and consistency

Committee.IsSponsorship is board-configured and unique; committee names/global leader role labels do not confer sponsorship privileges. Requests derive source scope from the authorized event. Sponsor members see assigned opportunities, source users receive safe projections, agreement decisions are board-only, and destination task membership is checked independently. Direct company/conversation/file access by event-only users is rejected. Inactive profiles are filtered from sponsor resources.

Need creation and approval-driven coverage use explicit transactions. Request keys, task keys, receipt keys, join uniqueness and parent Version tokens prevent duplicate effects or silent competing edits. Coverage derives from approved allocations; receipts derive from actual rows, capped by commitment. All calculations use decimal and explicit currency. Per-event financial reports use allocations and proportional receipt shares, not whole-contract copying.

See modules/sponsorship.md, authorization-matrix.md, database-design.md and workflows/ for exact boundaries and Mermaid diagrams.

## Verification

| Check | Outcome |
|---|---|
| Initial Phase 1 baseline, before behavioral changes | 37 passed after restarting the existing local PostgreSQL cluster |
| Restore using local .NET 10 SDK | Passed; approved restore was needed for sandbox access to user NuGet configuration |
| Debug and Release builds | Passed, zero compiler/Razor warnings or errors |
| Final Release xUnit run | **72 passed, 0 failed, 0 skipped**: 30 unit + 42 PostgreSQL/HTTP integration |
| Migration against the existing app database | Passed; original IDs preserved |
| Migration model consistency / idempotent script | Passed / generated |
| Release publish | Passed into ignored `.local/publish` |
| Compose configuration | Passed |
| Docker image/container execution | Not run: Docker daemon is unavailable |
| Real Edge browser scenario | Passed with six separate authenticated accounts |
| Final read-only Release browser check | Passed, including complete/partial expected-delivery calendar behavior |

The final test suite includes all original 37 cases and 35 new cases. New coverage includes company/contact edits, normalization, multi-term company conversations/filtering, distinct/replayed/concurrent requests, assignment scope, valid/invalid stages, interactions, board approval, partial support/receipt, multi-firm coverage, shared-event allocations, currency separation, notification/reminder deduplication, task obligations, event cancellation/review, private documents, manual-checklist bypass prevention and HTTP page rendering/access checks.

Tests use real PostgreSQL and actual migrations, with independently generated fixture databases; no application database was dropped. The test host uses an explicit larger login quota for independent test accounts sharing a single test-server IP; production defaults remain ten requests/minute plus Identity's five-attempt lockout.

## Browser scenario actually exercised

Playwright used the existing Edge browser in headless mode. Six accounts were used: event leader, sponsorship leader, two sponsorship members, SuperAdmin board approver and a media assignee. The event leader created a fictional AI Workshop and separate **100-person catering** and **5,000 TRY** requests. The sponsor leader assigned the two members; each created a linked company conversation, progressed three stages by actual drag/drop, exercised a rejected backward move and added contact history. The leader created support lines/allocations, and the board approved each agreement. The event sponsor checklist stayed pending after the first need and completed after both were covered.

A sponsor logo/artwork obligation was assigned to the media member through the common task system, completed there and given an evidence note. Catering delivery was recorded as **40/100** and cash as **5,000/5,000**, with separate Partial/Delivered states reflected in the event summary. Notifications were generated and expected delivery appeared on the calendar. A final read-only check verified that a completed cash line is excluded from expected deliveries while the partial catering line remains. All sponsorship pages, authorized company/contact form, dark/light theme and mobile width were checked without JavaScript errors in the passing checks.

Initial automated attempts required adjustments for horizontal native drag targeting and repeated-login rate limiting. The passing run used adjacent visible drag targets and preserved authenticated contexts without weakening the application's login limit. Fictional intermediate examples were retained rather than deleting records. No email, WhatsApp or external university action was sent.

Ignored local artifacts: `.local/phase2-browser-result.json` contains the completed scenario URLs; `.local/screenshots/phase2` contains event summary, dashboard, dark theme, Kanban and mobile captures. Generated account secrets/cookie states remain only under ignored `.local`; do not publish them.

## Known limits and next phase

- Actual Docker/Linux-container execution and remote GitHub Actions were not verified; the daemon remains stopped. No GitHub push or remote changes were made, and the workspace is still not initialized as a Git repository.
- Receipt reversal/correction, full finance/inventory accounting, external email/WhatsApp, exchange-rate conversion, fuzzy company matching and automatic company merges are not included. Approved support lines are immutable; replacement contracts use a new conversation.
- Company/request/opportunity views paginate by twenty; the Kanban uses that page. Agreement/delivery result sets are filtered but not paginated. Some multi-collection EF reads emit query-splitting warnings; high-volume benchmarking/tuning remains future hardening work.
- VSTest emits its existing artifact-directory fallback notice with the pinned test SDK. Test results are successful; no cases were skipped.
- Malware scanning, durable external-message outbox, production TLS/proxy/key protection, backup-restore drills, load testing and a full accessibility audit remain later production gates.
- Phase 3 should add competition/team/application tracking and a full media request/revision/approval/publishing module, reusing existing task/document/notification boundaries. Current media sponsor obligations are ordinary tasks, not a full media module.
