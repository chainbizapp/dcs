'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  workflowApi,
} from '@/lib/api-client';

export function useWorkflow(documentId: string, versionId: string) {
  return useQuery({
    queryKey: ['workflow', documentId, versionId],
    queryFn: () => {
      // For compatibility with the consolidated client
      // Note: DocumentsApi needs a token. Hooks usually need to get this from a context or auth lib.
      // For now, we assume the client has access or we pass it.
      return workflowApi.getWorkflow(documentId, versionId, 'dev-token');
    },
    enabled: !!documentId && !!versionId,
  });
}

export function useSubmitForReview(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (submissionNote?: string) => workflowApi.submit(documentId, versionId, submissionNote, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useApproveDocument(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (comment?: string) => workflowApi.approve(documentId, versionId, comment, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useRejectDocument(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (reason: string) => workflowApi.reject(documentId, versionId, reason, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useSendBack(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (comment?: string) => workflowApi.sendBack(documentId, versionId, comment, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useMarkEffective(documentId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ versionId, note }: { versionId: string; note?: string }) =>
      workflowApi.markEffective(documentId, versionId, note, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}

export function useMarkObsolete(documentId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (reason: string) => workflowApi.markObsolete(documentId, reason, 'dev-token'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}
