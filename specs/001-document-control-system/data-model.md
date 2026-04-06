# Data Model: Document Control System

**Feature**: 001-document-control-system
**Date**: 2026-04-05

---

## Entity Relationship Overview

```
Department ──< User >──< Role
                │
                │ (owner)
                ▼
          DocumentCategory ──> WorkflowTemplate ──< WorkflowStep
                │
                ▼
            Document ──< DocumentVersion ──> WorkflowInstance ──< WorkflowStepInstance
                              │                                         │
                              ▼                                         ▼
                        FileReference                           ApprovalRecord
                              │
                        (storage provider)

Document ──< AuditLogEntry
User    ──< Notification
```

---

## Tables

### `users`

Internal application user, linked to a Microsoft Entra ID identity.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK, default `gen_random_uuid()` |
| `entra_subject` | `varchar(255)` | NOT NULL | Entra ID `sub` claim — stable across sessions |
| `display_name` | `varchar(255)` | NOT NULL | From Entra `name` claim, refreshed on login |
| `email` | `varchar(255)` | NOT NULL | From Entra `email` / `preferred_username` claim |
| `account_type` | `varchar(20)` | NOT NULL | `'organizational'` or `'personal'` |
| `department_id` | `uuid` | NULL | FK → `departments.id` |
| `is_active` | `boolean` | NOT NULL | Default `true`; set `false` when deprovisioned |
| `last_login_at` | `timestamptz` | NULL | Updated on each provisioning middleware pass |
| `created_at` | `timestamptz` | NOT NULL | Default `now()` |
| `deleted_at` | `timestamptz` | NULL | Soft delete |
| `deleted_by` | `uuid` | NULL | FK → `users.id` |

**Indexes**:
- `UNIQUE (entra_subject) WHERE deleted_at IS NULL`
- `INDEX (department_id)`
- `INDEX (email)`

**Constraints**:
- `account_type IN ('organizational', 'personal')`

---

### `roles`

Named permission sets managed by Administrators.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `name` | `varchar(100)` | NOT NULL | e.g., `'Approver'`, `'DocumentOwner'` |
| `description` | `text` | NULL | |
| `permissions` | `jsonb` | NOT NULL | Array of permission strings, e.g., `["document:approve","document:create"]` |
| `is_system` | `boolean` | NOT NULL | Default `false`; system roles cannot be deleted |
| `created_at` | `timestamptz` | NOT NULL | |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |

**Indexes**:
- `UNIQUE (name)`

**Seeded system roles**: `SystemAdministrator`, `DocumentController`, `DocumentOwner`, `Reviewer`,
`Approver`, `Reader`

---

### `user_roles`

Many-to-many: users → roles (internally managed RBAC).

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `user_id` | `uuid` | NOT NULL | FK → `users.id` |
| `role_id` | `uuid` | NOT NULL | FK → `roles.id` |
| `assigned_by` | `uuid` | NOT NULL | FK → `users.id` (Administrator) |
| `assigned_at` | `timestamptz` | NOT NULL | Default `now()` |

**Indexes**:
- `PRIMARY KEY (user_id, role_id)`
- `INDEX (role_id)`

**Note**: Role changes take effect on next authenticated request (no session invalidation needed
because the API is stateless and roles are resolved per-request from this table).

---

### `departments`

Organizational units used for document scoping and access control.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `name` | `varchar(150)` | NOT NULL | |
| `description` | `text` | NULL | |
| `created_at` | `timestamptz` | NOT NULL | |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |
| `deleted_at` | `timestamptz` | NULL | Soft delete |
| `deleted_by` | `uuid` | NULL | FK → `users.id` |

**Indexes**:
- `UNIQUE (name) WHERE deleted_at IS NULL`

---

### `document_categories`

Document classification labels. Each category links to a workflow template and optional retention.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `name` | `varchar(150)` | NOT NULL | |
| `description` | `text` | NULL | |
| `workflow_template_id` | `uuid` | NULL | FK → `workflow_templates.id`; NULL = use system default |
| `retention_months` | `integer` | NULL | NULL = no policy; 24 = 2 years, etc. |
| `created_at` | `timestamptz` | NOT NULL | |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |
| `deleted_at` | `timestamptz` | NULL | Soft delete |
| `deleted_by` | `uuid` | NULL | |

**Indexes**:
- `UNIQUE (name) WHERE deleted_at IS NULL`
- `INDEX (workflow_template_id)`

---

### `workflow_templates`

Configurable approval workflow definitions. Each template contains one or more ordered steps.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `name` | `varchar(150)` | NOT NULL | |
| `description` | `text` | NULL | |
| `created_at` | `timestamptz` | NOT NULL | |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |
| `deleted_at` | `timestamptz` | NULL | Soft delete |

---

### `workflow_steps`

Ordered steps within a workflow template.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `template_id` | `uuid` | NOT NULL | FK → `workflow_templates.id` |
| `step_order` | `integer` | NOT NULL | 1-based; determines sequence |
| `name` | `varchar(150)` | NOT NULL | e.g., `'Legal Review'`, `'Final Approval'` |
| `required_role_id` | `uuid` | NOT NULL | FK → `roles.id`; users with this role are the approvers |
| `quorum_type` | `varchar(20)` | NOT NULL | `'unanimous'` (default) or `'any_one'` |

**Indexes**:
- `INDEX (template_id, step_order)`

**Constraints**:
- `quorum_type IN ('unanimous', 'any_one')`

---

### `documents`

Top-level document registry record.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `document_code` | `varchar(100)` | NOT NULL | User-defined, unique, immutable after creation |
| `title` | `varchar(500)` | NOT NULL | |
| `category_id` | `uuid` | NOT NULL | FK → `document_categories.id` |
| `department_id` | `uuid` | NULL | FK → `departments.id`; NULL = no department restriction |
| `owner_id` | `uuid` | NOT NULL | FK → `users.id` |
| `confidentiality_level` | `varchar(50)` | NOT NULL | `'public'`, `'internal'`, `'confidential'`, `'restricted'` |
| `tags` | `text[]` | NULL | PostgreSQL array of tag strings |
| `effective_date` | `date` | NULL | |
| `review_due_date` | `date` | NULL | |
| `retention_expires_at` | `date` | NULL | Computed from category retention_months at creation |
| `active_version_id` | `uuid` | NULL | FK → `document_versions.id`; current authoritative version |
| `state` | `varchar(30)` | NOT NULL | Mirrors active version state for fast querying |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |
| `created_at` | `timestamptz` | NOT NULL | |
| `updated_at` | `timestamptz` | NOT NULL | Updated on any metadata or state change |
| `deleted_at` | `timestamptz` | NULL | Soft delete |
| `deleted_by` | `uuid` | NULL | FK → `users.id` |

**Indexes**:
- `UNIQUE (document_code) WHERE deleted_at IS NULL`
- `INDEX (state, department_id, category_id, deleted_at)` — covers common list filter combinations
- `INDEX (owner_id)`
- `INDEX (review_due_date) WHERE deleted_at IS NULL AND state = 'effective'` — review reminder job
- `INDEX (retention_expires_at) WHERE deleted_at IS NULL` — retention dashboard
- `GIN INDEX (tags)` — tag search
- `INDEX (title gin_trgm_ops)` — trigram index for title full-text search (requires `pg_trgm`)

**Constraints**:
- `confidentiality_level IN ('public', 'internal', 'confidential', 'restricted')`
- `state IN ('draft', 'in_review', 'approved', 'effective', 'rejected', 'obsolete', 'archived')`

**Note on `state` denormalization**: The `documents.state` column mirrors the `active_version.state`
to enable efficient list filtering without joining `document_versions`. It is updated atomically
with the version state transition.

---

### `document_versions`

Immutable revision records. Each upload of a new file creates a new version.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `document_id` | `uuid` | NOT NULL | FK → `documents.id` |
| `version_major` | `integer` | NOT NULL | e.g., 1, 2, 3 |
| `version_minor` | `integer` | NOT NULL | e.g., 0, 1, 2 |
| `state` | `varchar(30)` | NOT NULL | Same enum as `documents.state` |
| `change_summary` | `text` | NULL | Optional description of what changed in this version |
| `workflow_instance_id` | `uuid` | NULL | FK → `workflow_instances.id`; set when submitted for review |
| `created_by` | `uuid` | NOT NULL | FK → `users.id` |
| `created_at` | `timestamptz` | NOT NULL | |
| `deleted_at` | `timestamptz` | NULL | Soft delete (operational only; version content remains) |

**Indexes**:
- `INDEX (document_id, version_major DESC, version_minor DESC)` — version history ordering
- `UNIQUE (document_id, version_major, version_minor)`
- Partial index: `INDEX (document_id) WHERE state = 'in_review'` — concurrent version guard

**Constraints**:
- `version_major >= 1`
- `version_minor >= 0`

---

### `file_references`

Pointer to the physical file in an external storage provider. Never stores the binary.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `version_id` | `uuid` | NOT NULL | FK → `document_versions.id` |
| `storage_provider` | `varchar(30)` | NOT NULL | `'s3'` or `'sharepoint'` |
| `object_key` | `varchar(1000)` | NOT NULL | S3 object key or SharePoint relative URL |
| `file_name` | `varchar(500)` | NOT NULL | Original file name |
| `file_size_bytes` | `bigint` | NOT NULL | |
| `mime_type` | `varchar(200)` | NOT NULL | |
| `checksum_sha256` | `varchar(64)` | NOT NULL | SHA-256 hex of file contents for integrity verification |
| `uploaded_by` | `uuid` | NOT NULL | FK → `users.id` |
| `uploaded_at` | `timestamptz` | NOT NULL | |

**Indexes**:
- `INDEX (version_id)`
- `INDEX (storage_provider, object_key)` — for migration queries across providers

**Constraints**:
- `storage_provider IN ('s3', 'sharepoint')`

---

### `workflow_instances`

A running instance of a workflow template for a specific document version.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `version_id` | `uuid` | NOT NULL | FK → `document_versions.id` UNIQUE — one instance per version |
| `template_id` | `uuid` | NOT NULL | FK → `workflow_templates.id` (snapshot at submission time) |
| `current_step_order` | `integer` | NULL | NULL = not yet started; 0 = completed |
| `state` | `varchar(30)` | NOT NULL | `'active'`, `'completed'`, `'rejected'`, `'recalled'` |
| `started_at` | `timestamptz` | NOT NULL | |
| `completed_at` | `timestamptz` | NULL | |
| `xmin` | `xid` | — | PostgreSQL system column for optimistic concurrency |

**Indexes**:
- `UNIQUE (version_id)`
- `INDEX (state) WHERE state = 'active'`

---

### `workflow_step_instances`

Per-step state within a workflow instance.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `workflow_instance_id` | `uuid` | NOT NULL | FK → `workflow_instances.id` |
| `step_id` | `uuid` | NOT NULL | FK → `workflow_steps.id` |
| `step_order` | `integer` | NOT NULL | Denormalised from `workflow_steps.step_order` |
| `state` | `varchar(30)` | NOT NULL | `'pending'`, `'active'`, `'completed'`, `'rejected'` |
| `started_at` | `timestamptz` | NULL | Set when step becomes active |
| `completed_at` | `timestamptz` | NULL | |

**Indexes**:
- `INDEX (workflow_instance_id, step_order)`

---

### `approval_records`

Immutable record of every approval action taken by a user on a workflow step instance.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `step_instance_id` | `uuid` | NOT NULL | FK → `workflow_step_instances.id` |
| `actor_id` | `uuid` | NOT NULL | FK → `users.id` |
| `action` | `varchar(30)` | NOT NULL | `'approve'`, `'reject'`, `'send_back'`, `'comment'` |
| `comment` | `text` | NULL | Optional comment / mandatory rejection reason |
| `created_at` | `timestamptz` | NOT NULL | |

**Indexes**:
- `INDEX (step_instance_id, actor_id)`
- `INDEX (actor_id, created_at DESC)` — actor's approval history

**Constraints**:
- `action IN ('approve', 'reject', 'send_back', 'comment')`
- Application-level constraint: `comment NOT NULL` when `action = 'reject'`

---

### `audit_log_entries`

Append-only, immutable audit trail. No UPDATE or DELETE operations are ever issued against this table.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `actor_id` | `uuid` | NULL | FK → `users.id`; NULL for system-generated entries |
| `actor_display_name` | `varchar(255)` | NOT NULL | Snapshot at time of action (denormalised) |
| `action_type` | `varchar(100)` | NOT NULL | e.g., `'DOCUMENT_CREATED'`, `'FILE_DOWNLOADED'` |
| `resource_type` | `varchar(50)` | NOT NULL | `'document'`, `'version'`, `'user'`, `'role'`, etc. |
| `resource_id` | `uuid` | NOT NULL | ID of the affected resource |
| `before_state` | `jsonb` | NULL | Snapshot of relevant fields before the change |
| `after_state` | `jsonb` | NULL | Snapshot of relevant fields after the change |
| `correlation_id` | `varchar(100)` | NOT NULL | From `X-Correlation-ID` request header |
| `ip_address` | `inet` | NULL | Requestor IP address |
| `created_at` | `timestamptz` | NOT NULL | Default `now()` |
| `retain_until` | `timestamptz` | NOT NULL | `created_at` + configured retention period (min 2 years) |

**Indexes**:
- `INDEX (resource_id, created_at DESC)` — document audit history
- `INDEX (actor_id, created_at DESC)` — user activity report
- `INDEX (action_type, created_at DESC)` — action-type filter
- `INDEX (retain_until)` — future purge eligibility check

**Note**: No foreign key constraint on `actor_id` — audit entries must survive user soft-deletion.
`actor_display_name` is denormalised for the same reason. The `retain_until` column enables a
future scheduled purge job to identify eligible records after the retention period.

---

### `notifications`

In-app notifications delivered to users for workflow events.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `uuid` | NOT NULL | PK |
| `recipient_id` | `uuid` | NOT NULL | FK → `users.id` |
| `document_id` | `uuid` | NULL | FK → `documents.id`; NULL for system notifications |
| `event_type` | `varchar(100)` | NOT NULL | e.g., `'DOCUMENT_SUBMITTED'`, `'REVIEW_DUE_REMINDER'` |
| `title` | `varchar(300)` | NOT NULL | Short display text |
| `message` | `text` | NOT NULL | Full notification body |
| `is_read` | `boolean` | NOT NULL | Default `false` |
| `created_at` | `timestamptz` | NOT NULL | |
| `read_at` | `timestamptz` | NULL | |
| `dismissed_at` | `timestamptz` | NULL | |

**Indexes**:
- `INDEX (recipient_id, is_read, created_at DESC)` — notification inbox query
- `INDEX (document_id)` — notifications per document

---

### `system_settings`

Key-value configuration store for administrator-managed system settings.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `key` | `varchar(200)` | NOT NULL | PK, e.g., `'storage.active_provider'` |
| `value` | `text` | NOT NULL | |
| `description` | `text` | NULL | |
| `updated_by` | `uuid` | NULL | FK → `users.id` |
| `updated_at` | `timestamptz` | NOT NULL | |

**Seeded values**:
```
storage.active_provider     = 's3'         # or 'sharepoint'
audit.retention_months      = '24'         # minimum 24
notifications.reminder_days = '14'
```

---

## Soft Delete Strategy

All critical tables (`documents`, `document_versions`, `users`, `departments`,
`document_categories`, `workflow_templates`) use soft delete:

```sql
deleted_at  TIMESTAMPTZ NULL  -- NULL = active
deleted_by  UUID        NULL  -- FK to users.id
```

EF Core global query filters automatically append `WHERE deleted_at IS NULL` to all queries
on these entities. The `DbContext.SaveChangesAsync` override intercepts DELETE operations and
converts them to UPDATE (`deleted_at = NOW(), deleted_by = currentUserId`).

`audit_log_entries` and `approval_records` are **never** soft-deleted. `notifications` can be
dismissed (`dismissed_at`) but not deleted.

---

## Confidentiality Level Hierarchy

Levels (ascending restriction): `public` < `internal` < `confidential` < `restricted`

A role's permission set includes a maximum confidentiality level. Users see documents at their
permitted level and below. Example:
- `Reader` role: access up to `internal`
- `DocumentOwner` role: access up to `confidential`
- `Approver` role: access up to `restricted`
- `SystemAdministrator` role: access to all levels

This hierarchy is enforced in the `GetDocuments` query handler — not in the database layer.

---

## State Enumerations

### `DocumentState` / `VersionState` (shared)

```
draft | in_review | approved | effective | rejected | obsolete | archived
```

### `WorkflowInstanceState`

```
active | completed | rejected | recalled
```

### `WorkflowStepInstanceState`

```
pending | active | completed | rejected
```

### `ApprovalAction`

```
approve | reject | send_back | comment
```

### `StorageProvider`

```
s3 | sharepoint
```

### `AccountType`

```
organizational | personal
```
