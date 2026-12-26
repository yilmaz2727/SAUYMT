# Authorization matrix

| Operation | SuperAdmin | Configured board role | Committee leader | Member |
|---|---|---|---|---|
| Users, personal contact data and global role assignment | Yes | No | No | No |
| Create/edit/deactivate committees | Yes | Yes | No | No |
| Assign/remove memberships and leadership | Yes | Yes | No | No |
| Create/edit/archive terms | Yes | Yes | No | No |
| Read events/tasks/documents | All committees | All committees | Own committee + term | Own committee + term |
| Create/edit/archive event/task/checklist | All open scopes | All open scopes | Own open committee + term | No |
| Change task status | All open scopes | All open scopes | Own open committee + term | Assigned tasks in own open scope |
| Upload task documents | All open scopes | All open scopes | Own open committee + term | No |
| Read/mark notifications | Own only | Own only | Own only | Own only |
| Read archived operations | Same resource scope | Same resource scope | Historical membership scope | Historical membership scope |

Board roles default to President and VicePresident, configurable via `Authorization:Board:Roles` (environment array keys `Authorization__Board__Roles__0`, etc.). SuperAdmin is always an administrator. This configuration is trusted deployment configuration, not editable by ordinary members.

Committee leadership is determined by CommitteeMembership.IsLeader for the resource's academic term. The global CommitteeLeader role alone grants no access to another committee; even leadership in another term grants no access to this term. A user can hold multiple memberships. Board membership assignment is the explicit mechanism for leadership handover.

MVC policies protect administrative actions. Resource handlers call the same access service used inside application mutations. Queries are scoped before materialization, calendar feeds are scoped, and document downloads authorize their parent task. Inactive users are rejected during cookie validation; security stamps are checked every request so changed roles invalidate old sessions.

Member-facing committee screens expose names/department, not private phone/email fields. User management contacts are SuperAdmin-only. Financial transaction permissions are deferred with the finance module; Phase 1 estimated event budgets are planning inputs managed by event editors, not finance records.

## Sponsorship resource permissions

| Operation | Board / SuperAdmin | Sponsorship leader | Sponsorship member | Event manager / member | Other committees |
|---|---|---|---|---|---|
| Company pool / personal company contacts | Read/manage | Read/manage | Read | No | No |
| Request creation / need editing | Authorized event | Own authorized source event | Own authorized source event | Manager: own events; member: read | Authorized source events only |
| Request assignment/stage | Yes | Own sponsorship scope | Read | Safe summary | No |
| Opportunity read/update | Yes | Own committee/term | Assigned only | No independent sponsor access | No |
| New opportunity | Yes | Own scope | Assigned requests and self assignment | No | No |
| Agreement draft/allocation/receipts | Yes | Own scope | Assigned agreement read/document scope | Safe support shares only | No |
| Agreement approval/cancellation | Yes | No | No | No | No |
| Sponsor tasks / cross-committee obligations | Yes | Source leadership + destination membership check | Own task status | Own assigned tasks | Assigned tasks / destination leadership |
| Private documents | Actual typed parent | Actual typed parent | Assigned-parent scope | Request files only | Assigned task/obligation proof |

Persisted Committee.IsSponsorship and term memberships determine scope, not names or a global CommitteeLeader label. Historical sponsorship membership permits company-pool reads; writes require open membership/term as appropriate. Opportunities are filtered before loading and direct URLs/downloads reauthorize. Inactive profiles are excluded from sponsorship queries even if stale claims contain a role.

Event projections deliberately expose need targets, event support shares, approved company names, owner names and progress; they exclude private contacts, negotiation notes and unrelated whole-contract finance. Non-assigned destination peers cannot browse a sponsor task solely through committee membership.

## Competition and media resource permissions

| Operation | Board | Scoped competition leader | Actual team captain/member | Media leader/designer | Other source managers |
|---|---|---|---|---|---|
| Research creation/edit | Yes | Manage | Committee researcher: own research; team-only membership grants no research workspace | No independent access | No |
| Evaluate/recommend | Yes | Yes | No unless scoped leader | No | No |
| Approve/reject club participation | Yes | No | No | No | No |
| Team/member/opening/application management | Yes | Own scope | Captain: own team; members: permitted reads | Active club members may apply to openings | Active club members may apply |
| Team shared tasks | Yes | Own scope | Captain manages; actual assigned team members update status | No independent access | No |
| Team sponsor needs and safe summary | Yes | Own scope | Captain creates needs; actual team reads safe shares | No independent access | Existing sponsorship scope |
| Media request creation/source review | Yes | Actual source | Actual captain source; ordinary team membership does not grant review | Source or media leadership | Actual managed source |
| Designer assignment/publishing plans | Yes | No independent access | No independent access | Media leader manages | No independent access |
| Version upload/submit | Yes | No independent access | No independent access | Assigned current committee/term designer or media leader | No independent access |
| Final design review | Yes | Actual source manager | Actual source captain | Media leader | Actual source manager |
| Optional board approval | Yes | No | No | No | No |
| Private media request/version files | Actual authorized request | Actual source scope | Actual source scope | Assigned current designer/leader | Actual source scope |
| Private event albums | Yes | Actual event scope | No team-only access | Current media scope; leadership for writes | Actual event scope |
| Sponsor media progress | Authorized obligation | Authorized obligation | Authorized obligation | Assigned task/leadership | Safe projection; no automatic design-file access |

Every direct URL, JSON Kanban operation, download and inline image reauthorizes its typed parent. Active profile checks and term scope remain required; stale assignments cannot replace a revoked membership. Source lifecycle checks separately reject mutations after archival/deactivation. Captain handover transfers source management through the actual team, not a global role label. The read-only security review found seven final gaps; fixes and HTTP/PostgreSQL regressions are recorded in phase-3-report.md.
