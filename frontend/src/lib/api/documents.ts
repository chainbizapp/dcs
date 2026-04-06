import { apiFetch, apiFetchMultipart } from './client';

export interface DocumentDto {
  id: string;
  documentCode: string | null;
  title: string;
  state: string;
  confidentialityLevel: string;
  categoryId: string;
  categoryName: string | null;
  departmentId: string | null;
  departmentName: string | null;
  ownerId: string;
  ownerDisplayName: string | null;
  effectiveDate: string | null;
  reviewDueDate: string | null;
  retentionMonths: number | null;
  tags: string[];
  createdAt: string;
  updatedAt: string;
}

export interface DocumentVersionDto {
  id: string;
  documentId: string;
  versionLabel: string;
  state: string;
  changeSummary: string | null;
  createdAt: string;
  fileReferences: FileReferenceDto[];
}

export interface FileReferenceDto {
  id: string;
  fileName: string;
  fileSizeBytes: number;
  mimeType: string;
  storageProvider: string;
  uploadedAt: string;
}

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface CreateDocumentRequest {
  documentCode?: string;
  title: string;
  categoryId: string;
  departmentId?: string;
  confidentialityLevel: string;
  effectiveDate?: string;
  reviewDueDate?: string;
  retentionMonths?: number;
  tags?: string[];
}

export interface UpdateDocumentRequest {
  title?: string;
  departmentId?: string;
  confidentialityLevel?: string;
  effectiveDate?: string;
  reviewDueDate?: string;
  tags?: string[];
}

export interface DocumentListParams {
  q?: string;
  state?: string;
  categoryId?: string;
  departmentId?: string;
  confidentialityLevel?: string;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: 'asc' | 'desc';
}

export function listDocuments(params: DocumentListParams = {}): Promise<PaginatedResult<DocumentDto>> {
  const qs = new URLSearchParams();
  if (params.q)                    qs.set('q', params.q);
  if (params.state)                qs.set('state', params.state);
  if (params.categoryId)           qs.set('categoryId', params.categoryId);
  if (params.departmentId)         qs.set('departmentId', params.departmentId);
  if (params.confidentialityLevel) qs.set('confidentialityLevel', params.confidentialityLevel);
  qs.set('page',     String(params.page     ?? 1));
  qs.set('pageSize', String(params.pageSize ?? 25));
  qs.set('sortBy',   params.sortBy  ?? 'updatedAt');
  qs.set('sortDir',  params.sortDir ?? 'desc');
  return apiFetch<PaginatedResult<DocumentDto>>(`/api/v1/documents?${qs}`);
}

export function getDocument(id: string): Promise<DocumentDto> {
  return apiFetch<DocumentDto>(`/api/v1/documents/${id}`);
}

export function createDocument(body: CreateDocumentRequest): Promise<DocumentDto> {
  return apiFetch<DocumentDto>('/api/v1/documents', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function updateDocument(id: string, body: UpdateDocumentRequest): Promise<DocumentDto> {
  return apiFetch<DocumentDto>(`/api/v1/documents/${id}`, {
    method: 'PATCH',
    body: JSON.stringify(body),
  });
}

export function deleteDocument(id: string): Promise<void> {
  return apiFetch<void>(`/api/v1/documents/${id}`, { method: 'DELETE' });
}

export function uploadVersion(
  documentId: string,
  file: File,
  versionType: 'major' | 'minor',
  changeSummary?: string,
): Promise<DocumentVersionDto> {
  const form = new FormData();
  form.append('file', file);
  form.append('versionType', versionType);
  if (changeSummary) form.append('changeSummary', changeSummary);
  return apiFetchMultipart<DocumentVersionDto>(`/api/v1/documents/${documentId}/versions`, form);
}

export function getDownloadUrl(documentId: string, versionId: string, fileRefId: string): Promise<{ url: string }> {
  return apiFetch<{ url: string }>(
    `/api/v1/documents/${documentId}/versions/${versionId}/files/${fileRefId}/download`,
  );
}
