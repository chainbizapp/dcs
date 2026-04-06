# API Contract: Document Versions & Files

**Base path**: `/api/v1/documents/{documentId}/versions`
**Auth**: Bearer token required on all endpoints.

---

## POST /api/v1/documents/{documentId}/versions

Upload a new file and create a new document version. Uses `multipart/form-data`.

**Required role**: `DocumentOwner` (own documents) | `DocumentController`

**Request**: `Content-Type: multipart/form-data`
| Field | Type | Required | Notes |
|-------|------|----------|-------|
| `file` | binary | YES | The document file |
| `versionType` | string | YES | `'major'` or `'minor'` |
| `changeSummary` | string | NO | Description of changes in this version |

**Version numbering**:
- `major`: increments `version_major`, resets `version_minor` to 0 (e.g., 1.2 → 2.0)
- `minor`: increments `version_minor` (e.g., 1.2 → 1.3)
- First version of a new document is always `1.0`

**Business rule**: Upload is blocked with `409 Conflict` if any version of this document
currently has `state = 'in_review'` (FR-009a: only one version In Review at a time).

**Response `201 Created`**:
```json
{
  "id": "uuid",
  "documentId": "uuid",
  "versionMajor": 2,
  "versionMinor": 0,
  "versionLabel": "2.0",
  "state": "draft",
  "changeSummary": "Restructured sections 3 and 4",
  "file": {
    "id": "uuid",
    "fileName": "policy-v2.pdf",
    "fileSizeBytes": 215040,
    "mimeType": "application/pdf",
    "storageProvider": "s3",
    "uploadedAt": "2026-04-05T12:00:00Z"
  },
  "createdBy": { "id": "uuid", "displayName": "Jane Smith" },
  "createdAt": "2026-04-05T12:00:00Z"
}
```

**Error responses**:
- `400 Bad Request`: missing file, invalid versionType
- `404 Not Found`: document not found or no access
- `409 Conflict`: a version is currently In Review

---

## GET /api/v1/documents/{documentId}/versions

List all versions of a document in descending order (newest first).

**Required role**: Any authenticated user with document access

**Response `200 OK`**:
```json
{
  "items": [
    {
      "id": "uuid",
      "versionMajor": 2,
      "versionMinor": 0,
      "versionLabel": "2.0",
      "state": "effective",
      "changeSummary": "Restructured sections 3 and 4",
      "createdBy": { "id": "uuid", "displayName": "Jane Smith" },
      "createdAt": "2026-03-01T10:00:00Z"
    },
    {
      "id": "uuid",
      "versionMajor": 1,
      "versionMinor": 0,
      "versionLabel": "1.0",
      "state": "obsolete",
      "changeSummary": null,
      "createdBy": { "id": "uuid", "displayName": "John Doe" },
      "createdAt": "2025-11-10T09:00:00Z"
    }
  ],
  "totalCount": 2
}
```

---

## GET /api/v1/documents/{documentId}/versions/{versionId}

Get a specific version's details.

**Required role**: Any authenticated user with document access

**Response `200 OK`**: Single version object (same shape as list item above).

---

## GET /api/v1/documents/{documentId}/versions/{versionId}/download

Initiate a file download for a specific version. Returns a redirect to a short-lived
pre-signed URL. The file is never proxied through the API server.

**Required role**: Any authenticated user with document access (audit log entry written)

**Process**:
1. Authorization check: caller has access to this document and version.
2. Write `AuditLogEntry` with `action_type = 'FILE_DOWNLOADED'`.
3. Generate a 15-minute pre-signed URL from the active storage provider.
4. Return HTTP 302 redirect to the pre-signed URL.

**Response**: `302 Found` with `Location` header pointing to pre-signed URL.

**Error responses**:
- `403 Forbidden`: caller does not have access to this document
- `404 Not Found`: version or file reference not found
- `503 Service Unavailable`: storage provider unreachable (with `Retry-After` header)
