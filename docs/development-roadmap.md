# Development roadmap

## Phase 1 — Foundation and Core Operations

Layered solution, PostgreSQL/Identity, administrator-created members, committee/term policies, terms, committee/membership management, event CRUD/checklists, task assignment/history, real dashboard/calendar, private task documents, notification foundation, initial migration, development seed, Docker/CI and critical tests. See verification.md for actual verification outcomes.

Core deletions are controlled archival/deactivation. The Kanban view is a paged projection of up to twenty tasks, updated from details rather than drag-and-drop. Checklist defaults are provided; reusable templates remain an extension. Announcement read/seed support is not a full publishing workflow.

## Phase 2 — Sponsorship and Cross-Committee Workflows

Implemented: company/contact CRM, multi-line requests, assigned conversations, multi-event/request links, communication/status history, private files/company images, filtered list and draggable Kanban, board approval, support allocation and receipts, event-safe summaries/checklist synchronization, common task obligations, reminders and calendar entries. Tests cover concurrent replay, ownership, source/destination isolation, currencies and shared support without double counting. See phase-2-report.md for verification and limits.

Receipt reversals, fuzzy company matching, large-result agreement/delivery pagination, malware scanning and external-message outbox remain follow-up work.

## Phase 3 — Competition and Media Management

Implemented: competition research/categories/evaluation, multiple teams, scoped captains/members, recruitment/applications, registrations, verified results, stages and preparation checklists. Typed common tasks and genuine team sponsorship requests reuse existing operations. Media requests, assignment/Kanban, private version files, revisions, optional board approval, manual platform publishing, private event albums, semantic checklist and sponsor obligation synchronization, calendar and deduplicated reminders are implemented. See phase-3-report.md for verification.

Follow-up work includes reusable checklist templates, profile photos, large-volume query/performance tuning, richer notification delivery, malware scanning/content parsing and accessible Kanban automation across long horizontal boards. External social platform posting and automatic publication consent recognition are not implemented.

## Phase 4 — SKS, Finance and Meetings

Internal-only SKS tracking with documents/revisions; no automatic official university submissions. Finance permissions separate from committee membership, decimal/currency records, cash/in-kind separation, approval and receipt handling. Meetings/attendees/decisions with idempotent decision→task creation. Financial access tests become release blockers for this phase.

## Phase 5 — Notifications, Reporting and Archiving

Expand the existing task notification foundation to all modules. Add an email transport, preferences, durable outbox where delivery guarantees require it, announcement authoring, exports/PDF/Excel adapters, period reports and controlled handover/bulk archival. General document search, retention and storage-provider adapters belong here.

## Phase 6 — Security Hardening, Testing and Production Deployment

Threat review, MFA/account recovery, invitation expiry, production bootstrap operations, file malware scanning, encrypted/persisted key management, backup/restore drills, TLS/reverse proxy configuration, least-privilege migration/application DB accounts, monitoring, load/concurrency testing, accessibility audit and staged releases. Patch dependencies/images and recheck advisory status at deployment. These are production readiness gates, not claims made by the Phase 1 prototype.
