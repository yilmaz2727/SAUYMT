# Sponsorship request workflow

```mermaid
flowchart TD
    A[Authorized event manager identifies a need] --> B{Existing event + operation key?}
    B -->|Yes| C[Return existing request]
    B -->|No| D[Validate source term and routing committee]
    D --> E[Create request and typed need lines]
    E --> F[Persist notifications and refresh required checklist]
    F --> G[Sponsorship leader assigns members]
    G --> H[Assigned members create linked company conversations]
    H --> I[Prepare agreements and allocations]
    I --> J[Board approval]
    J --> K[Recalculate coverage for each need]
    K --> L{All required requests fulfilled?}
    L -->|No| M[Keep sponsor checklist pending]
    L -->|Yes| N[Complete sponsor checklist]
    O[Event or need changes] --> P[Flag review and notify; preserve contracts]
    P --> G
```

Creation is keyed by `(EventId, OperationKey)`. Concurrent replay rolls back the losing write and returns the winner's request. Source identifiers come from the authorized event, not caller-supplied committee/term fields. Distinct operation keys allow legitimate catering, travel, cash and other needs for the same event.

Multiple saves that recalculate coverage run within one transaction. Event Version coordinates checklist/request changes. A source event summary exposes need targets, allocated commitments, proportional receipt shares, approved company names, assignees, conversation counts, next expected delivery and obligation status; it does not expose private contacts or entire-contract finance/notes.
