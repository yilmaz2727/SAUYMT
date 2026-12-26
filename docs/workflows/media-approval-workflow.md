# Media approval workflow

```mermaid
flowchart TD
 Draft[Draft version with multiple private files] --> Submit[Submit and freeze file uploads]
 Submit --> Review[Source owner or media leader reviews]
 Review --> Revision[Revision requested with explanation]
 Revision --> New[New numbered version]
 New --> Submit
 Review --> Required{Board approval required?}
 Required -->|Yes| Board[Separate board decision on exact version]
 Required -->|No| Final[Approve exact final version]
 Board --> Final
 Final --> Schedule[Plan approved version for each platform]
 Final --> New
 New --> Invalidate[Clear final approval and postpone unpublished plans]
```

A stale or cross-request version cannot be approved or used for a plan. Old reviews/files remain readable to authorized users. A new design never inherits an earlier version's approval. Source owners can request revisions or approve a pending current version but cannot assign media members or publish. Removing an existing board requirement requires board authority. Published plans preserve their historical proof.

