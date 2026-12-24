# ADR 0001 — Modular monolith and direct EF unit of work

Status: accepted for Phase 1.

Use four layers and feature folders inside a single process. Domain remains framework-independent. Application depends on EF query primitives through IClubDbContext rather than duplicating a generic repository. This keeps real asynchronous queries, constraints and transaction behavior visible and testable. Identity and PostgreSQL implementation stay in Infrastructure.

Cross-module workflow services and typed FKs are the expansion point. Separate services require a proven scaling/ownership need and explicit asynchronous consistency/delivery design. They are not an initial requirement.
