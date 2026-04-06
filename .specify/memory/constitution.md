<!--
SYNC IMPACT REPORT
==================
Version change: (none) → 1.0.0  (initial constitution — template placeholders replaced)
Bump rationale: MINOR — new constitution established from template; all sections populated.

Modified principles: N/A (initial definition)

Added sections:
  - I.   Clean Architecture
  - II.  Security & ISO 27001 Compliance
  - III. Data Integrity & Versioning
  - IV.  Document Lifecycle & Workflow
  - V.   Extensibility & Pluggability
  - VI.  Performance & Scalability
  - VII. Observability & Auditability
  - Tech Stack Constraints
  - Development Workflow
  - Governance

Removed sections: N/A

Templates assessed:
  ✅ .specify/templates/plan-template.md   — Constitution Check gate is dynamic; no hard-coded
                                             principle names to update.
  ✅ .specify/templates/spec-template.md   — Generic placeholders only; no outdated references.
  ✅ .specify/templates/tasks-template.md  — Generic structure; task categories align with the
                                             seven principles (versioning, security, observability
                                             tasks already representable in Phase 2 Foundational).

Deferred TODOs:
  - TODO(RATIFICATION_DATE): Set to today (2026-04-05) as the project creation date. Update if
    an official governance ratification event occurs on a different date.
-->

# Document Control System Constitution

## Core Principles

### I. Clean Architecture (NON-NEGOTIABLE)

The system MUST enforce strict Clean Architecture layer separation across all components:

- **Domain** layer MUST contain only entities, value objects, domain events, and repository/service
  interfaces. It MUST NOT reference any Infrastructure, Application, or API namespaces.
- **Application** layer MUST contain use cases, DTOs, and command/query handlers. It MUST depend
  only on Domain abstractions — never on concrete Infrastructure implementations.
- **Infrastructure** layer MUST contain all external-concern implementations (database, file
  storage, identity). It MUST implement interfaces defined in Domain or Application.
- **API** layer MUST contain controllers, middleware, and presentation concerns only. It MUST
  delegate all business logic to Application use cases.
- All external services (AWS S3, SharePoint, Microsoft Entra ID) MUST be accessed exclusively
  through interfaces defined in the Application or Domain layer.
- The system MUST be designed multi-tenant-ready: tenant context MUST be resolvable at the
  infrastructure boundary and propagated through the application stack without leaking into Domain
  logic.

**Rationale**: Layer purity prevents infrastructure churn from contaminating business logic,
enables independent testability, and ensures the codebase can accommodate future providers
(e.g., alternative storage or identity) without architectural rewrites.

### II. Security & ISO 27001 Compliance (NON-NEGOTIABLE)

All design and implementation decisions MUST align with ISO 27001 information security requirements:

- Authentication MUST be delegated to Microsoft Entra ID (supporting both organizational and
  personal accounts). The system MUST NOT implement its own credential storage or password flows.
- Authorization MUST be controlled internally via role-based access control (RBAC) stored in
  PostgreSQL. Roles and permissions MUST NOT be derived solely from external identity tokens.
- Every user action that creates, modifies, transitions, approves, or deletes a document record
  MUST produce an immutable audit log entry capturing: actor identity, timestamp (UTC), action
  type, resource identifier, and before/after state delta.
- Direct file access MUST be prohibited without a prior authorization check resolved through the
  application layer. File URLs or storage handles MUST NOT be exposed directly to clients.
- The principle of least privilege MUST be enforced: each role grants only the minimum permissions
  required for its function. Default access MUST be deny-all.
- Sensitive configuration (connection strings, client secrets, storage credentials) MUST be
  injected via environment variables or a secrets manager — never committed to source control.

**Rationale**: ISO 27001 mandates a documented, auditable access control framework. Delegating
authentication to Entra ID removes credential management risk; internal RBAC provides fine-grained
control that external identity tokens alone cannot guarantee.

### III. Data Integrity & Versioning (NON-NEGOTIABLE)

All document data MUST be treated as immutable once committed:

- Every document MUST carry a monotonically increasing version number. Each approved change MUST
  produce a new version record; the previous version MUST remain intact and queryable.
- Overwriting an existing version's content or metadata is PROHIBITED. New content MUST always
  produce a new version.
- All state changes (including metadata edits) MUST be recorded in the audit trail (see Principle
  II) so the full change history of any document can be reconstructed at any point in time.
- Soft delete MUST be used for all critical records (documents, versions, users, approvals). Hard
  deletion of these records is PROHIBITED. A `deleted_at` timestamp and `deleted_by` field MUST
  be set instead.
- Database schema migrations MUST be additive and backward-compatible unless a major version bump
  is explicitly approved through the amendment process in this constitution.

**Rationale**: Document control systems are legally and operationally required to demonstrate an
unbroken chain of custody. Immutable versioning and soft delete ensure that auditors can always
reconstruct the state of any document at any point in its history.

### IV. Document Lifecycle & Workflow

Every document MUST progress through a defined lifecycle:

```
Draft → Review → Approved → Effective → Obsolete
```

- State transitions MUST be explicitly modeled in the Domain layer as domain events.
- Only authorized roles MAY trigger each transition. Permitted transitions per role MUST be
  configurable in application settings (not hard-coded in business logic).
- The `Approved → Effective` transition MUST record the approver's identity, timestamp, and any
  approval notes.
- Reverse transitions (e.g., returning from Review to Draft) MUST be supported for rejection
  flows and MUST be logged with a mandatory rejection reason.
- All approval actions (approve, reject, delegate) MUST be persisted in the audit trail
  immediately and atomically with the state transition.
- A document in `Effective` state MUST NOT be deleted (even soft-deleted) without an explicit
  obsolescence workflow that records the reason and responsible actor.

**Rationale**: Structured lifecycle states provide the process traceability required by ISO 27001
document control clauses. Configurable approval rules allow the system to adapt to different
organizational approval matrices without code changes.

### V. Extensibility & Pluggability

The system MUST be designed to accommodate provider substitution without architectural rewrites:

- File storage MUST be abstracted behind a `IFileStorageProvider` interface. Both AWS S3 and
  Microsoft SharePoint implementations MUST be interchangeable via configuration, with no
  consumer code referencing a concrete provider.
- The authentication mechanism MUST be abstracted so that additional identity providers (e.g.,
  Google Workspace) can be added in future by implementing a defined interface, with no changes
  to Application or Domain layers.
- The approval workflow engine MUST be designed with a configurable rule model (roles, quorum,
  sequence) so that workflow changes can be made via configuration or a future workflow DSL
  without modifying core business logic.
- Feature toggles or configuration flags MUST be used where provider selection or behaviour
  variance is required at runtime.

**Rationale**: The organization may migrate storage or identity providers as its needs evolve.
Pluggable abstractions protect the investment in core business logic and reduce migration risk.

### VI. Performance & Scalability

The API and infrastructure MUST be designed for concurrent, read-heavy workloads:

- All API endpoints MUST be stateless. Session state MUST NOT be stored server-side; any
  request context MUST be derivable from the request itself (JWT claims + database lookup).
- Read operations (document listing, search, version history) MUST be optimized with
  appropriate database indexes, query projections, and — where beneficial — read-through
  caching with explicit cache invalidation on write.
- Database queries MUST use pagination for all list endpoints. Unbounded queries returning
  full dataset are PROHIBITED in production code paths.
- The system MUST support horizontal scaling of the API tier without coordination (no
  in-process shared state, sticky sessions, or local file system dependencies in request
  handling).
- Long-running operations (e.g., bulk document imports, storage migrations) MUST be
  executed asynchronously via a background job mechanism, not within the HTTP request lifecycle.

**Rationale**: Document management workloads skew heavily toward search and read access.
Stateless, horizontally scalable services allow the platform to grow with organizational demand
without re-architecture.

### VII. Observability & Auditability

All critical operations MUST be observable and traceable:

- Structured logging (JSON format) MUST be emitted for all request handling, state transitions,
  authorization decisions, and errors. Log entries MUST include: correlation ID, tenant ID,
  user ID (where available), timestamp (UTC), severity, and a machine-readable event code.
- The audit trail (see Principle II) MUST be queryable via an API endpoint accessible to
  authorized administrators, enabling audit report generation without direct database access.
- All unhandled exceptions MUST be captured with full stack trace and correlation ID and routed
  to the configured error tracking sink (e.g., Application Insights, Sentry).
- Health check endpoints (`/health/live`, `/health/ready`) MUST be exposed and MUST reflect
  the status of critical dependencies (database, storage provider).
- Distributed tracing context (W3C TraceContext) MUST be propagated across service boundaries
  so that a full request trace can be reconstructed from logs.

**Rationale**: ISO 27001 requires evidence of control effectiveness. Structured, queryable audit
logs and tracing allow the organization to detect anomalies, demonstrate compliance, and diagnose
incidents without manual log parsing.

## Tech Stack Constraints

The following technology choices are fixed for this system. Deviations require a constitution
amendment.

| Concern | Chosen Technology | Notes |
|---|---|---|
| Frontend | Next.js (TypeScript) | App Router; server components for data-heavy views |
| Backend | .NET 8 / .NET 10 Web API | Clean Architecture; CQRS with MediatR |
| Database | PostgreSQL | EF Core migrations; read replicas for reporting |
| File Storage | AWS S3 **or** Microsoft SharePoint | Switchable via `IFileStorageProvider` |
| Authentication | Microsoft Entra ID | MSAL; supports organizational + personal accounts |
| Authorization | Internal RBAC (PostgreSQL) | Roles persisted in DB; evaluated in Application layer |
| Architecture | Clean Architecture | Domain / Application / Infrastructure / API projects |

All third-party library additions MUST be evaluated against security advisories and MUST be
approved via pull request review by at least one senior engineer before merging to main.

## Development Workflow

- All feature work MUST be developed on a feature branch and merged via pull request.
- Pull requests MUST pass all automated checks (build, unit tests, integration tests, linting)
  before review.
- Every pull request MUST include a **Constitution Check** section confirming compliance with
  each relevant principle or documenting an approved exception.
- Breaking changes to the public API MUST be versioned (URL versioning: `/api/v{n}/`).
- Database migrations MUST be reviewed for reversibility before merging to main.
- Secrets MUST never be committed; pre-commit hooks MUST scan for common secret patterns.

## Governance

This constitution supersedes all other architectural guidance documents. When a conflict exists
between this document and any other guidance (ADR, wiki, ticket), this constitution takes
precedence.

**Amendment procedure**:
1. Open a pull request modifying `.specify/memory/constitution.md`.
2. State the motivation, affected principles, and migration plan in the PR description.
3. Obtain approval from at least two senior engineers (or the designated technical lead).
4. Increment the version per the semantic versioning policy below.
5. Update `LAST_AMENDED_DATE` to the merge date.

**Versioning policy**:
- **MAJOR**: Backward-incompatible governance change — removal or fundamental redefinition of
  an existing principle.
- **MINOR**: New principle or section added, or material expansion of an existing principle.
- **PATCH**: Clarifications, wording corrections, typo fixes, non-semantic refinements.

**Compliance review**: The constitution MUST be reviewed against the implemented codebase at
least once per quarter, or after any significant architectural change. Findings MUST be
documented as issues and resolved within the following sprint.

---

**Version**: 1.0.0 | **Ratified**: 2026-04-05 | **Last Amended**: 2026-04-05
