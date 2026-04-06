# Implementation Plan: Document Control System

**Branch**: `001-document-control-system` | **Date**: 2026-04-05 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-document-control-system/spec.md`

## Summary

Build an enterprise-grade Document Control System (DCS) supporting ISO 27001-aligned document
lifecycle management. The system provides document registration, major/minor versioning, a
configurable multi-step approval workflow, role-based access control, an immutable audit trail,
and pluggable file storage (AWS S3 / Microsoft SharePoint). Authentication is delegated to
Microsoft Entra ID; authorization is enforced internally via PostgreSQL-backed RBAC.

**Technical approach**: Clean Architecture .NET 8 Web API (CQRS/MediatR) + Next.js 14 App Router
frontend + PostgreSQL (EF Core) + pluggable `IFileStorageProvider`. A hand-rolled state machine
in the Domain layer governs document lifecycle transitions. Serilog provides structured JSON
logging with W3C TraceContext propagation.

## Technical Context

**Language/Version**: Backend — C# / .NET 8; Frontend — TypeScript / Node 20+
**Primary Dependencies**: MediatR 12, EF Core 8, Microsoft.Identity.Web 2.x, AWSSDK.S3,
PnP.Framework (SharePoint), Serilog, FluentValidation, Next.js 14, TanStack Query v5, MSAL Browser
**Storage**: PostgreSQL 16 (primary); AWS S3 or Microsoft SharePoint (file storage)
**Testing**: xUnit (unit + integration), Testcontainers (PostgreSQL), Jest + Testing Library
**Target Platform**: Linux container (Docker) or Windows Server (IIS/Kestrel); on-prem or private cloud
**Project Type**: Web service (REST API) + web application (Next.js)
**Performance Goals**: Search/list endpoints < 2s p95 at 100k documents; file I/O non-blocking
**Constraints**: Stateless API; paginated queries; on-prem deployable; Entra ID required at runtime
**Scale/Scope**: 200 concurrent users; 100,000 documents; 2-year minimum audit log retention

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Status | Evidence |
|-----------|--------|---------|
| I. Clean Architecture | ✅ PASS | Four distinct .NET projects (Domain, Application, Infrastructure, Api). Domain has zero external deps. Application references only Domain interfaces. |
| II. Security & ISO 27001 | ✅ PASS | Entra ID for authn; internal RBAC for authz; every critical action writes an immutable audit record; all file access proxied through API authorization check. |
| III. Data Integrity & Versioning | ✅ PASS | Immutable version records; soft delete on all critical tables (`deleted_at`/`deleted_by`); full before/after audit deltas. |
| IV. Document Lifecycle & Workflow | ✅ PASS | `DocumentStateMachine` in Domain layer; configurable `WorkflowTemplate` per category; all transitions fire domain events logged to audit. |
| V. Extensibility & Pluggability | ✅ PASS | `IFileStorageProvider` interface; `S3FileStorageProvider` and `SharePointFileStorageProvider` swapped via configuration; no concrete provider reference outside Infrastructure. |
| VI. Performance & Scalability | ✅ PASS | Stateless API; paginated list endpoints; covering indexes on common search columns; file I/O decoupled from metadata path. |
| VII. Observability & Auditability | ✅ PASS | Serilog structured JSON; correlation ID middleware; W3C TraceContext; `/health/live` and `/health/ready`; queryable audit log API. |

**Complexity Tracking**: No constitution violations requiring justification.

## Project Structure

### Documentation (this feature)

```text
specs/001-document-control-system/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/
│   ├── documents.md
│   ├── versions.md
│   ├── workflow.md
│   ├── audit.md
│   └── admin.md
└── tasks.md             # Phase 2 output (/speckit-tasks command)
```

### Source Code (repository root)

```text
backend/
├── DCS.sln
├── src/
│   ├── DCS.Domain/                      # Entities, value objects, domain events, interfaces
│   │   ├── Entities/
│   │   │   ├── Document.cs
│   │   │   ├── DocumentVersion.cs
│   │   │   ├── FileReference.cs
│   │   │   ├── WorkflowTemplate.cs
│   │   │   ├── WorkflowStep.cs
│   │   │   ├── WorkflowInstance.cs
│   │   │   ├── WorkflowStepInstance.cs
│   │   │   ├── ApprovalRecord.cs
│   │   │   ├── AuditLogEntry.cs
│   │   │   ├── User.cs
│   │   │   ├── Role.cs
│   │   │   ├── Department.cs
│   │   │   ├── DocumentCategory.cs
│   │   │   └── Notification.cs
│   │   ├── ValueObjects/
│   │   │   ├── DocumentCode.cs
│   │   │   ├── VersionNumber.cs
│   │   │   └── ConfidentialityLevel.cs
│   │   ├── Enums/
│   │   │   ├── DocumentState.cs
│   │   │   ├── VersionState.cs
│   │   │   ├── WorkflowAction.cs
│   │   │   ├── QuorumType.cs
│   │   │   ├── StorageProvider.cs
│   │   │   └── AccountType.cs
│   │   ├── Events/
│   │   │   ├── DocumentCreatedEvent.cs
│   │   │   ├── VersionUploadedEvent.cs
│   │   │   ├── DocumentSubmittedEvent.cs
│   │   │   ├── DocumentApprovedEvent.cs
│   │   │   ├── DocumentRejectedEvent.cs
│   │   │   ├── DocumentMarkedEffectiveEvent.cs
│   │   │   └── DocumentObsoletedEvent.cs
│   │   ├── Interfaces/
│   │   │   ├── Repositories/
│   │   │   │   ├── IDocumentRepository.cs
│   │   │   │   ├── IDocumentVersionRepository.cs
│   │   │   │   ├── IWorkflowRepository.cs
│   │   │   │   ├── IAuditLogRepository.cs
│   │   │   │   ├── IUserRepository.cs
│   │   │   │   └── INotificationRepository.cs
│   │   │   └── Services/
│   │   │       └── IDocumentStateMachine.cs
│   │   └── Exceptions/
│   │       ├── DomainException.cs
│   │       ├── VersionInReviewException.cs
│   │       └── InvalidStateTransitionException.cs
│   │
│   ├── DCS.Application/                 # Use cases, CQRS handlers, DTOs, app interfaces
│   │   ├── Common/
│   │   │   ├── Behaviours/
│   │   │   │   ├── ValidationBehaviour.cs
│   │   │   │   ├── AuditBehaviour.cs
│   │   │   │   └── AuthorizationBehaviour.cs
│   │   │   ├── Interfaces/
│   │   │   │   ├── IFileStorageProvider.cs
│   │   │   │   ├── ICurrentUserService.cs
│   │   │   │   ├── INotificationService.cs
│   │   │   │   └── IBackgroundJobService.cs
│   │   │   └── Models/
│   │   │       ├── PaginatedResult.cs
│   │   │       └── FileUploadResult.cs
│   │   ├── Documents/
│   │   │   ├── Commands/
│   │   │   │   ├── CreateDocument/
│   │   │   │   ├── UploadVersion/
│   │   │   │   ├── SubmitForReview/
│   │   │   │   ├── ApproveDocument/
│   │   │   │   ├── RejectDocument/
│   │   │   │   ├── MarkEffective/
│   │   │   │   ├── MarkObsolete/
│   │   │   │   └── UpdateDocumentMetadata/
│   │   │   └── Queries/
│   │   │       ├── GetDocuments/
│   │   │       ├── GetDocumentById/
│   │   │       ├── GetDocumentVersions/
│   │   │       └── DownloadFile/
│   │   ├── Audit/
│   │   │   └── Queries/
│   │   │       ├── GetAuditLog/
│   │   │       └── ExportAuditLog/
│   │   ├── Notifications/
│   │   │   └── Queries/
│   │   │       └── GetMyNotifications/
│   │   └── Admin/
│   │       └── Commands/
│   │           ├── ManageCategories/
│   │           ├── ManageDepartments/
│   │           ├── ManageRoles/
│   │           ├── AssignUserRole/
│   │           └── ConfigureStorageProvider/
│   │
│   ├── DCS.Infrastructure/              # EF Core, storage providers, identity, notifications
│   │   ├── Persistence/
│   │   │   ├── DcsDbContext.cs
│   │   │   ├── Configurations/          # EF IEntityTypeConfiguration per entity
│   │   │   ├── Repositories/            # Concrete implementations of domain interfaces
│   │   │   └── Migrations/
│   │   ├── Storage/
│   │   │   ├── S3FileStorageProvider.cs
│   │   │   └── SharePointFileStorageProvider.cs
│   │   ├── Identity/
│   │   │   └── EntraIdCurrentUserService.cs
│   │   ├── Notifications/
│   │   │   └── InAppNotificationService.cs
│   │   ├── BackgroundJobs/
│   │   │   └── ReviewReminderJob.cs
│   │   └── DependencyInjection.cs
│   │
│   └── DCS.Api/                         # Controllers, middleware, auth config, DI root
│       ├── Controllers/
│       │   ├── DocumentsController.cs
│       │   ├── VersionsController.cs
│       │   ├── WorkflowController.cs
│       │   ├── AuditController.cs
│       │   ├── NotificationsController.cs
│       │   ├── AdminController.cs
│       │   └── HealthController.cs
│       ├── Middleware/
│       │   ├── CorrelationIdMiddleware.cs
│       │   ├── GlobalExceptionMiddleware.cs
│       │   └── UserProvisioningMiddleware.cs
│       ├── Filters/
│       │   └── AuthorizationFilter.cs
│       └── Program.cs
│
└── tests/
    ├── DCS.Domain.Tests/
    ├── DCS.Application.Tests/
    └── DCS.Integration.Tests/           # Testcontainers PostgreSQL

frontend/
├── package.json
├── next.config.ts
├── src/
│   ├── app/                             # Next.js App Router pages
│   │   ├── layout.tsx
│   │   ├── page.tsx                     # Dashboard
│   │   ├── documents/
│   │   │   ├── page.tsx                 # Document list
│   │   │   ├── new/page.tsx             # Create document
│   │   │   └── [id]/
│   │   │       ├── page.tsx             # Document detail
│   │   │       ├── versions/page.tsx    # Version history
│   │   │       └── workflow/page.tsx    # Approval screen
│   │   ├── audit/page.tsx
│   │   ├── admin/
│   │   │   ├── page.tsx
│   │   │   ├── users/page.tsx
│   │   │   ├── categories/page.tsx
│   │   │   └── settings/page.tsx
│   │   └── api/
│   │       └── auth/[...nextauth]/route.ts
│   ├── components/
│   │   ├── documents/
│   │   │   ├── DocumentList.tsx
│   │   │   ├── DocumentDetail.tsx
│   │   │   ├── DocumentForm.tsx
│   │   │   └── VersionUploadForm.tsx
│   │   ├── workflow/
│   │   │   ├── ApprovalPanel.tsx
│   │   │   ├── WorkflowTimeline.tsx
│   │   │   └── ApprovalActions.tsx
│   │   ├── dashboard/
│   │   │   ├── PendingApprovalsWidget.tsx
│   │   │   ├── ReviewDueWidget.tsx
│   │   │   └── RecentDocumentsWidget.tsx
│   │   ├── audit/
│   │   │   └── AuditLogTable.tsx
│   │   └── shared/
│   │       ├── Pagination.tsx
│   │       ├── SearchBar.tsx
│   │       ├── FilterPanel.tsx
│   │       └── NotificationBell.tsx
│   ├── lib/
│   │   ├── api/                         # Typed API client (fetch wrappers)
│   │   │   ├── documents.ts
│   │   │   ├── workflow.ts
│   │   │   ├── audit.ts
│   │   │   └── admin.ts
│   │   ├── auth/
│   │   │   └── msalConfig.ts
│   │   └── hooks/                       # TanStack Query hooks per domain
│   ├── types/
│   │   └── api.ts                       # Generated or hand-authored API types
│   └── middleware.ts                    # Next.js middleware for auth protection
└── tests/
```

**Structure Decision**: Web application layout (backend + frontend). Backend is a .NET solution
with four projects enforcing Clean Architecture boundaries. Frontend is a Next.js 14 App Router
application. No monorepo tooling required for MVP; both live in the same git repo under `backend/`
and `frontend/` directories.
