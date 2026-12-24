# Working on SAUYMT

- Read README.md, docs/architecture.md, docs/business-rules.md and docs/verification.md before substantial changes. The original project brief is docs/project-brief.md. DEV_STATUS.md is a historical checkpoint; prefer current code and verification notes.
- Scope delivered features honestly. Future modules belong in docs/development-roadmap.md until functional.
- UI text is Turkish; code and technical documentation are English.
- Keep Domain independent. Application owns use cases and contracts, Infrastructure implements persistence and adapters, Web handles HTTP and UI. Do not add generic repositories or microservices.
- Enforce authorization in application/server operations and resource policies. Never rely on hidden navigation. Membership permissions are scoped to committee and term.
- Use UTC persistence and Europe/Istanbul presentation. Money uses decimal with explicit precision.
- Preserve academic history through controlled archiving/deactivation. Keep restrictive foreign keys and optimistic concurrency for operational edits.
- Never commit secrets, .local, .env, App_Data, or personal data. Do not log property values, credentials or uploaded content.
- Use the .NET 10 SDK selected by global.json. Run restore/build and relevant unit/PostgreSQL integration tests after behavioral changes. Report exact failures and unrun checks.
- Generate EF migrations using the local dotnet-ef manifest, inspect the resulting schema, and apply migrations explicitly; do not auto-migrate during normal production startup.
- Do not push to GitHub without explicit user approval. Preserve unrelated user changes.
- Sponsorship rules and limits are in docs/modules/sponsorship.md and docs/phase-2-report.md; the Phase 2 brief is docs/phase-2-brief.md. Committee.IsSponsorship is explicit routing configuration, not a hardcoded committee name or global role assumption.
- Agreement approval, support allocation and receipt are separate facts. Never count a shared line's full amount in each event, mix currencies, or treat in-kind quantities as cash. Keep allocation caps, delivery caps, operation keys, parent concurrency tokens and transactional checklist updates.
- Event summaries must not expose contact details, negotiation notes or whole-contract finance. Sponsor-origin tasks for other committees are limited to assigned users/leaders; do not broaden that access when adding UI links or documents.
- Do not remove or replace the initial migration. Use additive migrations and preserve existing application data. Sample sponsorship seeding is explicit and Development-only.
