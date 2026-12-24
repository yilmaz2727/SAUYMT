# ADR 0002 — Historical scopes, controlled provisioning and migrations

Status: accepted for Phase 1.

CommitteeMembership includes academic term, and resource authorization consults persisted scoped leadership. Global roles do not replace resource checks. Historical membership remains available for archive reads. Event/task deletion means archival, while user/committee removal means deactivation. Critical FKs restrict cascading data loss.

Provisioning is explicit, requires externally supplied initial secrets and forces password replacement. Normal web startup never migrates or seeds. A one-off --migrate setup command applies reviewed migrations and then initializes roles/bootstrap/development seed data. Future deployment automation must separate least-privilege application and migration credentials.
