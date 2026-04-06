'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  createDocument,
  deleteDocument,
  getDocument,
  listDocuments,
  updateDocument,
  uploadVersion,
  type CreateDocumentRequest,
  type DocumentListParams,
  type UpdateDocumentRequest,
} from '@/lib/api/documents';

export function useDocuments(params: DocumentListParams = {}) {
  return useQuery({
    queryKey: ['documents', params],
    queryFn: () => listDocuments(params),
  });
}

export function useDocument(id: string) {
  return useQuery({
    queryKey: ['document', id],
    queryFn: () => getDocument(id),
    enabled: !!id,
  });
}

export function useCreateDocument() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateDocumentRequest) => createDocument(body),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['documents'] }),
  });
}

export function useUpdateDocument(id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: UpdateDocumentRequest) => updateDocument(id, body),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['documents'] });
      qc.invalidateQueries({ queryKey: ['document', id] });
    },
  });
}

export function useDeleteDocument() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteDocument(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['documents'] }),
  });
}

export function useUploadVersion(documentId: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({
      file,
      versionType,
      changeSummary,
    }: {
      file: File;
      versionType: 'major' | 'minor';
      changeSummary?: string;
    }) => uploadVersion(documentId, file, versionType, changeSummary),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['document', documentId] });
    },
  });
}
