import { apiFetch } from './client';

export interface WorkflowInstanceDto {
  id: string;
  templateId: string;
  templateName: string;
  state: string;
  currentStepOrder: number;
  steps: WorkflowStepInstanceDto[];
}

export interface WorkflowStepInstanceDto {
  id: string;
  stepOrder: number;
  stepName: string;
  state: string;
  requiredRoleName: string | null;
  approvalMode: string;
  requiredApprovals: number;
  approvalRecords: ApprovalRecordDto[];
}

export interface ApprovalRecordDto {
  id: string;
  actorId: string;
  actorDisplayName: string | null;
  action: string;
  comment: string | null;
  recordedAt: string;
}

export interface WorkflowActionResult {
  documentId: string;
  versionId: string;
  action: string;
  stepAdvanced: boolean;
  documentState: string;
  message: string;
}

export function getWorkflow(documentId: string, versionId: string): Promise<WorkflowInstanceDto> {
  return apiFetch<WorkflowInstanceDto>(
    `/api/v1/documents/${documentId}/versions/${versionId}/workflow`,
  );
}

export function submitForReview(
  documentId: string,
  versionId: string,
  submissionNote?: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/versions/${versionId}/submit`,
    { method: 'POST', body: JSON.stringify({ submissionNote }) },
  );
}

export function approveDocument(
  documentId: string,
  versionId: string,
  comment?: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/versions/${versionId}/approve`,
    { method: 'POST', body: JSON.stringify({ comment }) },
  );
}

export function rejectDocument(
  documentId: string,
  versionId: string,
  reason: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/versions/${versionId}/reject`,
    { method: 'POST', body: JSON.stringify({ reason }) },
  );
}

export function sendBack(
  documentId: string,
  versionId: string,
  comment?: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/versions/${versionId}/send-back`,
    { method: 'POST', body: JSON.stringify({ comment }) },
  );
}

export function markEffective(
  documentId: string,
  versionId: string,
  note?: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/mark-effective`,
    { method: 'POST', body: JSON.stringify({ versionId, note }) },
  );
}

export function markObsolete(
  documentId: string,
  reason: string,
): Promise<WorkflowActionResult> {
  return apiFetch<WorkflowActionResult>(
    `/api/v1/documents/${documentId}/mark-obsolete`,
    { method: 'POST', body: JSON.stringify({ reason }) },
  );
}
