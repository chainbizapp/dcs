import { apiFetch } from './client';
import type { PaginatedResult } from './documents';

export interface AuditLogEntryDto {
  id: string;
  actor: {
    id: string | null;
    displayName: string;
  };
  actionType: string;
  resourceType: string;
  resourceId: string;
  resourceName: string | null;
  beforeState: string | null;
  afterState: string | null;
  ipAddress: string | null;
  correlationId: string | null;
  createdAt: string;
}

export interface AuditListParams {
  documentId?: string;
  actorId?: string;
  actionType?: string;
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
}

export function listAuditLog(params: AuditListParams = {}): Promise<PaginatedResult<AuditLogEntryDto>> {
  const qs = new URLSearchParams();
  if (params.documentId) qs.set('documentId', params.documentId);
  if (params.actorId)    qs.set('actorId', params.actorId);
  if (params.actionType) qs.set('actionType', params.actionType);
  if (params.from)       qs.set('from', params.from);
  if (params.to)         qs.set('to', params.to);
  qs.set('page',     String(params.page     ?? 1));
  qs.set('pageSize', String(params.pageSize ?? 50));
  return apiFetch<PaginatedResult<AuditLogEntryDto>>(`/api/v1/audit?${qs}`);
}

export function exportAuditLog(params: Omit<AuditListParams, 'page' | 'pageSize'>): Promise<Blob> {
  const qs = new URLSearchParams();
  if (params.documentId) qs.set('documentId', params.documentId);
  if (params.actorId)    qs.set('actorId', params.actorId);
  if (params.actionType) qs.set('actionType', params.actionType);
  if (params.from)       qs.set('from', params.from);
  if (params.to)         qs.set('to', params.to);
  // Export returns CSV blob — use fetch directly to avoid JSON parse
  return import('./client').then(({ apiFetch: _ }) =>
    import('@/lib/msal-config').then(({ acquireToken }) =>
      acquireToken().then((token) =>
        fetch(
          `${process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:8080'}/api/v1/audit/export?${qs}`,
          { headers: { Authorization: `Bearer ${token}` } },
        ).then((r) => r.blob()),
      ),
    ),
  );
}
