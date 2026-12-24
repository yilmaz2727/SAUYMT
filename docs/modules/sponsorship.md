# Sponsorship module

## Entry points

`/Sponsorship` overview; Companies, Requests, Opportunities (list or `?mode=kanban`), Agreements, Deliveries and Obligations actions under the same controller. Event detail contains a sponsorship section for need creation and safe operational summaries. A manager configures the routing committee using Committee.IsSponsorship. No committee is identified by a runtime hardcoded name.

## Responsibilities

Company/contacts/assignments form a term-independent pool. SponsorshipRequest and its items define event needs, assignments and required coverage. SponsorshipOpportunity owns term-scoped CRM, company/contact selection, assignees and multiple event/request links. Interactions and status history retain who did what and when. SponsorshipAgreement is the approval boundary, with multiple promised items. Allocations reserve portions for typed needs; SponsorshipDelivery records actual receipt. SponsorObligation links a promise to the existing task module.

The application layer exposes explicit operations for all writes. The controller binds dedicated inputs and calls these operations; arbitrary entity graphs are not accepted. Query projections separate sponsor-private detail from event-facing summaries. Version form fields, EF concurrency checks, operation-key constraints and transactions prevent silent overwrites/double effects.

## Permissions

Board: all authorized sponsorship scopes and agreement approval/cancellation. Sponsorship leader: company/contact management, request ownership, all conversations in their committee/term, draft agreements, allocation, receipt and task routing. Sponsorship member: company pool read and only assigned conversations; new conversations must reference a request assigned to them and assign themselves. Source event manager: create/edit own event's needs and view safe coverage. Source members: scoped request/event summaries. Other committees: only assigned sponsor tasks or their committee leadership scope.

Companies/contacts are not public directories. Event-only members cannot download private opportunity/agreement files or read private conversation notes. Names of approved support providers and support shares are intentionally included in event summaries. Company logos remain private images served by Documents.Image after authorization.

## Reporting

Overview shows real counts, open requests, follow-ups/overdue conversations and active visible tasks. All views support the applicable term/event/company/owner/created-date filters. Company search also supports sector/city/archive. Company/request/opportunity tables paginate by twenty; Kanban uses that same page and displays total filtered counts in each stage. Agreements/deliveries currently render the filtered result set without pagination.

Currency totals are separate. In-kind support is grouped by kind/unit. Event-specific figures are allocation-based, so sharing a 5,000 TRY line equally across two events yields 2,500 TRY per event, not 5,000 twice. Receipt shares are proportional and capped; ledger data remains unrounded until presentation.

## Scope and limits

No automatic email/WhatsApp delivery, currency conversion, full finance ledger, invoice reconciliation, inventory tracking or media module is implemented. Receipt records are append-only and do not yet have a reversal UI. Files keep the Phase 1 PDF/PNG/JPG limits; malware scanning/storage-provider adapters remain future work. Company names have deterministic duplicate protection and search guidance, not fuzzy matching or automatic merges. One agreement per opportunity is intentional; create a new conversation for a replacement contract.

Development examples are explicit, fictional and opt-in through `--seed-sponsorship`; Production rejects that command. No real company relationship or external university integration is claimed.
