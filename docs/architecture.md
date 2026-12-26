# Architecture

SAUYMT is a modular monolith with a single deployment and PostgreSQL database. Domain and Application use feature folders. Module boundaries are logical now; separate services would add deployment and consistency complexity without Phase 1 benefit.

Dependency direction: Web → Infrastructure → Application → Domain. Web also consumes Application contracts. Domain has no framework/Identity dependency. MemberProfile has the same identifier as its infrastructure Identity account, connected with a restrictive one-to-one FK.

Application use cases validate input, check committee/term permissions and archive state, enforce membership rules and persist a complete operation using one EF SaveChanges transaction. DbContext is the unit of work. The IClubDbContext contract exposes typed DbSets; this is a deliberate EF dependency in Application, avoiding a second generic repository/query abstraction.

Infrastructure supplies PostgreSQL mapping, Identity, local storage, access rules and reminder processing. Web composes services using dependency injection, maps policies, applies CSRF globally to unsafe MVC requests and renders reusable Razor layout components. No mediator or event bus is needed for the current synchronous workflows.

Concurrency uses a GUID Version token checked both on form submission and in EF update predicates. Checklist edits also touch their parent event to coordinate with readiness transitions. Audit rows record entity identifiers, actor identifiers, action and time, excluding sensitive values. Context SaveChanges overrides are async; use the async API for operational writes.

Notification records are persisted with task assignment, before best-effort SignalR invalidation. A five-minute background worker creates task deadline notifications using an injectable TimeProvider and unique deduplication keys. UI polling is a fallback for missed live updates. There is no durable delivery outbox or email transport yet.

Documents have exactly one typed FK to a task or supported sponsorship parent (company, request, opportunity, interaction, agreement, delivery or obligation). A PostgreSQL check constraint enforces one parent. The same storage adapter and upload validation are reused, and access is resolved from the actual parent on both upload and download. Company images use the same authorization before inline image rendering. Allowed formats remain PDF/PNG/JPG with bounded size, MIME and file-header checks. Antivirus scanning and full-content parsing remain production-hardening work.

Sponsorship is a feature folder in Domain/Application and is mapped by SponsorshipMapping in Infrastructure. Company, need/request, CRM opportunity, agreement, allocation and actual receipt are separate facts. SponsorshipOperations is organized into partial files by use case family, preserving a single transactional workflow owner. SponsorshipAccess scopes queries and mutations; SponsorshipQueries produces event-safe projections and reports. No new framework or client dependency was added.

Event operations invoke IEventSponsorshipSync inside the same SaveChanges boundary. Needs/approval changes use explicit transactions when multiple saves are required to recalculate coverage from persisted allocations. Request, agreement/item and event concurrency tokens serialize competing changes. Unique operation keys reject repeated request/task/receipt side effects; concurrent request replay resolves to the original record after rollback. SignalR invalidation follows commit; persisted notifications remain the durable source.

Sponsor obligations create ordinary WorkItems after checking source leadership and destination active membership. Their state is derived from the linked task rather than stored twice. Typed sponsor origins and operation keys extend tasks, and non-assigned destination peers cannot browse those task details/documents.

Subsequent modules will own their entities and expose explicit application operations. They must follow the same source/destination checks, typed relationships and idempotency pattern. See module-workflows.md.

## Competition and media

Competition and media feature folders expose ICompetitionDbContext and IMediaDbContext, both implemented by the same ClubDbContext. The Domain remains framework independent. CompetitionAccess and MediaAccess enforce active profiles and actual resource scope. Team recruitment creates genuine team membership without modifying committee membership. Parent competition/team concurrency tokens serialize capacity checks and multi-team restrictions.

Phase3SourceAccess resolves exactly one typed source and derives committee/term from that source. Phase3WorkAccess extends common tasks to competition/team/media sources. Phase3DocumentAccess authorizes actual research/team/request/version/album parents before delegating existing sponsorship parents. Version uploads touch both version and request tokens, preventing a concurrent submit/review from silently accepting later files. Files stay private; only album video parents accept MP4/WebM with configurable bounded size and MIME/header checks.

Module operations call Phase3WorkflowHooks inside their transaction after the first save. Hooks update semantic event checklist items, touch event/media/obligation parents, and reopen completed linked work when approval is invalidated. Task completion revalidates exact final approval, required publication and evidence. These are synchronous application consequences, not an event bus. Phase3CalendarFeed and Phase3ReminderProcessor reuse existing HTTP, persistent notification and SignalR infrastructure; common task deadlines are not duplicated as media deadlines.
