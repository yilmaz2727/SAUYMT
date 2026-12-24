# Module workflows

## Delivered Phase 1

1. An administrator provisions an account and assigns its role. A board user assigns committee/term membership and optional leadership.
2. A leader or board member creates an event with a same-scope responsible member. Default checklist items are persisted in the same save. Edits update the event and audit trail.
3. Checklist responsibilities, status and due dates are updated by authorized managers. Readiness is recalculated from persisted items; required pending items prevent Ready.
4. A manager creates a task, optionally linking an event in the same scope, and selects members. Assignments and notification records persist atomically. SignalR triggers a count refresh after commit.
5. An assignee updates task status. History and completion time are saved with the task. Reminders generate at most one soon and one overdue notification per due instant and recipient.
6. A manager uploads a validated document to private storage. Metadata save failure deletes the new stored file. Download checks the actual typed parent scope.
7. The board archives old terms without deleting data. New-term memberships and leadership are assigned explicitly; no historical permission overwrite or automatic membership cloning occurs.

## Delivered Phase 2

1. An event manager creates distinct sponsorship requests and typed need lines; the event/key pair identifies replayed requests.
2. The configured sponsorship unit receives notifications and its leaders assign members. Assigned members start linked company conversations.
3. Conversations progress through guarded CRM stages with actor-attributed status/communication history. Drag/drop shares server rules and restores cards after rejection.
4. Leaders prepare support lines/allocations in pending agreements. Board approval establishes commitment, not receipt.
5. Approved allocations recalculate need/request coverage and the required event checklist transactionally. Multiple companies can jointly fulfil needs.
6. Actual receipts are recorded separately, capped and proportionally attributed to needs/events. Currency and in-kind totals remain separate.
7. Sponsor obligations create ordinary tasks after destination membership validation. Task status/proof remain the shared source of truth.
8. Event/need changes flag review and notify the team without silently cancelling contracts. Leaders record review acknowledgements, including for Won conversations.
9. Private sponsorship documents resolve actual parent authorization. Event projections exclude personal contacts and private negotiation details.

See workflows/sponsorship-request-workflow.md and workflows/sponsorship-agreement-workflow.md for Mermaid diagrams.

## Future workflows — not implemented

- Media need → unique linked request → media owner → design/revision → approval → publication status reflected on the event.
- SKS need → internal application tracking → board notification. This will not claim automatic submission to the university system.
- Meeting decision → typed decision record → linked task in the appropriate committee; prevent repeated task generation using a decision key.

Future cross-module writes require source/destination authorization, unique request keys and atomic state changes. Start with explicit application services and transactions. Introduce a transactional outbox when durable asynchronous side effects become necessary, rather than treating SignalR as a durable queue.
