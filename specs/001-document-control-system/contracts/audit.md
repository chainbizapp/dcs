# API Contract: Audit Log & Notifications

---

## Audit Log

**Base path**: `/api/v1/audit`
**Auth**: Bearer token required. Restricted to `SystemAdministrator` and `DocumentController`.

---

### GET /api/v1/audit

Query the audit log with filters. Paginated.

**Required role**: `SystemAdministrator` | `DocumentController`

**Query parameters**:
| Parameter | Type | Description |
|-----------|------|-------------|
| `documentId` | uuid | Filter by resource (document) |
| `actorId` | uuid | Filter by the user who performed the action |
| `actionType` | string | Filter by action type code (e.g., `FILE_DOWNLOADED`) |
| `resourceType` | string | `document`, `version`, `user`, `role`, etc. |
| `from` | datetime | `created_at` range start (ISO 8601) |
| `to` | datetime | `created_at` range end |
| `page` | int | Default 1 |
| `pageSize` | int | Default 50, max 200 |
| `sortDir` | string | `asc` or `desc` (default `desc`) |

**Response `200 OK`**:
```json
{
  "items": [
    {
      "id": "uuid",
      "actor": {
        "id": "uuid",
        "displayName": "Jane Smith"
      },
      "actionType": "FILE_DOWNLOADED",
      "resourceType": "version",
      "resourceId": "uuid",
      "beforeState": null,
      "afterState": null,
      "correlationId": "abc-123",
      "ipAddress": "10.0.0.5",
      "createdAt": "2026-04-05T12:00:00Z"
    }
  ],
  "totalCount": 3842,
  "page": 1,
  "pageSize": 50
}
```

**Known action type codes**:
| Code | Trigger |
|------|---------|
| `DOCUMENT_CREATED` | New document registered |
| `DOCUMENT_METADATA_UPDATED` | Document metadata edited |
| `VERSION_UPLOADED` | New version file uploaded |
| `DOCUMENT_SUBMITTED` | Document submitted for review |
| `DOCUMENT_APPROVED` | Approval action by approver |
| `DOCUMENT_REJECTED` | Rejection action by approver |
| `DOCUMENT_SENT_BACK` | Sent back for revision |
| `DOCUMENT_MARKED_EFFECTIVE` | Marked Effective |
| `DOCUMENT_MARKED_OBSOLETE` | Marked Obsolete |
| `FILE_DOWNLOADED` | File download initiated |
| `USER_ROLE_ASSIGNED` | Role assigned to user |
| `USER_ROLE_REMOVED` | Role removed from user |
| `REVIEW_REMINDER_SENT` | System-generated reminder notification |
| `SYSTEM_SETTING_CHANGED` | Admin changed system setting |

---

### GET /api/v1/audit/export

Export audit log entries as a downloadable file.

**Required role**: `SystemAdministrator` | `DocumentController`

**Query parameters**: same as `GET /api/v1/audit` (minus pagination), plus:
| Parameter | Type | Description |
|-----------|------|-------------|
| `format` | string | `csv` or `pdf` (default `csv`) |

**Response**: `200 OK` with `Content-Disposition: attachment; filename="audit-export-{date}.csv"`
and appropriate `Content-Type`. Response is streamed for large result sets.

---

## Notifications

**Base path**: `/api/v1/notifications`
**Auth**: Bearer token required. Users access only their own notifications.

---

### GET /api/v1/notifications

Get the authenticated user's notification inbox.

**Query parameters**:
| Parameter | Type | Description |
|-----------|------|-------------|
| `unreadOnly` | bool | Default `false` |
| `page` | int | Default 1 |
| `pageSize` | int | Default 20 |

**Response `200 OK`**:
```json
{
  "items": [
    {
      "id": "uuid",
      "eventType": "DOCUMENT_REJECTED",
      "title": "Document Rejected: POL-2026-001",
      "message": "Your document 'Information Security Policy' was rejected. Reason: Section 4.2 does not meet requirements.",
      "documentId": "uuid",
      "isRead": false,
      "createdAt": "2026-04-05T11:00:00Z"
    }
  ],
  "totalCount": 5,
  "unreadCount": 2
}
```

---

### PATCH /api/v1/notifications/{id}/read

Mark a notification as read.

**Response `204 No Content`**

---

### PATCH /api/v1/notifications/read-all

Mark all of the authenticated user's notifications as read.

**Response `204 No Content`**

---

### DELETE /api/v1/notifications/{id}

Dismiss (soft-delete) a notification.

**Response `204 No Content`**
