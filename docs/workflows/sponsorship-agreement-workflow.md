# Sponsorship agreement and delivery workflow

```mermaid
flowchart TD
    A[Assigned conversation progresses through CRM] --> B[Leader creates pending agreement]
    B --> C[Add cash or in-kind support lines]
    C --> D[Allocate compatible portions to linked needs]
    D --> E{Board approves?}
    E -->|No decision yet| B
    E -->|Approve| F[Mark CRM Won and recalculate need coverage]
    F --> G[Approved commitment; zero actual receipts]
    G --> H[Record bounded receipt with operation key]
    H --> I{All lines fully received?}
    I -->|No| J[Partial or awaiting delivery]
    I -->|Yes| K[Fully delivered]
    F --> L[Create common tasks for sponsor obligations]
    L --> M[Validate destination membership]
    M --> N[Assignee completes task and adds proof]
    O[Date, need or cancellation change] --> P[Human review; no automatic contract cancellation]
```

Only the board can approve/cancel. An approved commitment is not a payment. Pending support does not fulfil requests. Allocation sums cannot exceed the promised item; units, kind, currency and source request linkage are checked. Item/parent concurrency tokens coordinate competing allocations/receipts. Receipt rows are uniquely keyed and immutable; over-delivery and future-dated actual receipts are rejected.

Zero receipts correspond to Approved/AwaitingDelivery, some receipts to Partial, and all promised items received to Delivered. Received support allocated to a need is `allocation × min(received/committed, 1)`. Reports never sum different currencies or treat in-kind units as cash.
