# Phase 3 development coordination

Integration branch: feature/phase-3-competition-media. No push or merge into main is authorized. Existing sibling worktrees are reused. Up to four concurrent agents including Lead are available, so experts run in dependency-aware waves.

## Ownership

- Competition: Domain/Competitions/**, Application/Competitions/**, Web/Controllers/CompetitionController.cs, Web/Views/Competition/**, Web/wwwroot/js/competition.js, Infrastructure/Persistence/CompetitionMapping.cs, tests named Competition* and competition module/workflow docs.
- Media: Domain/Media/**, Application/Media/**, Web/Controllers/MediaController.cs, Web/Views/Media/**, Web/wwwroot/js/media.js, Infrastructure/Persistence/MediaMapping.cs, tests named Media* and media module/workflow docs.
- Integration: Application/Integration/Phase3WorkflowHooks.cs and module task/calendar/reminder integration helpers coordinated with Lead. No central file edits without Lead approval.
- Security: read-only review and findings. No database mutations.
- QA: tests/SAUYMT.IntegrationTests/Phase3* and tests/SAUYMT.UnitTests/Phase3*, isolated tests and browser scenarios. Shared fixture changes go through Lead.
- Lead exclusively: Committee, WorkItem, Document, EventChecklistItem and sponsorship source extensions; ClubDbContext, migrations, Program/DI, central authorization, shared layout/calendar/upload endpoints, root docs and merging.

## Common contracts

Application/Integration/Phase3Contracts.cs contains typed source authorization, transactional workflow hooks and a calendar feed contract. Domain modules remain framework independent. Module persistence contracts ICompetitionDbContext and IMediaDbContext inherit IClubDbContext, exposing typed DbSets. Lead implements both on the single ClubDbContext after modules merge and supplies their scoped DI registrations. Agents may build module source without touching central context/DI.

Competition namespace: SAUYMT.Domain.Competitions / SAUYMT.Application.Competitions. Competition has Id, CommitteeId, TermId, Title and IsArchived. CompetitionTeam has CompetitionId/Competition, CaptainId and IsArchived; membership is independent of committee membership so recruits need no fabricated unit membership. CompetitionAccess exposes RequireCompetitionAsync(id, manage, ct) and RequireTeamAsync(id, manage, ct).

Media namespace: SAUYMT.Domain.Media / SAUYMT.Application.Media. MediaRequest has CommitteeId (destination), SourceCommitteeId, TermId and typed nullable EventId, CompetitionId, CompetitionTeamId, SponsorshipAgreementId, SponsorObligationId, AnnouncementId. General content uses explicit source scope. Cross-module competition FKs are mapped centrally after merge. Source access is delegated to IPhase3SourceAccess; no text names or permissive stub authorization in production. MediaAccess exposes RequireRequestAsync(id, manage, ct). Final approval is bound to a specific MediaContentVersion, is invalidated by a new revision and is separate from actual publication. Hook calls occur in a transaction after persistence; hooks update cross-module checklist/obligations without duplicating WorkItems.

Lead adds Competition/Media routing flags through committee management and typed document/task parents. Module agents must not widen existing file handlers. Version uploads should reserve a version record, then use the central private document upload endpoint with mediaContentVersionId; it can carry several files. Large album videos require explicit configurable limits/type signatures and private access. No generated music or speech is added.

## Isolation and verification

No agent migrates or seeds the app database. Test databases use random fixture-owned names only. The shared local SDK is in the root .local/dotnet; use a worktree-specific DOTNET_CLI_HOME and restore cache under root .local/agents if needed. Worktree paths outside the writable root may need approved exec writes; do not bypass sandbox restrictions. Each agent commits only owned files on its own feature branch. Lead inspects and merges into the integration branch, applies reviewed migration after backup, and owns final Release/regression/browser verification.
