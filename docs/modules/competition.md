# Competition management

The competition workspace is `/Competition`. The board selects one active `Committee.IsCompetition` routing committee; names and global CommitteeLeader labels do not grant access. Records keep their originating committee and academic term even when committee routing changes. Historical terms and archived competitions/teams are read-only.

## Model and scope

Competition research, participation evaluation and each team's registration are separate records. Unannounced dates remain nullable. Dynamic categories are board managed and deactivated rather than deleted. Competition research captures official/application/specification links, conditions, team limits, fee and currency, required skills, technology, research ownership and last verification time. Only HTTP/HTTPS links are accepted. Currency is explicit and money maps to decimal(18,2).

A committee member can add research under their own responsibility; the owner or scoped leadership can edit it. Scoped leadership records scored evaluations and recommends participation. Only the board approves or rejects participation. Each evaluation retains actor, timestamp, scores and notes. Approval does not submit anything to an external organizer.

Approved competitions can have multiple teams. Team captain and ordinary members are club users, not synthetic committee memberships. A team keeps project/mentor/budget/equipment/communication metadata, a registration record and thirteen default preparation checklist items. Free-text roles allow specialized needs. Team captain transfer requires committee leadership. Parent competition, team and opening concurrency versions serialize membership acceptance and enforce the competition's configurable same-person/multiple-team policy.

## Recruitment

Active club users see a bounded recruitment projection containing team and competition names, role, skills, description, vacancies and deadline. It excludes research/evaluation notes and user contact details. Applications are unique per opening/user. Captains or scoped committee managers review applications. Acceptance checks active applicant, open deadline, opening seats, total team size and the competition's multiple-team rule, then creates/reactivates a unique team membership and records the review in one transaction. Replaying an accepted application does not create another membership. Notifications are persisted inside that transaction and SignalR invalidation follows commit.

## Registration and preparation

Registration progresses through forming, idea, preparing, complete, submitted, waiting, accepted, preliminary passed, finalist and completed, with controlled elimination/withdrawal paths. Invalid skips and terminal-state reopening are rejected. Submission requires organizer registration number, actual submission date and a valid team size. Result verification is reserved for scoped leadership/board; unverified award text remains visibly labelled. Existing verifier identity/time are retained on unrelated captain edits. Dynamic stages and team stage results remain separately editable under the correct competition/team parent.

Preparation reuses `ChecklistStatus` and `ChecklistProgress`; NotApplicable items are excluded from the denominator. Each checklist item supports optional assignee, due date, required flag, description and completion timestamp. Assignees must be active members of the actual team.

## Shared modules

Tasks use existing WorkItem typed competition/team parents. The team page renders the permission-filtered task list and links to the common task form. Research and team documents use the existing protected Document upload/download endpoints and actual FK parents. Sponsorship requests use CompetitionTeamId without fake events; the safe team summary displays only allocated/received shares. Media creation links pass the actual typed competition/team identifier. Shared context, migration, authorization, calendar, reminders and DI are coordinated by Lead.

## Verification

CompetitionRulesTests covers nullable dates, date ordering, size caps, transition graph and checklist arithmetic. CompetitionTests uses the real PostgreSQL fixture and HTTP cookies: research/evaluation, board-only decision, atomic/idempotent acceptance without fake committee membership, recruitment projection, team size/multiple-team rules, nested parent IDOR, unrelated team access, checklist persistence and registration transition checks. The fixture creates a random dedicated database and drops only that database. Browser and full-suite integration evidence is recorded in the Phase 3 report by Lead.

No external organizer registration, automatic result verification, exports or external contest scraping are implemented.