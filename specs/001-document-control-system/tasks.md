---
description: "Task list for Document Control System implementation"
---

# Tasks: Document Control System

**Input**: Design documents from `/specs/001-document-control-system/`
**Prerequisites**: plan.md ✅ spec.md ✅ research.md ✅ data-model.md ✅ contracts/ ✅

**Organization**: Tasks are grouped by user story to enable independent implementation and testing.
Tests are included throughout as each story should be independently verifiable.

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (different files, no blocking dependencies)
- **[Story]**: Which user story this task belongs to (US1–US7)
- All file paths are absolute from repo root

## Path Conventions

- **Backend**: `backend/src/DCS.{Layer}/...`
- **Frontend**: `frontend/src/...`
- **Tests**: `backend/tests/DCS.{Layer}.Tests/...`

---

## Phase 1: Setup (Project Initialization)

**Purpose**: Scaffold the repository structure, solution layout, and development tooling.

- [x] T001 Create backend .NET 8 solution with four projects: `backend/DCS.sln`, `backend/src/DCS.Domain/DCS.Domain.csproj`, `backend/src/DCS.Application/DCS.Application.csproj`, `backend/src/DCS.Infrastructure/DCS.Infrastructure.csproj`, `backend/src/DCS.Api/DCS.Api.csproj`
- [x] T002 [P] Create frontend Next.js 14 App Router project at `frontend/` with TypeScript, Tailwind CSS, and ESLint (`npx create-next-app@latest frontend --typescript --tailwind --eslint --app`)
- [x] T003 [P] Create test projects: `backend/tests/DCS.Domain.Tests/`, `backend/tests/DCS.Application.Tests/`, `backend/tests/DCS.Integration.Tests/` (xUnit + FluentAssertions + Testcontainers.PostgreSql)
- [x] T004 [P] Add backend NuGet packages to each project per plan.md: MediatR 12, EF Core 8 + Npgsql, Microsoft.Identity.Web 2.x, FluentValidation, Serilog + sinks, AWSSDK.S3, PnP.Framework to `backend/src/DCS.Infrastructure/DCS.Infrastructure.csproj`
- [x] T005 [P] Add frontend npm packages: `@azure/msal-browser`, `@tanstack/react-query`, `zustand`, `axios` to `frontend/package.json`
- [x] T006 [P] Create environment config templates: `backend/.env.example` and `frontend/.env.local.example` with all required variables documented per `quickstart.md`

**Checkpoint**: Solution builds, `npm install` succeeds, test runners execute (empty).

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that ALL user stories depend on. Nothing else starts until this phase is complete.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Domain Entities

- [x] T007 [P] Create `DocumentState` and `VersionState` enums in `backend/src/DCS.Domain/Enums/DocumentState.cs` (values: `Draft, InReview, Approved, Effective, Rejected, Obsolete, Archived`)
- [x] T008 [P] Create supporting enums in `backend/src/DCS.Domain/Enums/`: `WorkflowAction.cs`, `QuorumType.cs` (`Unanimous, AnyOne`), `StorageProvider.cs` (`S3, SharePoint`), `AccountType.cs` (`Organizational, Personal`)
- [x] T009 [P] Create value objects in `backend/src/DCS.Domain/ValueObjects/`: `DocumentCode.cs` (enforces non-empty, alphanumeric), `VersionNumber.cs` (major + minor, comparison logic), `ConfidentialityLevel.cs` (ordered hierarchy: Public < Internal < Confidential < Restricted)
- [x] T010 Create core domain entities in `backend/src/DCS.Domain/Entities/`: `User.cs`, `Role.cs`, `Department.cs`, `DocumentCategory.cs`, `WorkflowTemplate.cs`, `WorkflowStep.cs` — fields per `data-model.md`; no EF Core attributes (pure POCO)
- [x] T011 Create document lifecycle entities in `backend/src/DCS.Domain/Entities/`: `Document.cs`, `DocumentVersion.cs`, `FileReference.cs`, `WorkflowInstance.cs`, `WorkflowStepInstance.cs`, `ApprovalRecord.cs` — fields per `data-model.md`
- [x] T012 [P] Create `AuditLogEntry.cs` and `Notification.cs` entities in `backend/src/DCS.Domain/Entities/` — fields per `data-model.md`; both are append-only (no Update permitted on AuditLogEntry)
- [x] T013 [P] Create domain exceptions in `backend/src/DCS.Domain/Exceptions/`: `DomainException.cs` (base), `VersionInReviewException.cs`, `InvalidStateTransitionException.cs`, `InsufficientPermissionException.cs`
- [x] T014 [P] Create domain repository interfaces in `backend/src/DCS.Domain/Interfaces/Repositories/`: `IDocumentRepository.cs`, `IDocumentVersionRepository.cs`, `IWorkflowRepository.cs`, `IAuditLogRepository.cs`, `IUserRepository.cs`, `INotificationRepository.cs` — each interface defines only operations needed by Domain/Application
- [x] T015 Unit test domain value objects and enums in `backend/tests/DCS.Domain.Tests/ValueObjects/DocumentCodeTests.cs`, `VersionNumberTests.cs`, `ConfidentialityLevelTests.cs`

### EF Core & Database

- [x] T016 Create `DcsDbContext.cs` in `backend/src/DCS.Infrastructure/Persistence/` with all DbSets, soft-delete global query filters (`WHERE deleted_at IS NULL`), and override `SaveChangesAsync` to convert deletes to soft-deletes setting `deleted_at` + `deleted_by`
- [x] T017 Create `IEntityTypeConfiguration<T>` configurations in `backend/src/DCS.Infrastructure/Persistence/Configurations/` — one file per entity: primary keys, column types, indexes (per `data-model.md`), relationships, enum-to-string conversions
- [x] T018 Create concrete repository implementations in `backend/src/DCS.Infrastructure/Persistence/Repositories/` implementing each interface from T014; use EF Core with async methods and proper cancellation tokens
- [x] T019 Add initial EF Core migration `backend/src/DCS.Infrastructure/Persistence/Migrations/` (`dotnet ef migrations add InitialSchema`); add `DataSeeder.cs` that seeds system roles (`SystemAdministrator`, `DocumentController`, `DocumentOwner`, `Reviewer`, `Approver`, `Reader`) and default `system_settings` rows
- [x] T020 Integration test: PostgreSQL connectivity and migration apply in `backend/tests/DCS.Integration.Tests/Infrastructure/DatabaseTests.cs` using Testcontainers

### Application Layer Foundation

- [x] T021 [P] Register MediatR and set up pipeline in `backend/src/DCS.Application/DependencyInjection.cs`; create `ValidationBehaviour.cs` (FluentValidation), `AuthorizationBehaviour.cs` (checks `ICurrentUserService` permissions), `AuditBehaviour.cs` (writes `AuditLogEntry` for all mutating commands) in `backend/src/DCS.Application/Common/Behaviours/`
- [x] T022 [P] Create application interfaces in `backend/src/DCS.Application/Common/Interfaces/`: `IFileStorageProvider.cs` (Upload, Download, GetPresignedUrl, Delete, MoveToArchive), `ICurrentUserService.cs` (UserId, DisplayName, Roles, Permissions, MaxConfidentialityLevel), `INotificationService.cs`, `IBackgroundJobService.cs`
- [x] T023 [P] Create shared models in `backend/src/DCS.Application/Common/Models/`: `PaginatedResult<T>.cs`, `FileUploadRequest.cs`, `FileUploadResult.cs`, `Result.cs` (success/failure discriminated union for command results)

### Authentication & Authorization

- [x] T024 Configure `Microsoft.Identity.Web` JWT bearer authentication in `backend/src/DCS.Api/Program.cs`; bind `AzureAd` settings from environment; configure multi-tenant + consumer accounts (`TenantId: "common"`)
- [x] T025 Create `UserProvisioningMiddleware.cs` in `backend/src/DCS.Api/Middleware/`: on each authenticated request, extract `sub` claim, look up or INSERT `User` record, determine `AccountType` from `tid` claim, load user's roles from `user_roles` table, set on `ICurrentUserService` (scoped DI)
- [x] T026 Create `CorrelationIdMiddleware.cs` and `GlobalExceptionMiddleware.cs` in `backend/src/DCS.Api/Middleware/`; configure Serilog structured JSON logging with correlation ID enrichment, W3C TraceContext propagation, and log-level configuration in `backend/src/DCS.Api/Program.cs`

**Checkpoint**: Foundation complete. `dotnet build` passes. Integration test T020 passes. All user story implementation can now begin in parallel.

---

## Phase 3: User Story 1 — Document Registration & Version Upload (Priority: P1) 🎯 MVP

**Goal**: A Document Owner can create a document record, upload a file, and see it in Draft state at version 1.0.

**Independent Test**: `POST /api/v1/documents` creates a document → `POST /api/v1/documents/{id}/versions` uploads a file → `GET /api/v1/documents/{id}` returns Draft state at v1.0 → audit log has 2 entries.

### Tests for User Story 1

- [x] T027 [P] [US1] Write integration test for `CreateDocument` command in `backend/tests/DCS.Integration.Tests/Documents/CreateDocumentTests.cs`: valid request creates document in Draft state; duplicate document code returns 409; missing required fields return 400
- [x] T028 [P] [US1] Write integration test for `UploadVersion` command in `backend/tests/DCS.Integration.Tests/Documents/UploadVersionTests.cs`: upload creates v1.0; second upload creates v1.1; upload blocked when version is InReview (409)

### Implementation for User Story 1

- [x] T029 [US1] Create `CreateDocumentCommand.cs` + `CreateDocumentCommandHandler.cs` + `CreateDocumentCommandValidator.cs` in `backend/src/DCS.Application/Documents/Commands/CreateDocument/`; handler creates `Document` + `DocumentVersion` v1.0 in Draft; fires `DocumentCreatedEvent`
- [x] T030 [US1] Create `UploadVersionCommand.cs` + `UploadVersionCommandHandler.cs` + `UploadVersionCommandValidator.cs` in `backend/src/DCS.Application/Documents/Commands/UploadVersion/`; handler checks no version is InReview (throws `VersionInReviewException` → 409 at API), determines next version number, calls `IFileStorageProvider.UploadAsync`, persists `DocumentVersion` + `FileReference`, fires `VersionUploadedEvent`
- [x] T031 [P] [US1] Create `S3FileStorageProvider.cs` in `backend/src/DCS.Infrastructure/Storage/`: implements `IFileStorageProvider`; uses `IAmazonS3`; object key pattern `documents/{documentId}/{versionId}/{filename}`; server-side AES-256 encryption; 15-min pre-signed URL expiry
- [x] T032 [P] [US1] Create `SharePointFileStorageProvider.cs` in `backend/src/DCS.Infrastructure/Storage/`: implements `IFileStorageProvider`; uses PnP.Framework or Microsoft.Graph SDK; relative URL as object key; 15-min sharing link expiry
- [x] T033 [US1] Create `StorageProviderFactory.cs` in `backend/src/DCS.Infrastructure/Storage/`: reads `storage.active_provider` from `SystemSettings` via `DcsDbContext`; returns correct `IFileStorageProvider` implementation; registered as scoped service
- [x] T034 [US1] Create `DocumentsController.cs` in `backend/src/DCS.Api/Controllers/`: `POST /api/v1/documents` (CreateDocument), `GET /api/v1/documents/{id}` (GetDocumentById); add `[Authorize]` and role policy checks; wire to MediatR
- [x] T035 [US1] Create `VersionsController.cs` in `backend/src/DCS.Api/Controllers/`: `POST /api/v1/documents/{id}/versions` (UploadVersion, multipart/form-data); `GET /api/v1/documents/{id}/versions` (GetVersions); `GET /api/v1/documents/{id}/versions/{vid}/download` (returns 302 redirect to pre-signed URL, writes audit entry)
- [x] T036 [P] [US1] Create `GetDocumentByIdQuery.cs` + handler in `backend/src/DCS.Application/Documents/Queries/GetDocumentById/`; returns full document DTO including active version and file info; applies access check via `ICurrentUserService`
- [x] T037 [P] [US1] Create frontend document creation form at `frontend/src/app/documents/new/page.tsx` and `frontend/src/components/documents/DocumentForm.tsx`; POST to API; redirect to document detail on success
- [x] T038 [US1] Create frontend version upload form at `frontend/src/components/documents/VersionUploadForm.tsx`; multipart upload to `POST /api/v1/documents/{id}/versions`; display current version and upload progress

**Checkpoint**: Document Owner can register a document, upload a file, and see it in Draft state at v1.0. Audit log has entries. Attempting to upload a second version while one is InReview returns a 409 error.

---

## Phase 4: User Story 2 — Document Approval Workflow (Priority: P2)

**Goal**: Full state machine Draft → InReview → Approved → Effective, with rejection returning to Draft.

**Independent Test**: Submit draft → Reviewer comments → Approver approves all steps → Mark Effective → previous Effective version automatically Obsoleted. Rejection returns to Draft with mandatory reason. All actions in audit trail.

### Tests for User Story 2

- [X] T039 [P] [US2] Write unit tests for `DocumentStateMachine` in `backend/tests/DCS.Domain.Tests/StateMachine/DocumentStateMachineTests.cs`: test all valid transitions, all invalid transitions throw `InvalidStateTransitionException`, concurrent version guard
- [X] T040 [P] [US2] Write integration tests for workflow endpoints in `backend/tests/DCS.Integration.Tests/Documents/WorkflowTests.cs`: submit → approve (unanimous, all must approve) → mark effective; submit → reject (requires reason); multi-step advancement

### Implementation for User Story 2

- [X] T041 [US2] Create `DocumentStateMachine.cs` in `backend/src/DCS.Domain/`: implement valid transition table (see `research.md` section 5); validate concurrent version guard; fire appropriate domain events on each transition; throw `InvalidStateTransitionException` for illegal transitions
- [X] T042 [US2] Create `WorkflowStepEvaluator.cs` in `backend/src/DCS.Application/Documents/`: evaluates step completion by quorum type (`Unanimous`: all approvers approved; `AnyOne`: first approval completes step); determines whether to advance `WorkflowInstance.current_step_order` or complete/reject workflow
- [X] T043 [US2] Create `SubmitForReviewCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/SubmitForReview/`: validates version is Draft; checks no other version is InReview; resolves `WorkflowTemplate` (category template or system default); creates `WorkflowInstance` + `WorkflowStepInstance` records; transitions version to InReview; fires `DocumentSubmittedEvent`
- [X] T044 [US2] Create `ApproveDocumentCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/ApproveDocument/`: validates caller holds `required_role` of current active step; creates `ApprovalRecord`; calls `WorkflowStepEvaluator`; if step complete advances to next step or fires `DocumentApprovedEvent`; on final approval sets document state to Approved
- [X] T045 [US2] Create `RejectDocumentCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/RejectDocument/`: validates caller holds `required_role`; validates reason is non-empty; creates `ApprovalRecord` with action `Reject`; terminates `WorkflowInstance`; transitions version to Rejected then Draft; fires `DocumentRejectedEvent`
- [X] T046 [US2] Create `SendBackForRevisionCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/SendBackForRevision/`: transitions version InReview → Draft; marks `WorkflowInstance` as Recalled; fires `DocumentSentBackEvent`
- [X] T047 [US2] Create `MarkEffectiveCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/MarkEffective/`: requires Approved state; transitions to Effective; atomically transitions previous Effective version of same document to Obsolete; updates `documents.active_version_id`; fires `DocumentMarkedEffectiveEvent`
- [X] T048 [US2] Create `MarkObsoleteCommand.cs` + handler in `backend/src/DCS.Application/Documents/Commands/MarkObsolete/`: requires Effective state; validates mandatory reason; transitions to Obsolete; fires `DocumentObsoletedEvent`
- [X] T049 [US2] Add workflow endpoints to `backend/src/DCS.Api/Controllers/WorkflowController.cs`: `POST /api/v1/documents/{id}/submit`, `POST /{id}/approve`, `POST /{id}/reject`, `POST /{id}/send-back`, `POST /{id}/mark-effective`, `POST /{id}/mark-obsolete`, `GET /{id}/workflow`; per `contracts/workflow.md`
- [X] T050 [US2] Create frontend approval panel at `frontend/src/components/documents/ApprovalPanel.tsx`; render current workflow step, pending approvers, action buttons (Approve/Reject/Send Back) gated by document state; integrate with `GET /workflow` and action endpoints; document detail page at `frontend/src/app/documents/[id]/page.tsx`

**Checkpoint**: Full workflow cycle is functional. Multi-step sequential approval with unanimous quorum works. Rejection terminates workflow and returns to Draft with reason.

---

## Phase 5: User Story 3 — Access Control by Role, Department & Confidentiality (Priority: P3)

**Goal**: All endpoints enforce RBAC + department scoping + confidentiality level filtering. Unauthenticated requests → 401, unauthorized → 403, out-of-scope documents invisible.

**Independent Test**: Reader in Dept A cannot see Restricted docs from Dept B. Unauthenticated request to any endpoint returns 401. Accessing a doc outside confidentiality level returns 404 (not 403, to prevent enumeration).

### Tests for User Story 3

- [X] T051 [P] [US3] Write integration tests for access control in `backend/tests/DCS.Integration.Tests/Security/AccessControlTests.cs`: unauthenticated → 401; wrong role → 403; wrong department → doc not in results; confidentiality level exceeded → doc not in results; file download by unauthorized user → 403

### Implementation for User Story 3

- [X] T052 [US3] Create authorization policies in `backend/src/DCS.Api/`: define named policies per operation (e.g., `"CanCreateDocument"`, `"CanApprove"`, `"CanViewAuditLog"`) in `Program.cs`; map policies to permission strings from `Role.permissions` jsonb; apply `[Authorize(Policy = "...")]` to all controller actions
- [X] T053 [US3] Implement confidentiality filtering in `GetDocumentsQueryHandler` and `GetDocumentByIdQueryHandler` in `backend/src/DCS.Application/Documents/Queries/`: resolve caller's `MaxConfidentialityLevel` from `ICurrentUserService`; filter out documents above caller's level; return 404 (not 403) for direct document lookups outside access
- [X] T054 [US3] Implement department scoping in all document query handlers: if caller's role does not grant `cross-department` permission, filter results to `documents.department_id = caller.department_id OR documents.department_id IS NULL`
- [X] T055 [P] [US3] Apply authorization checks to file download in `VersionsController.cs`: verify caller has access to the document before generating pre-signed URL; write `FILE_DOWNLOADED` audit entry even when 403 is returned (for security monitoring)
- [X] T056 [P] [US3] Unit test `AuthorizationBehaviour.cs` pipeline behaviour in `backend/tests/DCS.Application.Tests/Behaviours/AuthorizationBehaviourTests.cs`: verify correct permission codes are checked per command type

**Checkpoint**: Zero-trust access control validated. No document is visible to unauthorized users via list, search, or direct lookup. File download proxied and audited.

---

## Phase 6: User Story 4 — Document Search & Retrieval (Priority: P4)

**Goal**: Paginated, filtered, full-text search across the document library, respecting access rights.

**Independent Test**: Search returns results in < 2s for 100k docs. Results contain only authorized documents. All filter combinations work. Empty results return empty list, not error.

### Tests for User Story 4

- [X] T057 [P] [US4] Write integration tests for search in `backend/tests/DCS.Integration.Tests/Documents/SearchTests.cs`: keyword search; filter by state/category/department/owner; date range filters; empty result set; pagination; access-filtered results

### Implementation for User Story 4

- [X] T058 [US4] Enable `pg_trgm` extension in a new EF Core migration `backend/src/DCS.Infrastructure/Persistence/Migrations/`; add trigram index on `documents.title` and btree indexes per `data-model.md` covering indexes section
- [X] T059 [US4] Create `GetDocumentsQuery.cs` + `GetDocumentsQueryHandler.cs` in `backend/src/DCS.Application/Documents/Queries/GetDocuments/`: accept all filter parameters from `contracts/documents.md`; apply access filters from Phase 5 (T052–T054); use `IQueryable` with deferred execution; project to `DocumentSummaryDto`; return `PaginatedResult<DocumentSummaryDto>`
- [X] T060 [US4] Add `GET /api/v1/documents` endpoint to `DocumentsController.cs` with query parameter binding for all filters per `contracts/documents.md`; default pageSize 25, max 100; default sort `updatedAt desc`
- [X] T061 [P] [US4] Create frontend document list page at `frontend/src/app/documents/page.tsx`; `frontend/src/components/documents/DocumentList.tsx` and `frontend/src/components/shared/FilterPanel.tsx`; URL search params for filter state
- [X] T062 [P] [US4] Create `frontend/src/components/shared/Pagination.tsx` and `frontend/src/components/shared/SearchBar.tsx` shared components used across document list and audit views
- [X] T063 [US4] Frontend document detail page at `frontend/src/app/documents/[id]/page.tsx` — already implemented in Phase 4 with workflow panel
- [X] T064 [US4] Create version history page at `frontend/src/app/documents/[id]/versions/page.tsx`; list all versions with state, uploader, and date; each row has a download link for that version's file

**Checkpoint**: Document list is usable at scale. All filter combinations return correct, access-filtered, paginated results. Document detail and version history render correctly.

---

## Phase 7: User Story 5 — Audit Trail & Compliance Reporting (Priority: P5)

**Goal**: Immutable, queryable audit trail capturing all critical actions. Export to CSV/PDF.

**Independent Test**: After completing the P1–P4 workflow, every action (create, upload, submit, approve, download) appears in the audit log for that document with correct actor, timestamp, and state delta. Export produces a valid CSV with all entries.

### Tests for User Story 5

- [X] T065 [P] [US5] Write integration tests for audit logging in `backend/tests/DCS.Integration.Tests/Audit/AuditLogTests.cs`: create document → audit entry exists; reject → audit entry with before/after state; attempt to update audit entry → fails; export CSV → valid format

### Implementation for User Story 5

- [X] T066 [US5] Complete `AuditBehaviour.cs` in `backend/src/DCS.Application/Common/Behaviours/`: intercept all mutating commands; capture `before_state` (serialize current entity state before handler executes) and `after_state` (after handler completes); write `AuditLogEntry` via `IAuditLogRepository`; include `correlation_id` from `ICurrentUserService` / `Activity.Current`
- [X] T067 [US5] Implement domain event handlers for all document events in `backend/src/DCS.Application/Documents/EventHandlers/`: `OnDocumentCreated`, `OnVersionUploaded`, `OnDocumentSubmitted`, `OnDocumentApproved`, `OnDocumentRejected`, `OnDocumentMarkedEffective`, `OnDocumentObsoleted` — each writes an `AuditLogEntry` with the correct `action_type` code from `contracts/audit.md`
- [X] T068 [US5] Create `GetAuditLogQuery.cs` + handler in `backend/src/DCS.Application/Audit/Queries/GetAuditLog/`: supports all filters (`documentId`, `actorId`, `actionType`, `resourceType`, `from`, `to`); paginated; ordered by `created_at DESC`; restricted to `SystemAdministrator` | `DocumentController` roles
- [X] T069 [US5] Create `ExportAuditLogQuery.cs` + handler in `backend/src/DCS.Application/Audit/Queries/ExportAuditLog/`: applies same filters as GetAuditLog; streams CSV output using `CsvHelper` library; PDF option deferred to Phase 2
- [X] T070 [US5] Create `AuditController.cs` in `backend/src/DCS.Api/Controllers/`: `GET /api/v1/audit` (paginated query), `GET /api/v1/audit/export` (streaming CSV download); per `contracts/audit.md`
- [X] T071 [P] [US5] Create frontend audit log page at `frontend/src/app/audit/page.tsx` and `frontend/src/components/audit/AuditLogTable.tsx`; filter bar (document ID, actor, action type, date range); paginated table; "Export CSV" button
- [X] T072 [P] [US5] Unit test `AuditLogRepository.cs` in `backend/tests/DCS.Application.Tests/Repositories/AuditLogRepositoryTests.cs`: confirm Add succeeds; confirm no Update or Delete methods exist on the interface; confirm immutability

**Checkpoint**: Every action from US1–US4 appears in the audit log. Export produces a valid, complete CSV. Attempting to mutate an audit entry via any code path fails at the interface boundary.

---

## Phase 8: User Story 6 — Dashboard, Notifications & Review Reminders (Priority: P6)

**Goal**: Approvers see pending actions. Owners and Reviewers receive in-app notifications. Daily reminder for documents with review due within 14 days.

**Independent Test**: Approver's dashboard shows correct pending list. Rejected document triggers notification to Owner with reason. Review due reminder notification is created for document with review_due_date = today + 13 days.

### Tests for User Story 6

- [x] T073 [P] [US6] Write integration tests for notifications in `backend/tests/DCS.Integration.Tests/Notifications/NotificationTests.cs`: rejection creates notification; submission creates notification to approver; review reminder job creates notifications for due documents

### Implementation for User Story 6

- [x] T074 [US6] Implement `InAppNotificationService.cs` in `backend/src/DCS.Infrastructure/Notifications/`: implements `INotificationService`; inserts `Notification` records for `recipient_id` with event-specific `title` and `message` templates; called from domain event handlers
- [x] T075 [US6] Wire notification creation into domain event handlers in `backend/src/DCS.Application/Documents/EventHandlers/`: `OnDocumentRejected` → notify Owner with rejection reason; `OnDocumentSubmitted` → notify Reviewers and Approvers; `OnDocumentApproved` → notify Owner; `OnDocumentMarkedEffective` → notify Owner
- [x] T076 [US6] Create `ReviewReminderJob.cs` in `backend/src/DCS.Infrastructure/BackgroundJobs/`: implements `BackgroundService`; runs daily at 08:00 UTC; queries `document_versions` where state=Effective and `review_due_date` between today and today+`notifications.reminder_days`; creates `Notification` records; writes `REVIEW_REMINDER_SENT` audit entry
- [x] T077 [US6] Create `GetDashboardQuery.cs` + handler in `backend/src/DCS.Application/Documents/Queries/GetDashboard/`: returns `pendingApprovals` (versions InReview assigned to caller's role, for Approvers), `reviewsDueSoon`, `recentlyUpdated`, `expiringRetention`; all sections filtered to caller's access rights
- [x] T078 [US6] Create `NotificationsController.cs` in `backend/src/DCS.Api/Controllers/`: `GET /api/v1/notifications`, `PATCH /{id}/read`, `PATCH /read-all`, `DELETE /{id}`; per `contracts/audit.md`
- [x] T079 [US6] Add `GET /api/v1/dashboard` endpoint to a new `DashboardController.cs`; per `contracts/admin.md`
- [x] T080 [P] [US6] Create frontend dashboard page at `frontend/src/app/page.tsx` with widgets: `frontend/src/components/dashboard/PendingApprovalsWidget.tsx`, `ReviewDueWidget.tsx`, `RecentDocumentsWidget.tsx`, `ExpiringRetentionWidget.tsx`; role-aware (pending approvals widget only shown to Approvers)
- [x] T081 [P] [US6] Create `frontend/src/components/shared/NotificationBell.tsx`: polls `GET /api/v1/notifications?unreadOnly=true` every 60 seconds; shows unread count badge; dropdown with latest 5 notifications; "Mark all read" action
- [x] T082 [US6] Register `ReviewReminderJob` in `backend/src/DCS.Api/Program.cs`; configure daily schedule via `IHostedService`; ensure job is only active when the API is the designated primary instance (environment flag `REVIEW_JOB_ENABLED=true`)

**Checkpoint**: Dashboard populates correctly for each role. Notifications appear after workflow events. Review reminder creates notifications for documents due within the configured window.

---

## Phase 9: User Story 7 — System Administration & Configuration (Priority: P7)

**Goal**: Administrators can manage all reference data and system settings without code deployment.

**Independent Test**: Admin creates a category, assigns a workflow template, assigns a user to Approver role — user can immediately approve documents in the new category. Switching storage provider to SharePoint routes next upload to SharePoint.

### Tests for User Story 7

- [x] T083 [P] [US7] Write integration tests for admin operations in `backend/tests/DCS.Integration.Tests/Admin/AdminTests.cs`: create category; assign role to user; role effective on next request; switch storage provider; update audit retention setting (min 24 enforced)

### Implementation for User Story 7

- [x] T084 [US7] Create admin command handlers in `backend/src/DCS.Application/Admin/Commands/`: `CreateCategoryCommand`, `UpdateCategoryCommand`, `DeleteCategoryCommand`, `CreateDepartmentCommand`, `CreateWorkflowTemplateCommand`, `AssignUserRoleCommand`, `RemoveUserRoleCommand`, `UpdateSystemSettingCommand` (with `audit.retention_months >= 24` validation); all restricted to `SystemAdministrator` role
- [x] T085 [US7] Create admin query handlers in `backend/src/DCS.Application/Admin/Queries/`: `GetCategoriesQuery`, `GetDepartmentsQuery`, `GetRolesQuery`, `GetWorkflowTemplatesQuery`, `GetUsersQuery` (with search/filter), `GetSystemSettingsQuery`
- [x] T086 [US7] Create `AdminController.cs` in `backend/src/DCS.Api/Controllers/`: all admin endpoints per `contracts/admin.md` (categories, departments, roles, users, workflow templates, system settings); all require `SystemAdministrator` policy
- [x] T087 [US7] Create `HealthController.cs` in `backend/src/DCS.Api/Controllers/`: `GET /health/live` (always 200); `GET /health/ready` (checks DB via `DcsDbContext.Database.CanConnectAsync()` and storage via `IFileStorageProvider` ping); no auth required; per `contracts/admin.md`
- [x] T088 [P] [US7] Create frontend admin section at `frontend/src/app/admin/`: `page.tsx` (admin home), `users/page.tsx` (user-role management), `categories/page.tsx` (category CRUD + workflow template assignment), `settings/page.tsx` (system settings including storage provider toggle)
- [x] T089 [US7] Create frontend MSAL authentication flow: `frontend/src/lib/auth/msalConfig.ts` with Entra ID config; `frontend/src/app/api/auth/[...nextauth]/route.ts`; `frontend/src/middleware.ts` to protect all routes except `/login`; login page at `frontend/src/app/login/page.tsx` with "Sign in with Microsoft" button

**Checkpoint**: All administration operations work without code deployment. First-user bootstrap documented in quickstart.md. Storage provider switch takes effect immediately.

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Deployment readiness, integration testing, and end-to-end validation.

- [x] T090 [P] Create `docker-compose.yml` at repository root with services: `dcs-api` (DCS.Api, port 8080), `dcs-frontend` (Next.js, port 3000), `dcs-db` (postgres:16, port 5432); with environment variable pass-through and health check dependencies
- [x] T091 [P] Create `backend/src/DCS.Api/Dockerfile` (multi-stage: `dotnet publish` → runtime image) and `frontend/Dockerfile` (multi-stage: `npm run build` → `node:20-alpine`)
- [x] T092 [P] Finalize `backend/.env.example` and `frontend/.env.local.example` with all required variables documented; add pre-commit hook or CI check to scan for hardcoded secrets
- [x] T093 Write end-to-end integration test covering the full document lifecycle in `backend/tests/DCS.Integration.Tests/E2E/FullLifecycleTests.cs`: register document → upload file → submit → approve (multi-step, unanimous) → mark effective → verify previous version obsoleted → export audit log → verify all 8+ audit entries present
- [x] T094 [P] Add `PATCH /api/v1/documents/{id}` to `DocumentsController.cs` (metadata update, T034 partial); add `DELETE /api/v1/documents/{id}` (soft delete, 409 guard for Effective state)
- [x] T095 [P] Create `frontend/src/lib/api/` typed API client modules: `documents.ts`, `workflow.ts`, `audit.ts`, `admin.ts` — each exports typed async functions wrapping `fetch` with auth token injection; TanStack Query hooks in `frontend/src/lib/hooks/`
- [x] T096 [P] Add Swagger/OpenAPI documentation via `Swashbuckle.AspNetCore` in `backend/src/DCS.Api/Program.cs`; annotate all controllers with XML doc comments and response type attributes
- [x] T097 [P] Performance validation: seed Testcontainers database with 100,000 document records; execute `GET /api/v1/documents` with filters; assert response time < 2000ms (aligns with SC-002)
- [x] T098 [P] Create `backend/src/DCS.Infrastructure/Persistence/Migrations/` — add migration for `pg_trgm` index if not included in T058; verify `EXPLAIN ANALYZE` on common search queries shows index scan (not seq scan) on 100k rows
- [x] T099 [P] Security hardening: audit all controllers confirm `[Authorize]` present; confirm no storage provider URL exposed directly in any API response; verify `NFR-S-003` (pre-signed URL has 15-min expiry); verify `NFR-S-005` (no secrets in appsettings.json committed to repo)
- [x] T100 Run `quickstart.md` validation checklist end-to-end in a clean environment; update `quickstart.md` if any steps are incorrect; confirm all 10 validation steps pass

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately
- **Foundational (Phase 2)**: Depends on Phase 1 — BLOCKS all user stories
- **US1 (Phase 3)**: Depends on Phase 2 — first story to implement
- **US2 (Phase 4)**: Depends on Phase 2 + Phase 3 (needs document to exist)
- **US3 (Phase 5)**: Depends on Phase 2 — can proceed in parallel with US1/US2
- **US4 (Phase 6)**: Depends on Phase 2 — can proceed in parallel after Phase 2
- **US5 (Phase 7)**: Depends on Phase 2 (AuditBehaviour); richer after US1–US4 complete
- **US6 (Phase 8)**: Depends on US2 (workflow events trigger notifications)
- **US7 (Phase 9)**: Depends on Phase 2; admin auth needed for US1–US6 in real deployment
- **Polish (Phase 10)**: Depends on all user story phases complete

### User Story Dependencies

- **US1 (P1)**: Can start immediately after Phase 2
- **US2 (P2)**: Depends on US1 (needs a document in Draft to submit)
- **US3 (P3)**: Depends on Phase 2 only — authorization layer is independent
- **US4 (P4)**: Depends on Phase 2 only — query layer is independent
- **US5 (P5)**: Depends on Phase 2 (AuditBehaviour); all actions from US1–US4 are retroactively captured
- **US6 (P6)**: Depends on US2 (notifications are triggered by workflow events)
- **US7 (P7)**: Depends on Phase 2 only — admin CRUD is self-contained

### Within Each User Story

- Integration tests MUST be written before implementation tasks that satisfy them
- Domain entities (T010–T012) before command handlers
- Command handlers before controller endpoints
- Backend endpoints before frontend pages
- Story complete and independently testable before moving to next priority

### Parallel Opportunities

- T007–T015: All domain entity + enum creation tasks can run in parallel (different files)
- T031 and T032: S3 and SharePoint providers can be implemented in parallel
- T051–T055: Access control tasks can be implemented in parallel with US1 backend tasks
- T065–T072: Audit trail tasks can run in parallel with US4/US6 work
- T090–T092: Docker and deployment tasks can run in parallel with T093–T100

---

## Parallel Example: Phase 2 Foundation

```bash
# Launch all entity creation tasks together (different files, no dependencies):
Task T007: Create DocumentState enum
Task T008: Create supporting enums
Task T009: Create value objects
Task T010: Create core entities (User, Role, Department, Category, WorkflowTemplate, WorkflowStep)
Task T012: Create AuditLogEntry + Notification entities
Task T013: Create domain exceptions
Task T014: Create repository interfaces
```

---

## Implementation Strategy

### MVP First (User Stories 1 + 2 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL — blocks all)
3. Complete Phase 3: US1 — Document Registration
4. Complete Phase 4: US2 — Approval Workflow
5. **STOP and VALIDATE**: Full workflow cycle (Draft → Effective) works end-to-end
6. Demo to stakeholders — controlled document can be created, approved, and made effective

### Incremental Delivery

1. Setup + Foundational → Environment ready
2. US1 → Can register documents and upload files (MVP slice)
3. US2 → Can run approval workflows (core compliance value)
4. US3 → Access control enforced (ISO 27001 gate)
5. US4 → Search and retrieval operational (day-to-day usability)
6. US5 → Audit trail queryable (compliance reporting)
7. US6 → Dashboard + notifications (operational efficiency)
8. US7 → Administration (self-service configuration)

### Parallel Team Strategy (if ≥ 3 developers)

After Phase 2 is complete:
- **Dev A**: US1 (document registration + file storage)
- **Dev B**: US2 (state machine + workflow engine)
- **Dev C**: US3 (access control) + US4 (search)
- All: US5 (audit) is largely already built via AuditBehaviour — minimal effort
- All: US6 and US7 in final sprint

---

## Notes

- **[P]** tasks use different files and have no blocking internal dependencies — safe to parallelize
- **[USn]** label maps task to a specific user story for traceability and independent delivery
- Each user story phase ends with a **Checkpoint** that defines the independently testable outcome
- Commit after each task or logical group; use feature flags if needed to keep main green
- The `AuditBehaviour` (T021 + T066) automatically captures all mutating commands — individual event handlers (T067) add semantic action codes on top
- Storage provider tests (T031, T032) require real S3/SharePoint credentials; use environment-gated test skip attributes in CI
- `pg_trgm` trigram index (T058) is required before search performance tests (T097) are meaningful
- Avoid: vague tasks, tasks modifying the same file without dependency tracking, cross-story coupling that breaks independent testability
