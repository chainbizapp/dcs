'use client';

import { useQuery } from '@tanstack/react-query';
import { listAuditLog, type AuditListParams } from '@/lib/api/audit';

export function useAuditLog(params: AuditListParams = {}) {
  return useQuery({
    queryKey: ['audit', params],
    queryFn: () => listAuditLog(params),
  });
}

export function useDocumentAuditLog(documentId: string, page = 1) {
  return useQuery({
    queryKey: ['audit', 'document', documentId, page],
    queryFn: () => listAuditLog({ documentId, page, pageSize: 50 }),
    enabled: !!documentId,
  });
}
