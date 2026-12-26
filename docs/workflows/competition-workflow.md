# Competition participation and team workflow

```mermaid
flowchart TD
    A[Scoped member researches competition] --> B[Leadership scores evaluation]
    B --> C[Participation recommended]
    C --> D{Board decision}
    D -->|Approved| E[Leadership creates team and captain]
    D -->|Rejected or deferred| F[Retain research and evaluation history]
    E --> G[Captain publishes role openings]
    G --> H[Active club members apply]
    H --> I{Captain or leadership reviews}
    I -->|Reject| J[Persist decision and notify applicant]
    I -->|Accept| K[Validate active member, vacancies and team rules]
    K --> L[Touch competition, team and opening concurrency tokens]
    L --> M[Commit review, membership and notification atomically]
    M --> N[Prepare shared tasks, protected documents and checklist]
    N --> O[Track organizer application internally]
    O --> P[Record dynamic stage results]
    P --> Q[Leadership verifies achievement]
    Q --> R[Request media announcement from actual team source]
```

The captain and team members retain independent access even if they are not competition committee members. The recruitment directory uses a public-to-active-club projection and grants no access to the team's private details before acceptance. Every direct mutation reauthorizes the actual parent and rejects archived terms, archived teams and deactivated users.

```mermaid
flowchart LR
    T[Competition team] --> W[Existing WorkItem with typed team FK]
    T --> S[SponsorshipRequest with typed team FK]
    S --> CRM[Existing sponsorship CRM]
    CRM --> A[Approved support and bounded allocation]
    A --> D[Separate immutable receipts]
    D --> SS[Safe team share summary]
    T --> M[MediaRequest with typed team source]
    M --> V[Version-specific review and publishing plan]
```

No fake event or duplicate task system is used. The shared sponsorship projection keeps currency and non-cash units separate, and design approval is distinct from actual publication.