'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  approveDocument,
  getWorkflow,
  markEffective,
  markObsolete,
  rejectDocument,
  sendBack,
  submitForReview,
} from '@/lib/api/workflow';

export function useWorkflow(documentId: string, versionId: string) {
  return useQuery({
    queryKey: ['workflow', documentId, versionId],
    queryFn: () => getWorkflow(documentId, versionId),
    enabled: !!documentId && !!versionId,
  });
}

export function useSubmitForReview(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (submissionNote?: string) => submitForReview(documentId, versionId, submissionNote),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useApproveDocument(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (comment?: string) => approveDocument(documentId, versionId, comment),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useRejectDocument(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (reason: string) => rejectDocument(documentId, versionId, reason),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['workflow', documentId, versionId] });
    },
  });
}

export function useSendBack(documentId: string, versionId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (comment?: string) => sendBack(documentId, versionId, comment),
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
      markEffective(documentId, versionId, note),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}

export function useMarkObsolete(documentId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (reason: string) => markObsolete(documentId, reason),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
      qc.invalidateQueries({ queryKey: ['documents'] });
    },
  });
}
