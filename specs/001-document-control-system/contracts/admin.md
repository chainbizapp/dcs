# API Contract: Administration & Dashboard

---

## Dashboard

**Base path**: `/api/v1/dashboard`

---

### GET /api/v1/dashboard

Returns role-scoped dashboard summary data for the authenticated user.

**Required role**: Any authenticated user

**Response `200 OK`**:
```json
{
  "pendingApprovals": {
    "count": 3,
    "items": [
      {
        "documentId": "uuid",
        "documentCode": "POL-2026-001",
        "title": "Information Security Policy",
        "versionLabel": "2.0",
        "submittedAt": "2026-04-04T08:00:00Z",
        "submittedBy": { "id": "uuid", "displayName": "Jane Smith" }
      }
    ]
  },
  "reviewsDueSoon": {
    "count": 7,
    "items": [
      {
        "documentId": "uuid",
        "documentCode": "SOP-2024-012",
        "title": "Backup Procedure",
        "reviewDueDate": "2026-04-18"
      }
    ]
  },
  "recentlyUpdated": {
    "count": 5,
    "items": [...]
  },
  "expiringRetention": {
    "count": 2,
    "items": [...]
  }
}
```

**Note**: `pendingApprovals` is populated only for users with the `Approver` role.
All sections are filtered by the caller's access rights.

---

## Administration

**Base path**: `/api/v1/admin`
**Required role**: `SystemAdministrator` on all endpoints below unless noted.

---

### Categories

#### GET /api/v1/admin/categories
List all document categories (paginated).

#### POST /api/v1/admin/categories
Create a category.
```json
{ "name": "Policy", "description": "...", "workflowTemplateId": "uuid|null", "retentionMonths": 84 }
```

#### PATCH /api/v1/admin/categories/{id}
Update a category (partial update).

#### DELETE /api/v1/admin/categories/{id}
Soft-delete. Error `409` if active documents reference this category.

---

### Departments

#### GET /api/v1/admin/departments
#### POST /api/v1/admin/departments
```json
{ "name": "Information Technology", "description": "..." }
```
#### PATCH /api/v1/admin/departments/{id}
#### DELETE /api/v1/admin/departments/{id}

---

### Roles

#### GET /api/v1/admin/roles
List all roles including permissions.

#### POST /api/v1/admin/roles
Create a custom role (system roles are immutable).
```json
{
  "name": "ComplianceAuditor",
  "description": "Read-only access to audit logs",
  "permissions": ["document:read", "audit:read", "audit:export"]
}
```

#### PATCH /api/v1/admin/roles/{id}
Update a non-system role.

#### DELETE /api/v1/admin/roles/{id}
Soft-delete non-system roles. Error `409` if users currently hold this role.

---

### User Role Assignment

#### GET /api/v1/admin/users
List all provisioned users with their roles.

**Query**: `?q=` (search by name/email), `?roleId=`, `?departmentId=`, `page`, `pageSize`

#### POST /api/v1/admin/users/{userId}/roles
Assign a role to a user.
```json
{ "roleId": "uuid" }
```

#### DELETE /api/v1/admin/users/{userId}/roles/{roleId}
Remove a role from a user.

#### PATCH /api/v1/admin/users/{userId}
Update user's department assignment or `is_active` status.
```json
{ "departmentId": "uuid", "isActive": true }
```

---

### Workflow Templates

#### GET /api/v1/admin/workflow-templates
#### POST /api/v1/admin/workflow-templates
```json
{
  "name": "Standard Policy Approval",
  "description": "2-step: legal review then executive approval",
  "steps": [
    { "stepOrder": 1, "name": "Legal Review", "requiredRoleId": "uuid", "quorumType": "unanimous" },
    { "stepOrder": 2, "name": "Executive Approval", "requiredRoleId": "uuid", "quorumType": "any_one" }
  ]
}
```
#### PATCH /api/v1/admin/workflow-templates/{id}
#### DELETE /api/v1/admin/workflow-templates/{id}
Error `409` if active categories reference this template.

---

### System Settings

#### GET /api/v1/admin/settings
List all system settings.

**Response**:
```json
[
  { "key": "storage.active_provider", "value": "s3", "description": "Active file storage provider" },
  { "key": "audit.retention_months", "value": "24", "description": "Minimum 24" },
  { "key": "notifications.reminder_days", "value": "14", "description": "Days before review due date to send reminder" }
]
```

#### PUT /api/v1/admin/settings/{key}
Update a setting value. Validated against known keys and value constraints.
```json
{ "value": "sharepoint" }
```

**Validation rules**:
- `storage.active_provider`: must be `s3` or `sharepoint`
- `audit.retention_months`: must be integer ≥ 24
- `notifications.reminder_days`: must be integer 1–365

**Note**: Changing `storage.active_provider` takes effect immediately for new uploads. An audit
entry `SYSTEM_SETTING_CHANGED` is written with the old and new values.

---

## Health

### GET /health/live
Returns `200 OK` if the process is running. No auth required.
```json
{ "status": "healthy" }
```

### GET /health/ready
Returns `200 OK` if all dependencies are reachable. No auth required.
```json
{
  "status": "healthy",
  "checks": {
    "database": "healthy",
    "storage": "healthy"
  }
}
```
Returns `503 Service Unavailable` if any check fails.
