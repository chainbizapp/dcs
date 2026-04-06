# Feature Specification: Document Control System

**Feature Branch**: `001-document-control-system`
**Created**: 2026-04-05
**Status**: Draft

## Product Purpose

The Document Control System (DCS) enables organizations to manage the full lifecycle of controlled documents in compliance with ISO 27001 requirements. It provides a centralized platform for document registration, versioning, approval workflows, access control, and audit trails. The system replaces manual or fragmented document management processes with a governed, auditable, and role-controlled workflow that ensures only authorized, current versions of documents are accessible to the right people at the right time.

## Business Users

| Role | Responsibilities |
|------|-----------------|
| **System Administrator** | Manages configuration, users, roles, storage providers, and retention policies |
| **Document Controller** | Creates and maintains document records, manages metadata and categories |
| **Document Owner** | Creates documents, uploads files, submits for review, and manages revisions |
| **Reviewer** | Reviews submitted documents and provides comments before approval |
| **Approver** | Approves or rejects documents, marks documents as Effective or Obsolete |
| **Reader / Viewer** | Views and downloads approved/effective documents based on access rights |
| **External User** | (Optional) Controlled read-only access to specific documents |

---

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Document Registration & Version Upload (Priority: P1)

A Document Owner creates a new document record with full metadata and uploads the associated file. The system registers the document at version 1.0, stores the file reference (not the raw file), and places the document in Draft state.

**Why this priority**: This is the foundational capability. Without the ability to create and register a document, no other workflow, approval, or access control function can operate. Every other story depends on this working correctly.

**Independent Test**: A Document Owner can register a new document with all required metadata fields, upload a file, and confirm that the document appears in the document list in Draft state with version 1.0, a stored file reference, and a creation audit log entry.

**Acceptance Scenarios**:

1. **Given** an authenticated Document Owner, **When** they submit a new document with Document Code, Title, Category, Department, Owner, Confidentiality Level, Effective Date, Review Due Date, Retention Period, and an uploaded file, **Then** the system creates a document record in Draft state at version 1.0, stores the file reference with storage provider and file path, and records a "Document Created" audit log entry.
2. **Given** a document in Draft state, **When** the Document Owner uploads a revised file, **Then** the system creates a new version (e.g., 1.1 or 2.0), the previous version remains intact and queryable, and the new upload is recorded in the audit trail.
3. **Given** a document upload in progress, **When** the user attempts to overwrite an existing version's file directly, **Then** the system rejects the action and returns an error indicating that a new version must be created instead.
4. **Given** an authenticated user without the Document Owner or Document Controller role, **When** they attempt to create a document, **Then** the system denies access and returns an authorization error.

---

### User Story 2 - Document Approval Workflow (Priority: P2)

A Document Owner submits a Draft document for review. Reviewers add comments, and the document is routed to an Approver. The Approver approves or rejects the document, and upon approval it transitions through Approved → Effective. Rejection sends the document back to Draft for revision.

**Why this priority**: The approval workflow is the core compliance mechanism. An unreviewed, unapproved document cannot be considered a controlled document under ISO 27001. This story delivers the primary value proposition of the system.

**Independent Test**: Starting from a registered Draft document (P1), a Document Owner can submit it for review, a Reviewer can add comments, an Approver can approve it, and the document transitions to Approved then Effective — with all actions recorded in the approval history and audit trail.

**Acceptance Scenarios**:

1. **Given** a document in Draft state, **When** the Document Owner submits it for review, **Then** the document transitions to "In Review" state, the assigned Reviewers are notified, and the submission is logged in the audit trail.
2. **Given** a document in "In Review" state, **When** a Reviewer submits a review comment, **Then** the comment is saved against the document version and visible in the approval history.
3. **Given** a document in "In Review" state, **When** an Approver approves it, **Then** the document transitions to "Approved" state, the approver's identity, timestamp, and approval comments are recorded, and the event is logged in the audit trail.
4. **Given** an approved document, **When** an Approver marks it as Effective, **Then** the document transitions to "Effective" state, a "Mark Effective" audit entry is created, and the previous effective version (if any) is automatically transitioned to "Obsolete."
5. **Given** a document in "In Review" state, **When** an Approver rejects it, **Then** the document returns to "Draft" state, a mandatory rejection reason is stored, and the rejection is logged in the audit trail.
6. **Given** a multi-step approval workflow, **When** the first approver approves, **Then** the document routes to the next approver in sequence rather than immediately transitioning to Approved.

---

### User Story 3 - Access Control by Role, Department & Confidentiality (Priority: P3)

Users can only view, download, and act on documents that they are authorized to access based on their role, department assignment, and the document's confidentiality level.

**Why this priority**: Access control is a non-negotiable ISO 27001 requirement. Without it, confidential documents would be accessible to unauthorized users, defeating the compliance purpose of the system.

**Independent Test**: A Reader in Department A with Confidential access cannot see documents marked Restricted from Department B. A Viewer can download Effective documents they are authorized for, and the download is logged in the audit trail.

**Acceptance Scenarios**:

1. **Given** a document with confidentiality level "Restricted", **When** a user whose role does not grant Restricted access attempts to view it, **Then** the system denies access and the document does not appear in the user's search results or document list.
2. **Given** a user assigned to Department A, **When** they browse documents, **Then** they only see documents scoped to Department A or documents with no department restriction, unless their role grants cross-department access.
3. **Given** an authenticated user with Reader role, **When** they download an Effective document they are authorized for, **Then** the download succeeds and a "File Downloaded" audit log entry is created with the user's identity and timestamp.
4. **Given** an unauthenticated request to any API endpoint, **Then** the system returns a 401 Unauthorized response and no data is returned.

---

### User Story 4 - Document Search & Retrieval (Priority: P4)

Users can search and filter the document library to find relevant documents quickly. Search respects the user's access rights — users never see results for documents they are not authorized to view.

**Why this priority**: Without search and retrieval, the document library becomes unusable at scale. This story makes the system operationally valuable to daily users.

**Independent Test**: A logged-in Reader can search for documents by keyword, filter by status, category, and department, and receive paginated results containing only documents they are authorized to view, within two seconds.

**Acceptance Scenarios**:

1. **Given** an authenticated user, **When** they search by document code or title keyword, **Then** the system returns a paginated list of matching documents the user is authorized to view, sorted by relevance.
2. **Given** an authenticated user, **When** they apply filters (status, category, owner, department, effective date range, review due date range), **Then** the results are narrowed to documents matching all applied filters and the user's access rights.
3. **Given** a search query that returns no results, **When** the user submits it, **Then** the system returns an empty result set with a clear "no documents found" message — not an error.
4. **Given** a document list endpoint, **When** no pagination parameters are provided, **Then** the system returns the first page of results using default page size (assumed 25) rather than returning all records.

---

### User Story 5 - Audit Trail & Compliance Reporting (Priority: P5)

Administrators and Document Controllers can view and export a complete, tamper-evident audit trail of all document-related actions for compliance reporting and security investigations.

**Why this priority**: The audit trail is the evidence of control effectiveness required by ISO 27001 auditors. Without it, the system cannot demonstrate compliance even if all other controls are in place.

**Independent Test**: An Administrator can filter the audit log by document, user, action type, and date range, and export the results. All actions from previous stories (create, upload, submit, approve, download) appear in the log with accurate actor identity and timestamps.

**Acceptance Scenarios**:

1. **Given** an Administrator viewing the audit trail, **When** they filter by document ID, **Then** they see all events associated with that document in chronological order including creator, uploader, reviewers, approvers, and downloaders.
2. **Given** an audit log entry, **Then** it MUST contain: actor user ID, actor display name, action type, resource type, resource ID, timestamp (UTC), and a before/after summary of changed fields (where applicable).
3. **Given** a Document Controller exporting the audit log for a date range, **When** they request an export, **Then** the system produces a downloadable report in a standard format (CSV or PDF) containing all matching entries.
4. **Given** an audit log entry that has been written, **When** any user (including administrators) attempts to edit or delete the entry via any application interface, **Then** the system rejects the action — audit entries are immutable.

---

### User Story 6 - Pending Approvals Dashboard & Review Reminders (Priority: P6)

Approvers see a dashboard of documents awaiting their action. Document Owners and Reviewers receive notifications when documents are assigned to them, and the system sends reminders when review due dates are approaching.

**Why this priority**: Without visibility into pending actions, approvals stall and review cycles are missed — directly impacting compliance posture.

**Independent Test**: An Approver logging in sees a dashboard widget listing all documents in "In Review" state assigned to them. A Document Owner receives a notification when a document they own is rejected.

**Acceptance Scenarios**:

1. **Given** an Approver logs in, **When** they view the dashboard, **Then** they see a list of documents awaiting their approval, sorted by submission date (oldest first).
2. **Given** a document submitted for review, **When** the system routes it to an Approver, **Then** the Approver receives a notification (in-app) within the same session and the document appears on their pending approvals list.
3. **Given** a document whose Review Due Date is within 14 days, **When** the system performs its daily check, **Then** it sends a review due reminder notification to the Document Owner and assigned Reviewers.
4. **Given** a document is rejected, **When** the rejection is recorded, **Then** the Document Owner receives a notification containing the rejection reason and a link to the document.

---

### User Story 7 - System Administration & Configuration (Priority: P7)

System Administrators can manage the foundational configuration of the system: document categories, departments, roles, workflow templates, storage provider settings, retention policies, and user-role assignments.

**Why this priority**: Without administration capabilities, the system cannot be configured for an organization's specific structure. This is required before any other story can be fully exercised in a real deployment, but it is not P1 because a pre-seeded configuration is sufficient for MVP demonstration.

**Independent Test**: An Administrator can create a new document category, create a department, assign a user to a role, and configure which storage provider is active — all without requiring a code deployment.

**Acceptance Scenarios**:

1. **Given** an Administrator, **When** they create a new document category with a name and description, **Then** the category is available for selection when Document Owners create new documents.
2. **Given** an Administrator, **When** they assign a user to a role, **Then** the user's permissions change immediately on their next authenticated request without requiring re-login.
3. **Given** an Administrator, **When** they configure the active storage provider (S3 or SharePoint) via the administration interface, **Then** subsequent file uploads are routed to the configured provider without code changes.
4. **Given** an Administrator, **When** they define a retention policy for a document category (e.g., 7 years), **Then** documents of that category display the calculated retention expiry date and appear on the expiring retention dashboard widget.

---

### Edge Cases

- What happens when a document is submitted for review but no Reviewers are assigned to the workflow step? The system MUST prevent submission and display a configuration error.
- What happens when a file upload fails mid-transfer? The system MUST not create a partial version record; the transaction MUST be rolled back.
- What happens when a user's role is changed while they have an active session? Authorization checks MUST use the current role at request time, not cached session state.
- What happens when a document in Effective state has its owner changed? The change MUST be logged in the audit trail and MUST NOT require re-approval.
- What happens when a retention period expires for an Effective document? The system flags it on the dashboard but MUST NOT auto-archive without explicit Approver or Administrator action.
- What happens when two Document Owners attempt to create a document with the same Document Code simultaneously? The system MUST enforce uniqueness and return a conflict error to the second requestor.
- What happens when a Document Owner attempts to upload a new version while version N is still In Review? The system MUST block the upload and return an error stating that a review is already in progress for this document.

---

## Clarifications

### Session 2026-04-05

- Q: Can a new version be uploaded/submitted for review while a prior version is still In Review? → A: No. Only one version may be In Review at a time. Uploading a new version is blocked until the current review concludes (approved, rejected, or recalled).
- Q: Within a multi-step workflow, must all assigned approvers on a step approve, or does any one suffice? → A: Unanimous — all assigned approvers on a step must approve before the step completes. Any one rejection immediately rejects the step. Quorum (any one) is configurable per step in the workflow template; unanimous is the default.
- Q: Do personal Microsoft accounts require an explicit Administrator gate before receiving roles, or is open auto-provisioning sufficient? → A: Open auto-provisioning. Any personal Microsoft account can authenticate and be provisioned with zero roles. No additional activation gate is required; the deny-all default prevents access until an Administrator explicitly assigns a role.
- Q: Is the storage provider a single system-wide setting or selectable per document? → A: One active provider system-wide, set by Administrator configuration. All new uploads go to the active provider. Historical FileReference records retain their original provider field so older files remain resolvable after a provider migration.
- Q: What is the audit log retention period? → A: Configurable by Administrator with a system-enforced minimum of 2 years. Default is 2 years if not explicitly configured. Audit log entries MUST NOT be purged before the configured retention period expires.

---

## Requirements *(mandatory)*

### Functional Requirements

#### Document Registration & Metadata

- **FR-001**: System MUST allow authenticated Document Owners and Document Controllers to create a new document record with the following mandatory fields: Document Code (unique), Title, Category, Department, Owner, and Confidentiality Level.
- **FR-002**: System MUST enforce uniqueness of Document Code across the entire document registry.
- **FR-003**: System MUST support the following optional metadata fields on document creation: Effective Date, Review Due Date, Retention Period, and Tags/Keywords.
- **FR-004**: System MUST allow metadata to be edited on Draft documents. Metadata edits on Effective documents MUST be logged and restricted to authorized roles.

#### File Storage

- **FR-005**: System MUST allow file upload for any document version. The system MUST store only the file reference (storage provider, file path/object key, version relation) — not the binary file itself in the primary database.
- **FR-006**: System MUST support two pluggable file storage backends: Microsoft SharePoint and AWS S3. Exactly one provider is active system-wide at any time, configured by an Administrator without code deployment. All new file uploads MUST be routed to the active provider. Each `FileReference` record MUST store the provider it was written to, so files uploaded under a previous provider remain resolvable after a provider migration.
- **FR-007**: System MUST proxy all file download requests through an authorization check before returning a pre-signed URL or proxied stream. Direct storage URLs MUST NOT be exposed to end users.

#### Version Control

- **FR-008**: System MUST assign version 1.0 to the initial document. Subsequent revisions MUST increment the version number (minor: 1.0 → 1.1; major: 1.0 → 2.0). The versioning type (major/minor) MUST be selectable by the uploader.
- **FR-009**: System MUST prevent overwriting an existing version's file. A new file upload MUST always produce a new version record.
- **FR-009a**: A document MUST NOT have more than one version in "In Review" state simultaneously. If a version is currently In Review, the system MUST block submission of any new version until the active review concludes (approved, rejected, or recalled by the Document Owner).
- **FR-010**: System MUST retain all previous versions with their full metadata and file references. All versions MUST be queryable through the version history endpoint.

#### Workflow & Lifecycle

- **FR-011**: System MUST enforce the document lifecycle: Draft → In Review → Approved → Effective → Obsolete. The Archived and Rejected states are transient/terminal states outside the main promotion path.
- **FR-012**: System MUST support the following workflow actions: Submit for Review, Approve, Reject (with mandatory reason), Send Back for Revision, Mark Effective, and Mark Obsolete.
- **FR-013**: System MUST support both single-step and multi-step approval workflows. Workflow templates MUST be configurable per document category. Each workflow step MUST default to unanimous approval (all assigned approvers must approve); quorum (any one approver suffices) MUST be configurable per step in the workflow template.
- **FR-014**: System MUST prevent a document in Effective state from being soft-deleted without first completing an explicit Obsolete workflow action that records the reason and responsible actor.

#### Approval Process

- **FR-015**: System MUST record all approval actions with: approver identity, timestamp (UTC), action type (approve/reject/delegate), and optional comment.
- **FR-016**: System MUST make the full approval history of a document version accessible to authorized users.
- **FR-017**: System MUST support review comments from Reviewers, stored against the document version and visible to the Document Owner and subsequent workflow participants.

#### Access Control

- **FR-018**: System MUST enforce role-based access control for all operations. The default access policy is deny-all; access MUST be explicitly granted by role.
- **FR-019**: System MUST restrict document visibility by department assignment: users see documents from their department and documents with no department restriction, unless their role grants broader access.
- **FR-020**: System MUST restrict document visibility by confidentiality level: users whose role does not include a confidentiality level's access grant MUST NOT see or retrieve documents at that level.

#### Authentication & Identity

- **FR-021**: System MUST authenticate all users via Microsoft Entra ID, supporting both organizational and personal Microsoft accounts.
- **FR-022**: System MUST maintain an internal user record in PostgreSQL linked to the Entra ID subject identifier. Role assignments MUST be stored and enforced internally — not derived solely from identity token claims.
- **FR-023**: System MUST automatically provision a local user record on first successful authentication if one does not exist, for both organizational and personal Microsoft accounts. Newly provisioned users MUST have no roles assigned and MUST have no access to any document or feature until an Administrator explicitly assigns them a role. No additional activation gate is required beyond the deny-all default.

#### Audit Trail

- **FR-024**: System MUST create an immutable audit log entry for every critical action: document created, metadata edited, file uploaded, workflow submitted, approved, rejected, file downloaded, permissions changed, document obsoleted/archived.
- **FR-025**: Every audit log entry MUST contain: actor user ID, actor display name, action type, resource type, resource ID, timestamp (UTC ISO 8601), and a summary of changed values (before/after for metadata edits).
- **FR-026**: Audit log entries MUST NOT be editable or deletable by any user through any application interface.
- **FR-026a**: Audit log entries MUST be retained for a configurable period with a system-enforced minimum of 2 years. The default retention period is 2 years if not explicitly configured by an Administrator. Entries MUST NOT be eligible for purge before the configured retention period expires.
- **FR-027**: System MUST provide a queryable audit log API accessible to Administrators and Document Controllers, supporting filters: document ID, user ID, action type, date range. Results MUST be paginated.

#### Search & Retrieval

- **FR-028**: System MUST provide full-text search across document code and title. Search results MUST respect the requesting user's access rights.
- **FR-029**: System MUST support filtering the document list by: status, category, owner, department, effective date range, review due date range, and storage provider.
- **FR-030**: All document list endpoints MUST return paginated results. Unbounded queries returning all records in a single response are prohibited.

#### Dashboard & Monitoring

- **FR-031**: System MUST provide a dashboard showing: pending approvals (for Approvers), documents due for review within 14 days, recently updated documents, and documents with expiring retention records.
- **FR-032**: Dashboard data MUST reflect real-time state based on the requesting user's role and access rights.

#### Notifications

- **FR-033**: System MUST send in-app notifications for: document submitted for review (to Reviewers and Approvers), document approved (to Owner), document rejected (to Owner with rejection reason), document marked Effective (to Owner), and review due reminder (14 days before Review Due Date).
- **FR-034**: Notifications MUST be dismissible and MUST display the document name, relevant action, and a direct link to the document.

#### Administration

- **FR-035**: System MUST allow Administrators to manage: document categories, departments, roles, workflow templates, storage provider configuration, retention policies, and user-role assignments.
- **FR-036**: Role changes MUST take effect on the user's next authenticated request without requiring re-login or session invalidation.

### Key Entities *(include if feature involves data)*

- **Document**: The top-level controlled record. Has a unique Document Code, title, category, department, owner, confidentiality level, lifecycle state, and metadata fields. Contains one or more Versions.
- **Document Version**: A specific revision of a Document. Has a version number (major.minor), lifecycle state, file reference(s), and is immutable once created. Linked to Approval Records.
- **File Reference**: Metadata record pointing to the physical file in an external storage provider. Contains: storage provider type, file path/object key, file name, file size, MIME type, and upload timestamp. Never exposes raw storage credentials.
- **Workflow Template**: Configuration defining the required approval steps for a document category. Contains ordered steps, each with a required role and a quorum setting (default: unanimous — all assigned approvers must approve; configurable to any-one per step).
- **Approval Record**: A log of a workflow action (submit, approve, reject, etc.) taken by a specific user on a specific document version. Immutable once created.
- **Audit Log Entry**: An immutable record of any critical system action. Contains actor, action type, resource, timestamp, and state delta.
- **User**: Internal application user record linked to a Microsoft Entra ID subject. Has roles, department assignment, and profile information.
- **Role**: A named set of permissions. Assigned to users via the administration interface and stored in PostgreSQL.
- **Notification**: An in-app message linked to a document event, targeted at specific users. Has read/dismissed state.
- **Document Category**: A classification label for documents, linked to a workflow template and optional default retention policy.
- **Department**: An organizational unit. Documents and users are scoped to departments for access control.
- **Retention Policy**: Rules defining how long documents of a category must be retained before they may be archived or purged.

---

## Non-Functional Requirements

### Security

- **NFR-S-001**: All API endpoints MUST require a valid authentication token. Unauthenticated requests MUST return 401.
- **NFR-S-002**: All API endpoints MUST perform role-based authorization before processing. Unauthorized requests MUST return 403.
- **NFR-S-003**: File access MUST require an authorization check at request time. Pre-signed or proxied URLs MUST have a short-lived expiry (assumed: 15 minutes).
- **NFR-S-004**: Audit log entries MUST be write-only from the application's perspective. No update or delete operations are permitted on audit records. Entries MUST be retained for the Administrator-configured retention period (minimum 2 years, default 2 years).
- **NFR-S-005**: Sensitive configuration (storage credentials, client secrets, database connection strings) MUST be managed via environment variables or a secrets manager — never stored in source code or application configuration files committed to version control.

### Performance

- **NFR-P-001**: Document list and search endpoints MUST return the first page of results in under 2 seconds for up to 100,000 documents under normal enterprise load.
- **NFR-P-002**: File upload and download operations MUST not block metadata API response times; file I/O MUST be isolated to the storage integration layer.
- **NFR-P-003**: The system MUST remain responsive under a concurrent user load representative of an enterprise organization (assumed baseline: 200 simultaneous users).
- **NFR-P-004**: Long-running operations (bulk imports, report generation) MUST be executed asynchronously and MUST NOT block the HTTP request thread.

### Maintainability

- **NFR-M-001**: The backend MUST follow Clean Architecture with strict layer separation (Domain, Application, Infrastructure, API).
- **NFR-M-002**: Storage provider integrations MUST be interchangeable at configuration time via a pluggable interface. Switching providers MUST require no code changes.
- **NFR-M-003**: Workflow approval logic MUST be isolated in the Application layer and configurable via workflow templates — no workflow rules hard-coded in controllers or infrastructure.
- **NFR-M-004**: All domain business rules MUST be independently unit-testable without requiring a database, file storage, or identity provider connection.

### Deployment

- **NFR-D-001**: The system MUST support deployment on-premises or in a private cloud environment without dependency on public internet services at runtime (except Entra ID authentication flows).
- **NFR-D-002**: PostgreSQL MUST be the sole primary database. No dependency on managed cloud-specific database services is permitted.
- **NFR-D-003**: The API tier MUST be stateless to support horizontal scaling without session affinity requirements.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A Document Owner can register a new document, upload a file, submit for approval, and have it marked Effective in under 10 minutes, completing the full workflow without requiring administrator assistance.
- **SC-002**: Document list and search pages load and return results in under 2 seconds for a library of 100,000 documents under normal concurrent usage.
- **SC-003**: 100% of critical actions (create, upload, approve, reject, download, obsolete) produce an audit log entry — verifiable by querying the audit trail immediately after each action.
- **SC-004**: An unauthorized user receives an access denied response when attempting to view, download, or modify a document outside their permitted scope — with zero exceptions across all protected endpoints.
- **SC-005**: An Administrator can switch the active file storage provider from S3 to SharePoint (or vice versa) via configuration, and subsequent uploads succeed with no code deployment. Files uploaded under the previous provider remain downloadable via their stored FileReference.
- **SC-006**: A compliance auditor can retrieve the complete action history of any document — including all versions, workflow transitions, approvals, and downloads — from a single audit report export.
- **SC-007**: Review due reminder notifications are delivered to all relevant stakeholders at least 14 days before the review due date, with no missed reminders for active documents.

---

## Assumptions

- Users have access to a Microsoft Entra ID tenant (organizational or personal account). Single Sign-On is the only supported authentication method; username/password login is out of scope.
- The organization has a designated System Administrator who will configure categories, departments, roles, and workflow templates before end users begin using the system.
- File storage is provided by either AWS S3 or Microsoft SharePoint — the organization has an existing account with one of these providers. The DCS does not provision storage infrastructure.
- Notifications in MVP scope are in-app only (visible within the DCS interface). Email notification delivery is a future enhancement.
- Document content rendering (previewing PDFs or Office documents in-browser) is not required for MVP. Users download files to view them.
- The system is deployed in a single-region configuration for MVP. Multi-region replication and geographic redundancy are future enhancements.
- All timestamps in the system are stored and displayed in UTC. Timezone conversion for display is a future enhancement.
- Document Code format is free-text, alphanumeric. The system enforces uniqueness but does not enforce a specific code pattern (e.g., DOC-YYYY-NNN). Organizations define their own convention.
- Retention policy enforcement (auto-archival after retention period expiry) is advisory in MVP — the system flags expiring documents on the dashboard but does not automatically archive them.
- Workflow templates are configured per document category. If no template is configured for a category, the system falls back to a default single-step approval workflow.

---

## Constraints

- Google login, Facebook, and other non-Microsoft identity providers are out of scope.
- OCR, in-browser document editing, digital signatures, and AI-based classification are out of scope for MVP.
- External public sharing links (unauthenticated access) are out of scope.
- The system must operate in environments that may not have unrestricted internet access at runtime (on-premise deployments). All runtime dependencies must be self-hostable or accessible via controlled network egress.
- Explicit per-user permission overrides (granting a specific user access to a specific document outside their role/department) are a future enhancement; MVP enforces access solely via role and department.

---

## MVP Scope

The following capabilities constitute the Minimum Viable Product, delivering a fully compliant, end-to-end document control workflow:

1. **Document Registration** — Create document records with all required and optional metadata fields (FR-001 to FR-004).
2. **File Upload & Storage** — Upload files with pluggable S3/SharePoint backend; store file references; no direct storage URL exposure (FR-005 to FR-007).
3. **Version Control** — Major/minor versioning; immutable previous versions; no overwrite (FR-008 to FR-010).
4. **Document Lifecycle & Approval Workflow** — Full state machine (Draft → In Review → Approved → Effective → Obsolete); single-step and multi-step approval; rejection with reason (FR-011 to FR-017).
5. **Role-Based Access Control** — Deny-all default; access by role, department, and confidentiality level (FR-018 to FR-020).
6. **Authentication via Entra ID** — Organizational and personal Microsoft accounts; internal user provisioning; internal role storage (FR-021 to FR-023).
7. **Immutable Audit Trail** — All critical actions logged; queryable by authorized users; export to CSV/PDF (FR-024 to FR-027).
8. **Search & Retrieval** — Full-text search; multi-field filtering; paginated results; access-filtered (FR-028 to FR-030).
9. **Pending Approvals Dashboard** — Role-scoped dashboard widgets for approvals and review due reminders (FR-031 to FR-032).
10. **In-App Notifications** — Workflow event notifications for Owners, Reviewers, and Approvers (FR-033 to FR-034).
11. **Administration** — Category, department, role, workflow template, storage, and retention policy management (FR-035 to FR-036).

---

## Future Enhancement Scope

The following items are explicitly deferred from MVP and should be tracked as planned enhancements:

- **Email & push notifications** — Delivery of workflow events via email or mobile push, in addition to in-app notifications.
- **Per-user explicit permissions** — Grant a specific user access to a specific document outside their role or department scope.
- **In-browser document preview** — Render PDFs and Office documents within the application without downloading.
- **Digital signature integration** — Cryptographic signing of approvals tied to the approver's identity.
- **OCR & full-text indexing** — Extract and index the content of uploaded documents for full-text search within document bodies.
- **AI-based document classification** — Automatically suggest category, tags, and confidentiality level based on document content.
- **External public sharing links** — Generate time-limited, unauthenticated access links for specific documents for external parties.
- **Google Workspace identity provider** — Support Google accounts as an additional authentication provider.
- **Timezone-aware display** — Convert UTC timestamps to the user's local timezone in the UI.
- **Multi-region deployment** — Geographic redundancy and cross-region replication for high-availability deployments.
- **Automated retention enforcement** — System-triggered archival or deletion workflow when a document's retention period expires.
- **Bulk document import** — Import multiple documents and metadata records from a spreadsheet or structured file.
- **Document comparison** — Side-by-side visual diff between two versions of a document.
- **Mobile application** — Native iOS/Android companion app for approval workflows and document access.
