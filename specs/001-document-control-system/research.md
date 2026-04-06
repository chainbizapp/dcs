# Research: Document Control System

**Feature**: 001-document-control-system
**Date**: 2026-04-05
**Status**: Complete — all NEEDS CLARIFICATION items resolved

---

## 1. CQRS Pattern with MediatR in .NET

**Decision**: Use MediatR 12 with the CQRS pattern. Commands mutate state; Queries return data.
Each use case is a `IRequest<T>` handler. Pipeline behaviours handle cross-cutting concerns
(validation, authorization, audit).

**Rationale**: CQRS provides a clean separation between read and write paths, which maps directly
onto the Clean Architecture Application layer. It enables independent optimisation of query models
(e.g., lightweight read DTOs with projections) without affecting command handlers. MediatR is the
idiomatic .NET choice, widely used in enterprise applications.

**Alternatives considered**:
- Service classes per domain area: rejected — leads to bloated service classes and obscures
  which operations are reads vs. writes.
- CQRS with event sourcing: rejected — event sourcing adds significant complexity and is not
  required for this system's audit requirements, which are satisfied by explicit `AuditLogEntry`
  records.

**Key pipeline behaviours**:
```
Request → ValidationBehaviour (FluentValidation) → AuthorizationBehaviour → AuditBehaviour → Handler
```

---

## 2. EF Core 8 with PostgreSQL

**Decision**: EF Core 8 with Npgsql provider. Code-first migrations. Each entity has a dedicated
`IEntityTypeConfiguration<T>` configuration class. `DcsDbContext` inherits `DbContext`.

**Rationale**: EF Core provides a strongly-typed ORM with migration support. Npgsql is the
mature PostgreSQL driver with EF Core integration. Code-first migrations keep schema as code and
enable reversible, additive changes as required by the constitution.

**Key patterns**:
- **Soft delete**: Global query filter on `deleted_at IS NULL` on all soft-deletable entities.
  Override `SaveChangesAsync` to set `deleted_at` and `deleted_by` instead of executing DELETE.
- **Audit log**: `AuditLogEntry` is append-only. The `AuditLogRepository` exposes only `Add` and
  `Query` methods — no `Update` or `Delete`.
- **Pagination**: All list queries use `Skip`/`Take` with a total count projection. The
  `PaginatedResult<T>` wrapper includes `Items`, `TotalCount`, `Page`, `PageSize`.
- **Optimistic concurrency**: Documents and WorkflowInstances use a `xmin` system column for
  PostgreSQL native optimistic concurrency (prevents lost update on concurrent state transitions).

**Indexes** (see data-model.md for full index list):
- `documents`: composite on `(state, department_id, category_id, deleted_at)` for list filters
- `documents`: unique on `document_code` (partial: `WHERE deleted_at IS NULL`)
- `audit_log_entries`: composite on `(resource_id, created_at DESC)` for document audit history
- `notifications`: on `(recipient_id, is_read, created_at DESC)` for notification inbox

---

## 3. Microsoft Entra ID Integration (Microsoft.Identity.Web)

**Decision**: Use `Microsoft.Identity.Web` NuGet package for JWT bearer token validation in the
API. Configure with `AddMicrosoftIdentityWebApiAuthentication`. Support both organizational
(`https://login.microsoftonline.com/{tenant}`) and personal Microsoft accounts (multi-tenant
+ consumers endpoint).

**Rationale**: `Microsoft.Identity.Web` is Microsoft's official library for protecting .NET APIs
with Entra ID. It handles token validation, audience checks, and multi-tenant configuration.

**Configuration**:
```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "common",
    "ClientId": "<app-registration-client-id>",
    "Audience": "api://<client-id>"
  }
}
```

**User provisioning flow** (`UserProvisioningMiddleware`):
1. Middleware runs after authentication on every authenticated request.
2. Extracts `sub` (subject) claim from the validated JWT.
3. Queries `users` table by `entra_subject`.
4. If no record: INSERT new `User` with `account_type` derived from `tid` claim
   (`9188040d-6c67-4c5b-b112-36a304b66dad` = personal account).
5. User is cached in `ICurrentUserService` for the request lifetime (scoped DI).
6. Role permissions are loaded from `user_roles` join and attached to the `ICurrentUserService`.

**Frontend (MSAL Browser + NextAuth)**:
- Use `@azure/msal-browser` with Next.js. Wrap app in `MsalProvider`.
- Acquire token silently on API calls; fall back to interactive login popup.
- The Next.js `middleware.ts` protects all routes except `/login` — redirects unauthenticated
  requests to the Entra ID sign-in page.

---

## 4. File Storage Provider Abstraction

**Decision**: Define `IFileStorageProvider` in the Application layer. Register the active provider
via `StorageProviderFactory` that reads `SystemSettings` from the database to select the
implementation. The factory is registered as a scoped service.

**Interface** (canonical definition — see contracts/):
```csharp
public interface IFileStorageProvider
{
    Task<FileUploadResult> UploadAsync(UploadFileRequest request, CancellationToken ct);
    Task<Stream> DownloadAsync(string objectKey, CancellationToken ct);
    Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken ct);
    Task DeleteAsync(string objectKey, CancellationToken ct);
    Task MoveToArchiveAsync(string objectKey, string archivePath, CancellationToken ct);
}
```

**S3 implementation** (`S3FileStorageProvider`):
- Uses `AWSSDK.S3` (`IAmazonS3` injected).
- `UploadAsync`: `PutObjectRequest` with server-side encryption (AES-256).
- `GetPresignedUrlAsync`: `GetPreSignedUrlRequest` with 15-minute expiry.
- Object key pattern: `documents/{document_id}/{version_id}/{filename}`.
- Bucket configured via `StorageSettings:S3:BucketName`.

**SharePoint implementation** (`SharePointFileStorageProvider`):
- Uses `PnP.Framework` or `Microsoft.Graph` SDK.
- `UploadAsync`: Upload to configured document library folder.
- `GetPresignedUrlAsync`: Generate a time-limited sharing link via Graph API.
- Object key pattern: relative URL path within the SharePoint site.
- Configured via `StorageSettings:SharePoint:SiteUrl` and `StorageSettings:SharePoint:LibraryName`.

**Provider switching**: An Administrator changes the active provider via `PUT /api/v1/admin/settings`.
The factory re-reads the setting on each request (or via a short-lived cache). Historical
`FileReference` records retain their original `storage_provider` enum value and are always
resolved through the correct provider.

---

## 5. Document State Machine

**Decision**: Hand-rolled state machine in the Domain layer using a dictionary-keyed transition
table. No external state machine library. The `DocumentStateMachine` class is a pure domain
service with no infrastructure dependencies.

**Rationale**: The state transitions are well-defined and finite. An external library (e.g.,
Stateless, MassTransit Saga) adds unnecessary complexity. A hand-rolled table is transparent,
testable, and owned by the Domain layer.

**Valid transitions**:
```
Draft          → InReview      (action: SubmitForReview,  role: DocumentOwner | DocumentController)
InReview       → Draft         (action: SendBackForRevision, role: Reviewer | Approver)
InReview       → Approved      (action: Approve,          role: Approver — after all step instances pass)
InReview       → Rejected      (action: Reject,           role: Approver — mandatory reason required)
Rejected       → Draft         (automatic — rejection is a terminal transient state)
Approved       → Effective     (action: MarkEffective,    role: Approver)
Effective      → Obsolete      (action: MarkObsolete,     role: Approver — mandatory reason required)
Obsolete       → Archived      (action: Archive,          role: Administrator — future MVP+)
```

**Concurrent version guard**: Before accepting `SubmitForReview`, the state machine checks that no
other version of the same `document_id` has `state = InReview`. If one exists, a
`VersionInReviewException` is thrown (HTTP 409 at the API layer).

**Domain events**: Each successful transition fires a domain event (e.g., `DocumentApprovedEvent`).
MediatR `INotificationHandler` implementations in the Application layer handle these events to:
- Write the `AuditLogEntry`
- Create `Notification` records for relevant users
- Trigger background jobs (e.g., review reminders)

---

## 6. Approval Workflow Engine

**Decision**: Workflow state is tracked via `WorkflowInstance` and `WorkflowStepInstance` records.
Each `WorkflowStep` in the template defines the `required_role_id` and `quorum_type` (Unanimous
= default, AnyOne = configurable). The engine advances the workflow by evaluating step completion.

**Step completion logic** (Application layer, `WorkflowStepEvaluator`):
- `Unanimous`: step is complete when all users with the required role have submitted an
  `ApprovalRecord` with `action = Approved`. Any `Rejected` record short-circuits to rejection.
- `AnyOne`: step is complete when the first `Approved` record is recorded. First `Rejected`
  record similarly short-circuits.

**Multi-step advancement**:
1. Approver submits approval → `ApprovalRecord` written.
2. `WorkflowStepEvaluator` checks current step completion.
3. If complete: advance `WorkflowInstance.current_step` to next step.
4. If last step complete: fire `DocumentApprovedEvent` → document state → `Approved`.
5. If any step rejected: fire `DocumentRejectedEvent` → document state → `Rejected` → `Draft`.

**Default fallback**: If a document's category has no workflow template configured, a system default
single-step template (requiring the Approver role, unanimous) is applied automatically.

---

## 7. Structured Logging & Observability

**Decision**: Serilog with `WriteTo.Console(formatter: new JsonFormatter())` as the minimum sink.
Additional sinks (Seq, Application Insights) are pluggable via configuration. W3C TraceContext
is propagated via `ActivitySource`.

**Correlation ID**: `CorrelationIdMiddleware` reads `X-Correlation-ID` request header or generates
a new GUID. Sets it on the `Activity` baggage and enriches all log entries via
`LogContext.PushProperty("CorrelationId", ...)`.

**Log enrichment per request**:
```json
{
  "Timestamp": "2026-04-05T12:00:00Z",
  "Level": "Information",
  "EventCode": "DOC_SUBMITTED",
  "CorrelationId": "abc-123",
  "UserId": "user-guid",
  "DocumentId": "doc-guid",
  "Message": "Document submitted for review"
}
```

**Audit log vs. application log separation**: Application logs go to Serilog sinks (console,
file, APM). Audit log entries go to the `audit_log_entries` PostgreSQL table exclusively. The
`AuditBehaviour` MediatR pipeline behaviour writes audit entries for all mutating commands.
The two systems are independent — the audit trail is queryable by users; application logs are
for operators.

**Health checks**: `DCS.Api` registers `/health/live` (always 200 if process running) and
`/health/ready` (checks: DB connectivity, storage provider connectivity). Implemented via
`Microsoft.Extensions.Diagnostics.HealthChecks`.

---

## 8. Next.js Frontend Architecture

**Decision**: Next.js 14 App Router. Server Components for data-heavy read views (document list,
audit log). Client Components for interactive forms (upload, approval actions). TanStack Query v5
for client-side cache management. Zustand for lightweight UI state (filter panel, notification
badge count).

**Authentication**: `@azure/msal-browser` via `MsalProvider`. The Next.js `middleware.ts` checks
for a valid session cookie and redirects unauthenticated users. API calls from server components
use the session token from `getServerSession`. Client components use `useMsal` to acquire tokens
silently.

**API client pattern**: A typed fetch client in `src/lib/api/` wraps all backend endpoints.
Each file exports typed functions (e.g., `getDocuments(params): Promise<PaginatedResult<Document>>`).
TanStack Query hooks consume these functions. This pattern keeps query keys, cache invalidation,
and error handling co-located with the data domain.

**Key page decisions**:
- Document list: Server Component with search params from URL → initial SSR render → client
  hydration for filter changes.
- Document detail: Server Component for metadata; Client Component `ApprovalPanel` for workflow
  actions.
- File download: Client redirects to `GET /api/v1/documents/{id}/versions/{vid}/download` which
  returns a short-lived pre-signed URL redirect. File never passes through the Next.js server.

---

## 9. Background Jobs — Review Reminders

**Decision**: Use `IHostedService` / `BackgroundService` in .NET for the daily review reminder
check. No external job scheduler (e.g., Hangfire) required for MVP — a daily in-process timer
is sufficient.

**ReviewReminderJob** (runs daily at 08:00 UTC):
1. Query `document_versions` where `state = Effective` and `review_due_date` between today and
   today + 14 days and `deleted_at IS NULL`.
2. For each result: create `Notification` records for the document owner and assigned reviewers.
3. Write an `AuditLogEntry` with `action = ReviewReminderSent`.

**Future**: Replace with Hangfire or a message queue (RabbitMQ/Azure Service Bus) when email
notifications are added.

---

## 10. Deployment Model

**Decision**: Docker Compose for local development and on-premise deployment. Single-node MVP.
The `DCS.Api` runs as a Linux container. PostgreSQL runs as a container (or external managed
instance). No Kubernetes required for MVP.

**Container layout**:
```
dcs-api       → DCS.Api (.NET 8, port 8080)
dcs-frontend  → Next.js (Node 20, port 3000)
dcs-db        → PostgreSQL 16 (port 5432)
```

**Secrets management**: All sensitive values (DB connection string, Entra ID client secret,
S3 credentials, SharePoint credentials) are injected via environment variables. A `.env.example`
file documents required variables. In production, these are managed by the organization's secrets
manager (e.g., HashiCorp Vault, Azure Key Vault, or OS-level env injection).

**Reverse proxy**: Nginx or a corporate reverse proxy sits in front of both services for TLS
termination and routing. `/api/*` → `dcs-api:8080`; `/*` → `dcs-frontend:3000`.
