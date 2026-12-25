# Media management

Media requests have one typed source (event, competition, team, agreement, obligation or announcement), or explicit general committee/term scope. The configured Committee.IsMedia destination owns assignments. Names never grant permissions.

Requests, assignments, immutable design versions, reviews, status history, publishing plans and private event albums are persisted separately. A request identifies its final approved version. Creating a new version clears final approval and postpones unpublished plans; historical files and reviews remain intact. Submission freezes version file uploads. Every unsafe action checks its actual resource and optimistic concurrency token.

Media leaders manage assignments and publishing in their destination term. Designers require both assignment and current destination membership. Source creators/leaders must retain access to the real source before seeing details or reviewing; team ownership delegates to the competition team guard. Source users cannot assign designers or publish. Optional board approval is a separate version-specific decision. Private document downloads reauthorize the actual parent, including nested version and album item ownership.

Plans explicitly record a platform, final version, responsible media member, scheduled time, status and actual publication proof. There is no external posting API. Published entries require an actual date and HTTP/HTTPS URL. Design approval is not publication. Event checklist and sponsor obligation synchronization belongs to the transactional integration hooks; no duplicate sponsor WorkItem is created.

Albums remain private even when publication consent is verified. Event leaders and same-term media leaders manage albums. Authorized media members or event viewers can read them. Captured dates, uploader, media kind and consent metadata are recorded; configurable private video storage is supplied by the central upload adapter.

Lists use bounded pages of 20 cards and query filters. Calendar lists show at most 200 platform plans; albums show at most 100 recent albums. Source-side visibility is rechecked before projection. Large-volume optimization and durable notification delivery remain production hardening work.

