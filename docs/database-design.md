# Database design

The EF Code First schema is defined in ClubDbContext and versioned under Infrastructure/Persistence/Migrations. The initial migration creates Identity and Phase 1 operations; additive migrations extend sponsorship and competition/media without replacing that history.

```mermaid
erDiagram
    ApplicationUser ||--|| MemberProfile : profile
    ApplicationUser }o--o{ ApplicationRole : identity_user_roles
    MemberProfile ||--o{ CommitteeMembership : joins
    Committee ||--o{ CommitteeMembership : has
    AcademicTerm ||--o{ CommitteeMembership : scopes
    Committee ||--o{ ClubEvent : operates
    AcademicTerm ||--o{ ClubEvent : contains
    MemberProfile ||--o{ ClubEvent : responsible
    ClubEvent ||--o{ EventChecklistItem : prepares
    MemberProfile o|--o{ EventChecklistItem : assigned
    Committee ||--o{ WorkItem : owns
    AcademicTerm ||--o{ WorkItem : scopes
    ClubEvent o|--o{ WorkItem : linked_same_scope
    WorkItem ||--o{ WorkItemAssignment : assigns
    MemberProfile ||--o{ WorkItemAssignment : receives
    WorkItem ||--o{ WorkStatusHistory : records
    WorkItem ||--o{ Document : attaches
    MemberProfile ||--o{ Notification : receives
    AcademicTerm ||--o{ Announcement : contains
    AuditLog {
        bigint Id PK
        uuid ActorId
        uuid EntityId
        string EntityType
        string Action
        timestamptz OccurredAt
    }
    CommitteeMembership {
        uuid Id PK
        uuid CommitteeId FK
        uuid TermId FK
        uuid UserId FK
        bool IsLeader
    }
    ClubEvent {
        uuid Id PK
        uuid CommitteeId FK
        uuid TermId FK
        uuid ResponsibleId FK
        numeric EstimatedBudget
        timestamptz StartsAt
        timestamptz EndsAt
        uuid Version
        bool IsArchived
    }
    WorkItem {
        uuid Id PK
        uuid CommitteeId FK
        uuid TermId FK
        uuid EventId FK
        timestamptz DueAt
        uuid Version
        bool IsArchived
    }
```

All operational Entity descendants have CreatedAt, UpdatedAt, CreatedBy, UpdatedBy and Version. Actor fields are historical identifiers; audit records intentionally do not cascade with accounts or duplicate sensitive field values. AuditLog is append-only in application usage; database administrators remain trusted.

Important constraints/indexes:

- Unique student number, committee name and term name; normal Identity normalized username/email indexes.
- Unique active-term partial index; checks prohibit reversed term boundaries and active+archived terms.
- Unique `(CommitteeId, TermId, UserId)` memberships and user/term lookup index.
- Event date/budget checks, estimated budget `numeric(14,2)`, event scope/date index and alternate key `(Id, CommitteeId, TermId)`.
- Optional task event link uses `(EventId, CommitteeId, TermId)` → event alternate key, so a valid event identifier alone cannot cross committee/term boundaries.
- Unique `(WorkItemId, UserId)` task assignments; scope/deadline task index.
- Unique `(UserId, DeduplicationKey)` notifications and unread/date lookup index.
- Unique opaque storage key and task FK for every document.
- Audit entity/time index and GUID concurrency tokens for ordinary edits.

Critical operational FKs are restrictive. Assignment children allow cascade/orphan removal; deleting their operational parent is not exposed by the app. Archival and account/committee deactivation preserve history. Required same-scope active membership for event responsibility/checklist/task assignments is also checked in use cases; those checks are not a substitute for the actual profile FKs.

Dates are UTC `timestamp with time zone`, except date-only term boundaries. Money never uses floating-point storage. Future finance tables must add explicit currency and separate in-kind sponsorship from cash.

Competitions/teams, full media management, SKS, finance/budgets, meetings, guests, checklist templates and exports remain in their roadmap phases. Sponsorship is now implemented as below.

## Phase 2 schema

Migration `20261224090337_SponsorshipWorkflows` adds seventeen sponsorship entity tables and extends committees, checklist items, tasks and documents without removing Phase 1 records. The checklist event index becomes a filtered unique semantic-item index. One existing default sponsor checklist row per event is marked without changing its completion status.

```mermaid
erDiagram
    Company ||--o{ CompanyContact : contacts
    Company ||--o{ CompanyAssignment : owners
    MemberProfile ||--o{ CompanyAssignment : assigned
    Company ||--o{ SponsorshipOpportunity : conversations
    CompanyContact o|--o{ SponsorshipOpportunity : same_company_contact
    AcademicTerm ||--o{ SponsorshipOpportunity : scopes
    Committee ||--o{ SponsorshipOpportunity : operates
    SponsorshipOpportunity ||--o{ SponsorshipOpportunityAssignment : owners
    MemberProfile ||--o{ SponsorshipOpportunityAssignment : assigned
    ClubEvent ||--o{ SponsorshipRequest : needs
    SponsorshipRequest ||--|{ SponsorshipRequestItem : lines
    SponsorshipRequest ||--o{ SponsorshipRequestAssignment : owners
    SponsorshipOpportunity ||--o{ SponsorshipOpportunityEvent : links
    ClubEvent ||--o{ SponsorshipOpportunityEvent : linked
    SponsorshipOpportunity ||--o{ SponsorshipOpportunityRequest : addresses
    SponsorshipRequest ||--o{ SponsorshipOpportunityRequest : linked
    SponsorshipOpportunity ||--o{ SponsorshipInteraction : history
    SponsorshipOpportunity ||--o{ SponsorshipStatusHistory : transitions
    SponsorshipOpportunity ||--o| SponsorshipAgreement : contract
    SponsorshipAgreement ||--|{ SponsorshipAgreementItem : promises
    SponsorshipAgreementItem ||--o{ SponsorshipAgreementAllocation : allocates
    SponsorshipRequestItem ||--o{ SponsorshipAgreementAllocation : covered
    SponsorshipAgreementItem ||--o{ SponsorshipDelivery : receipts
    SponsorshipAgreement ||--o{ SponsorObligation : promises_in_return
    SponsorObligation ||--|| WorkItem : existing_task
```

Unique indexes cover normalized company name, company owners, active primary contact, request operation key per event, request owners, conversation owners/event/request links, agreement per conversation, allocation per support-item/need, receipt operation key per item and obligation task/key. Opportunity contact selection uses `(ContactId, CompanyId)` against a contact alternate key. Requests reference `(EventId, SourceCommitteeId, TermId)` against the event alternate key.

Task sponsor origins are typed nullable FKs constrained to at most one; OperationKey has a partial unique index. Documents have typed nullable sponsorship parents and a `num_nonnulls(...) = 1` check, preserving task documents while rejecting missing/ambiguous parents. Committee.IsSponsorship and checklist IsSponsorship use filtered unique indexes. New FKs are restrictive; no sponsorship delete endpoints exist.

Amounts/quantities use `numeric(18,2)` and positive checks. A value means money only for Cash; kind, unit and currency determine interpretation. Cross-row allocation/receipt caps require transactional application checks and parent concurrency tokens. Event reports use allocated shares, not repeated full commitments.

Local upgrade compared pre/post IDs for all existing members/events/tasks/documents/memberships and retained an ignored pg_dump backup. Never treat the generated Down migration as a data-preserving live rollback; use backups and reviewed forward corrections.

## Phase 3 schema

Migration `20261224185915_CompetitionMediaWorkflows` adds nineteen module tables: eleven competition tables (research/category/evaluation/stage, team/member/opening/application/registration/stage-result/checklist) and eight media tables (request/assignment/version/review/history/publishing-plan/album/item). Committee routing flags and typed task/document/request links extend existing tables. SponsorshipRequest.EventId becomes nullable; an exactly-one-source check requires EventId or CompetitionTeamId. Each source has its own unique operation-key index and restrictive composite scope FK.

Competition and team alternate keys include committee/term. Common tasks and media sources use these composite keys to prevent mismatched scopes. Approved media versions and publishing plans use `(VersionId, RequestId)` ownership keys, so another request's version cannot be attached by ID substitution. Documents preserve the exactly-one-parent check across all thirteen supported parents. All operational entities retain GUID optimistic concurrency tokens and restrictive foreign keys.

Media operation keys, version numbers per request, assignees, applications per opening/member, memberships per team/member, registration per team and results per team/stage have unique constraints. Academic history is archived rather than deleted. Money uses numeric(18,2); no in-kind quantity is treated as cash.

The migration marks at most one legacy default checklist per event/title with a semantic media kind, preserving status, IDs and completion history. After explicit application on 2026-12-25, all **832 pre-upgrade identifiers** across existing Id-bearing tables remained present. The pre-upgrade pg_dump and before/after snapshots are ignored local artifacts.

```mermaid
erDiagram
    CompetitionCategory ||--o{ Competition : classifies
    Competition ||--o{ CompetitionEvaluation : evaluated
    Competition ||--o{ CompetitionStage : defines
    Competition ||--o{ CompetitionTeam : enters
    CompetitionTeam ||--o{ CompetitionTeamMember : includes
    CompetitionTeam ||--o{ CompetitionTeamOpening : recruits
    CompetitionTeamOpening ||--o{ CompetitionTeamApplication : receives
    CompetitionTeam ||--|| CompetitionTeamRegistration : tracks
    CompetitionTeam ||--o{ CompetitionChecklistItem : prepares
    CompetitionTeam o|--o{ SponsorshipRequest : needs
    CompetitionTeam o|--o{ WorkItem : prepares_with
    MediaRequest ||--o{ MediaContentVersion : versions
    MediaContentVersion ||--o{ MediaReview : reviewed
    MediaContentVersion ||--o{ Document : private_files
    MediaRequest ||--o{ MediaPublishingPlan : plans
    MediaContentVersion ||--o{ MediaPublishingPlan : exact_final
    SponsorObligation o|--o{ MediaRequest : fulfilled_by
    ClubEvent ||--o{ MediaAlbum : archives
    MediaAlbum ||--o{ MediaAlbumItem : contains
    MediaAlbumItem ||--o{ Document : private_asset
```
