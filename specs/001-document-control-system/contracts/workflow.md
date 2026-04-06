# API Contract: Workflow & Approval

**Base path**: `/api/v1/documents/{documentId}`
**Auth**: Bearer token required on all endpoints.

---

## POST /api/v1/documents/{documentId}/submit

Submit the document's current Draft version for review. Transitions state: `Draft → InReview`.

**Required role**: `DocumentOwner` (own documents) | `DocumentController`

**Request body**:
```json
{
  "versionId": "uuid",
  "submissionNote": "Ready for legal review"
}
```

**Business rules**:
- The specified version MUST be in `draft` state.
- No other version of this document may currently be `in_review` (FR-009a).
- The document's category MUST have a workflow template configured (or system default applies).
- The workflow template MUST have at least one step with at least one user holding the required role.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "versionId": "uuid",
  "versionLabel": "2.0",
  "newState": "in_review",
  "workflowInstanceId": "uuid",
  "currentStep": {
    "stepOrder": 1,
    "stepName": "Legal Review",
    "requiredRole": "Reviewer",
    "quorumType": "unanimous"
  }
}
```

**Error responses**:
- `409 Conflict`: another version is already In Review
- `422 Unprocessable Entity`: no eligible approvers for a workflow step

---

## POST /api/v1/documents/{documentId}/approve

Approve the current workflow step for the active In Review version.

**Required role**: User must hold the role required by the current workflow step

**Request body**:
```json
{
  "versionId": "uuid",
  "comment": "Reviewed and approved — no changes required"
}
```

**Business rules**:
- Caller must hold the `required_role` of the current active workflow step.
- Caller must not have already submitted an approval record for this step instance.
- After recording the `ApprovalRecord`, the `WorkflowStepEvaluator` checks step completion:
  - `unanimous`: all users with the required role must approve → step complete → advance
  - `any_one`: first approval completes the step → advance
- If last step completes: document transitions `InReview → Approved`.
- If there are more steps: `current_step_order` advances and the next step becomes `active`.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "versionId": "uuid",
  "action": "approved",
  "stepAdvanced": true,
  "documentState": "approved",
  "message": "All approval steps complete. Document is now Approved."
}
```

---

## POST /api/v1/documents/{documentId}/reject

Reject the current In Review version. Transitions: `InReview → Rejected → Draft`.

**Required role**: User must hold the role required by the current workflow step

**Request body**:
```json
{
  "versionId": "uuid",
  "reason": "Section 4.2 does not meet regulatory requirements — please revise."
}
```

**Validation**: `reason` is required (non-empty string, max 2000 chars).

**Business rules**:
- A rejection immediately terminates the entire workflow instance (regardless of quorum type).
- The version transitions to `rejected` then immediately to `draft`.
- The document owner receives a `DOCUMENT_REJECTED` notification containing the reason.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "versionId": "uuid",
  "action": "rejected",
  "documentState": "draft",
  "reason": "Section 4.2 does not meet regulatory requirements — please revise."
}
```

---

## POST /api/v1/documents/{documentId}/send-back

Return the document to Draft without a formal rejection (reviewer requests revision).

**Required role**: `Reviewer` | `Approver`

**Request body**:
```json
{
  "versionId": "uuid",
  "comment": "Please clarify the scope in section 2."
}
```

**Business rules**:
- Transitions version from `in_review` → `draft`.
- WorkflowInstance is marked `recalled`.
- A new WorkflowInstance will be created when resubmitted.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "versionId": "uuid",
  "action": "sent_back",
  "documentState": "draft"
}
```

---

## POST /api/v1/documents/{documentId}/mark-effective

Mark an Approved document as Effective.

**Required role**: `Approver`

**Request body**:
```json
{
  "versionId": "uuid",
  "note": "Effective as of 2026-05-01 per board resolution."
}
```

**Business rules**:
- Version must be in `approved` state.
- Any previously `effective` version of the same document is automatically transitioned to `obsolete`.
- `documents.active_version_id` is updated to this version.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "versionId": "uuid",
  "newState": "effective",
  "previousVersionObsoleted": "uuid | null"
}
```

---

## POST /api/v1/documents/{documentId}/mark-obsolete

Obsolete an Effective document.

**Required role**: `Approver` | `DocumentController`

**Request body**:
```json
{
  "reason": "Superseded by POL-2026-002."
}
```

**Validation**: `reason` is required.

**Response `200 OK`**:
```json
{
  "documentId": "uuid",
  "newState": "obsolete"
}
```

---

## GET /api/v1/documents/{documentId}/workflow

Get the current workflow instance and approval history for the active version.

**Required role**: Any authenticated user with document access

**Response `200 OK`**:
```json
{
  "workflowInstanceId": "uuid",
  "state": "active",
  "startedAt": "2026-04-05T09:00:00Z",
  "currentStepOrder": 1,
  "steps": [
    {
      "stepOrder": 1,
      "stepName": "Legal Review",
      "requiredRole": "Reviewer",
      "quorumType": "unanimous",
      "state": "active",
      "approvals": [
        {
          "actor": { "id": "uuid", "displayName": "Alice" },
          "action": "approve",
          "comment": "Looks good.",
          "createdAt": "2026-04-05T10:30:00Z"
        }
      ]
    },
    {
      "stepOrder": 2,
      "stepName": "Final Approval",
      "requiredRole": "Approver",
      "quorumType": "unanimous",
      "state": "pending",
      "approvals": []
    }
  ]
}
```
