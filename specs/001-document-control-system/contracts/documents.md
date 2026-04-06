# API Contract: Documents

**Base path**: `/api/v1/documents`
**Auth**: Bearer token (Entra ID JWT) required on all endpoints.
**Pagination**: All list endpoints accept `?page=1&pageSize=25` (max pageSize: 100).

---

## POST /api/v1/documents

Create a new document record in Draft state.

**Required role**: `DocumentOwner` or `DocumentController`

**Request body**:
```json
{
  "documentCode": "POL-2026-001",
  "title": "Information Security Policy",
  "categoryId": "uuid",
  "departmentId": "uuid | null",
  "confidentialityLevel": "internal",
  "effectiveDate": "2026-06-01",
  "reviewDueDate": "2027-06-01",
  "retentionMonths": 84,
  "tags": ["policy", "security", "iso27001"]
}
```

**Validation**:
- `documentCode`: required, 1–100 chars, alphanumeric + hyphens, unique
- `title`: required, 1–500 chars
- `categoryId`: required, must exist
- `confidentialityLevel`: required, enum: `public | internal | confidential | restricted`

**Response `201 Created`**:
```json
{
  "id": "uuid",
  "documentCode": "POL-2026-001",
  "title": "Information Security Policy",
  "state": "draft",
  "version": null,
  "categoryId": "uuid",
  "categoryName": "Policy",
  "departmentId": "uuid",
  "departmentName": "IT",
  "confidentialityLevel": "internal",
  "owner": { "id": "uuid", "displayName": "Jane Smith" },
  "effectiveDate": "2026-06-01",
  "reviewDueDate": "2027-06-01",
  "retentionExpiresAt": "2033-06-01",
  "tags": ["policy", "security", "iso27001"],
  "createdAt": "2026-04-05T12:00:00Z",
  "updatedAt": "2026-04-05T12:00:00Z"
}
```

**Error responses**:
- `400 Bad Request`: validation failure (body: `{ "errors": { "field": ["message"] } }`)
- `409 Conflict`: document code already exists

---

## GET /api/v1/documents

List documents with filtering and pagination.

**Required role**: Any authenticated user (results filtered to caller's access rights)

**Query parameters**:
| Parameter | Type | Description |
|-----------|------|-------------|
| `q` | string | Full-text search on title and document code |
| `state` | string | Filter by state enum value |
| `categoryId` | uuid | Filter by category |
| `departmentId` | uuid | Filter by department |
| `ownerId` | uuid | Filter by owner user |
| `confidentialityLevel` | string | Filter by level |
| `effectiveDateFrom` | date | Effective date range start (ISO 8601) |
| `effectiveDateTo` | date | Effective date range end |
| `reviewDueDateFrom` | date | Review due date range start |
| `reviewDueDateTo` | date | Review due date range end |
| `storageProvider` | string | `s3` or `sharepoint` |
| `page` | int | Default 1 |
| `pageSize` | int | Default 25, max 100 |
| `sortBy` | string | `createdAt`, `updatedAt`, `title`, `documentCode`, `reviewDueDate` |
| `sortDir` | string | `asc` or `desc` (default `desc`) |

**Response `200 OK`**:
```json
{
  "items": [
    {
      "id": "uuid",
      "documentCode": "POL-2026-001",
      "title": "Information Security Policy",
      "state": "effective",
      "version": "2.0",
      "categoryName": "Policy",
      "departmentName": "IT",
      "confidentialityLevel": "internal",
      "owner": { "id": "uuid", "displayName": "Jane Smith" },
      "reviewDueDate": "2027-06-01",
      "updatedAt": "2026-04-05T12:00:00Z"
    }
  ],
  "totalCount": 1423,
  "page": 1,
  "pageSize": 25
}
```

---

## GET /api/v1/documents/{id}

Get full document detail including current version info.

**Required role**: Any authenticated user (access check applied)

**Response `200 OK`**: Full document object (same shape as POST response) plus:
```json
{
  ...
  "activeVersion": {
    "id": "uuid",
    "versionMajor": 2,
    "versionMinor": 0,
    "state": "effective",
    "changeSummary": "Updated scope section",
    "createdBy": { "id": "uuid", "displayName": "Jane Smith" },
    "createdAt": "2026-03-01T10:00:00Z",
    "file": {
      "id": "uuid",
      "fileName": "information-security-policy-v2.pdf",
      "fileSizeBytes": 204800,
      "mimeType": "application/pdf",
      "uploadedAt": "2026-03-01T10:00:00Z"
    }
  }
}
```

**Error responses**:
- `404 Not Found`: document does not exist or caller has no access

---

## PATCH /api/v1/documents/{id}

Update document metadata. Only allowed on Draft documents (or by Document Controller for Effective metadata edits that do not require re-approval).

**Required role**: `DocumentOwner` (own documents, Draft only) | `DocumentController` | `SystemAdministrator`

**Request body** (all fields optional — partial update):
```json
{
  "title": "Updated Title",
  "departmentId": "uuid",
  "confidentialityLevel": "confidential",
  "effectiveDate": "2026-07-01",
  "reviewDueDate": "2027-07-01",
  "tags": ["policy", "security"]
}
```

**Response `200 OK`**: Updated document object.

**Error responses**:
- `403 Forbidden`: caller does not own the document or lacks the required role
- `422 Unprocessable Entity`: metadata edit attempted on a non-Draft document by DocumentOwner

---

## DELETE /api/v1/documents/{id}

Soft-delete a document. Not permitted if document is in `effective` state (requires Obsolete flow first).

**Required role**: `DocumentController` | `SystemAdministrator`

**Response `204 No Content`**

**Error responses**:
- `409 Conflict`: document is in Effective state — must be marked Obsolete first
