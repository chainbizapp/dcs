const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://127.0.0.1:5100';

async function fetchWithAuth(path: string, options: RequestInit = {}): Promise<Response> {
  // In production, the access token is obtained from MSAL
  // For now, reads from a cookie/header set by the auth layer
  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...options.headers,
    },
    // credentials: 'include',
  });
  return response;
}

export type ConfidentialityLevel = 'public' | 'internal' | 'confidential' | 'restricted';
export type DocumentState =
  | 'draft' | 'inreview' | 'approved' | 'effective' | 'rejected' | 'obsolete' | 'archived';

export interface CreateDocumentPayload {
  documentCode?: string;
  title: string;
  categoryId: string;
  departmentId: string;
  confidentialityLevel: ConfidentialityLevel;
  effectiveDate?: string;
  reviewDueDate?: string;
  retentionMonths?: number;
  tags: string[];
}

export interface FileReferenceDto {
  id: string;
  fileName: string;
  fileSizeBytes: number;
  mimeType: string;
  storageProvider: string;
  role: 'source' | 'reviewcopy';
  uploadedAt: string;
}

export interface DocumentVersionDetailDto {
  id: string;
  versionMajor: number;
  versionMinor: number;
  versionLabel: string;
  state: string;
  changeSummary: string | null;
  createdById: string;
  createdByName: string;
  createdAt: string;
  /** PDF review copy — what approvers see. Null until submitted for review. */
  file: FileReferenceDto | null;
  /** Original source file (.docx). Only shown to document owner and admins. */
  sourceFile: FileReferenceDto | null;
}

export interface DocumentDto {
  id: string;
  documentCode: string;
  title: string;
  state: DocumentState;
  versionLabel: string | null;
  categoryId: string;
  categoryName: string;
  departmentId: string | null;
  departmentName: string | null;
  ownerId: string;
  ownerDisplayName: string;
  confidentialityLevel: ConfidentialityLevel;
  tags: string[];
  effectiveDate: string | null;
  reviewDueDate: string | null;
  retentionExpiresAt: string | null;
  activeVersion: DocumentVersionDetailDto | null;
  metadata: Record<string, string>;
  createdAt: string;
  updatedAt: string;
}

export interface DocumentSummaryDto {
  id: string;
  documentCode: string;
  title: string;
  state: DocumentState;
  versionLabel: string | null;
  categoryId: string;
  categoryName: string;
  departmentId: string | null;
  departmentName: string | null;
  ownerId: string;
  ownerDisplayName: string;
  confidentialityLevel: ConfidentialityLevel;
  reviewDueDate: string | null;
  updatedAt: string;
}

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface DocumentVersionDto {
  id: string;
  documentId: string;
  versionMajor: number;
  versionMinor: number;
  versionLabel: string;
  state: DocumentState;
  changeSummary: string | null;
  /** PDF review copy — what approvers see. */
  file: FileReferenceDto | null;
  /** Original source file (.docx). */
  sourceFile: FileReferenceDto | null;
  createdById: string;
  createdByName: string;
  createdAt: string;
}

export interface ApprovalRecordDto {
  actorId: string;
  actorDisplayName: string;
  action: 'Approve' | 'Reject';
  comment: string | null;
  createdAt: string;
}

export interface WorkflowStepInstanceDto {
  stepOrder: number;
  stepName: string;
  requiredRole: string;
  quorumType: string;
  state: string;
  approvals: ApprovalRecordDto[];
}

export interface WorkflowInstanceDto {
  workflowInstanceId: string | null;
  state: string;
  startedAt: string | null;
  completedAt: string | null;
  currentStepOrder: number | null;
  steps: WorkflowStepInstanceDto[];
}

export interface WorkflowActionResultDto {
  documentId: string;
  versionId: string;
  action: string;
  stepAdvanced: boolean;
  documentState: string;
  message: string;
}

export interface DashboardSection<T> {
  count: number;
  items: T[];
}

export interface PendingApprovalItemDto {
  documentId: string;
  documentCode: string;
  title: string;
  versionLabel: string;
  submittedAt: string;
  submittedBy: { id: string; displayName: string };
}

export interface ReviewDueItemDto {
  documentId: string;
  documentCode: string;
  title: string;
  reviewDueDate: string;
}

export interface RecentlyUpdatedItemDto {
  documentId: string;
  documentCode: string;
  title: string;
  state: string;
  updatedAt: string;
}

export interface ExpiringRetentionItemDto {
  documentId: string;
  documentCode: string;
  title: string;
  retentionExpiresAt: string;
}

export interface DashboardDto {
  pendingApprovals: DashboardSection<PendingApprovalItemDto>;
  reviewsDueSoon: DashboardSection<ReviewDueItemDto>;
  recentlyUpdated: DashboardSection<RecentlyUpdatedItemDto>;
  expiringRetention: DashboardSection<ExpiringRetentionItemDto>;
}

export const usersApi = {
  getMe: async (token: string) => {
    const res = await fetchWithAuth('/api/v1/users/me', {
      headers: { Authorization: `Bearer ${token}` }
    });
    if (!res.ok) throw new Error('Failed to load profile');
    return await res.json() as { id: string; displayName: string; alias: string | null; permissions: string[] };
  }
};

export const adminApi = {
  updateUser: async (
    userId: string,
    payload: { position: string; phoneNumber?: string; notificationEmail?: string; departmentId?: string, alias?: string },
    token: string
  ) => {
    const res = await fetch(`${API_BASE}/api/v1/admin/users/${userId}`, {
      method: 'PATCH',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });
    if (!res.ok) throw new Error('Failed to update user details');
  },
};

export const dashboardApi = {
  getSummary: async (token: string): Promise<DashboardDto> => {
    const res = await fetch(`${API_BASE}/api/v1/dashboard`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to fetch dashboard data');
    return res.json();
  },
};

export const workflowApi = {
  getWorkflow: async (
    documentId: string,
    versionId: string,
    token: string
  ): Promise<WorkflowInstanceDto | null> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/workflow`,
      { headers: { Authorization: `Bearer ${token}` } }
    );
    if (res.status === 404) return null;
    if (!res.ok) throw new Error('Failed to load workflow');
    return res.json();
  },

  submit: async (
    documentId: string,
    versionId: string,
    submissionNote: string | undefined,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/submit`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ submissionNote }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Submit failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  approve: async (
    documentId: string,
    versionId: string,
    comment: string | undefined,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/approve`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ comment }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Approve failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  reject: async (
    documentId: string,
    versionId: string,
    reason: string,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/reject`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ reason }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Reject failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  sendBack: async (
    documentId: string,
    versionId: string,
    comment: string | undefined,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/send-back`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ comment }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Send back failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  markEffective: async (
    documentId: string,
    versionId: string,
    note: string | undefined,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/mark-effective`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ versionId, note }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Mark effective failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  markObsolete: async (
    documentId: string,
    reason: string,
    token: string
  ): Promise<WorkflowActionResultDto> => {
    const res = await fetch(
      `${API_BASE}/api/v1/documents/${documentId}/mark-obsolete`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify({ reason }),
      }
    );
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Mark obsolete failed'), { status: res.status, data: err });
    }
    return res.json();
  },
};

export const documentsApi = {
  create: async (payload: CreateDocumentPayload, token: string): Promise<DocumentDto> => {
    const res = await fetch(`${API_BASE}/api/v1/documents`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${token}`,
      },
      body: JSON.stringify(payload),
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Create document failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  list: async (
    params: Record<string, string | number | undefined>,
    token: string
  ): Promise<PaginatedResult<DocumentSummaryDto>> => {
    const qs = new URLSearchParams(
      Object.entries(params)
        .filter(([, v]) => v !== undefined)
        .map(([k, v]) => [k, String(v)])
    ).toString();
    const res = await fetch(`${API_BASE}/api/v1/documents?${qs}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to list documents');
    return res.json();
  },

  listVersions: async (documentId: string, token: string): Promise<{ items: DocumentVersionDto[]; totalCount: number }> => {
    const res = await fetch(`${API_BASE}/api/v1/documents/${documentId}/versions`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to list versions');
    return res.json();
  },

  getById: async (id: string, token: string): Promise<DocumentDto> => {
    const res = await fetch(`${API_BASE}/api/v1/documents/${id}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Document not found');
    return res.json();
  },

  uploadVersion: async (
    documentId: string,
    file: File,
    versionType: 'major' | 'minor',
    changeSummary: string | undefined,
    pdfFile?: File,
    token?: string
  ): Promise<DocumentVersionDto> => {
    const formData = new FormData();
    formData.append('file', file);
    if (pdfFile) {
      formData.append('pdfFile', pdfFile);
    }
    formData.append('versionType', versionType);
    if (changeSummary) formData.append('changeSummary', changeSummary);

    const res = await fetch(`${API_BASE}/api/v1/documents/${documentId}/versions`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body: formData,
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Upload failed'), { status: res.status, data: err });
    }
    return res.json();
  },

  delete: async (documentId: string, token: string): Promise<void> => {
    const res = await fetch(`${API_BASE}/api/v1/documents/${documentId}`, {
      method: 'DELETE',
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Delete failed'), { status: res.status, data: err });
    }
  },
};

// ─── Audit API ────────────────────────────────────────────────────────────────

export interface AuditActorDto {
  id: string | null;
  displayName: string;
}

export interface AuditLogEntryDto {
  id: string;
  actor: AuditActorDto;
  actionType: string;
  resourceType: string;
  resourceId: string;
  resourceName: string | null;
  beforeState: string | null;
  afterState: string | null;
  correlationId: string;
  ipAddress: string | null;
  createdAt: string;
}

export interface AuditLogFilters {
  documentId?: string;
  actorId?: string;
  actionType?: string;
  resourceType?: string;
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
  sortDir?: 'asc' | 'desc';
}

export const auditApi = {
  list: async (
    filters: AuditLogFilters,
    token: string
  ): Promise<PaginatedResult<AuditLogEntryDto> & { totalCount: number }> => {
    const params = Object.fromEntries(
      Object.entries(filters).filter(([, v]) => v !== undefined)
    );
    const qs = new URLSearchParams(
      Object.entries(params).map(([k, v]) => [k, String(v)])
    ).toString();
    const res = await fetch(`${API_BASE}/api/v1/audit?${qs}`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to fetch audit log');
    return res.json();
  },

  exportUrl: (filters: Omit<AuditLogFilters, 'page' | 'pageSize'>): string => {
    const params = Object.fromEntries(
      Object.entries(filters).filter(([, v]) => v !== undefined)
    );
    const qs = new URLSearchParams(
      Object.entries(params).map(([k, v]) => [k, String(v)])
    ).toString();
    return `${API_BASE}/api/v1/audit/export?${qs}`;
  },
};

export interface CategoryDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
}

export interface DepartmentDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
}

export const departmentsApi = {
  list: async (token: string): Promise<DepartmentDto[]> => {
    const res = await fetchWithAuth('/api/v1/departments', {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to fetch departments');
    return res.json();
  },
};

export const categoriesApi = {
  list: async (token: string): Promise<CategoryDto[]> => {
    const res = await fetchWithAuth('/api/v1/categories', {
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error('Failed to fetch categories');
    return res.json();
  },
};

export const externalApi = {
  ingest: async (
    file: File,
    payload: {
      title: string;
      categoryId: string;
      departmentId?: string;
      documentCode?: string;
      confidentialityLevel?: string;
      tags?: string[];
      metadata?: Record<string, string>;
      retentionMonths?: number;
    },
    token: string
  ): Promise<DocumentDto> => {
    const form = new FormData();
    form.append('file', file);
    form.append('title', payload.title);
    form.append('categoryId', payload.categoryId);
    if (payload.departmentId) form.append('departmentId', payload.departmentId);
    if (payload.documentCode) form.append('documentCode', payload.documentCode);
    if (payload.confidentialityLevel) form.append('confidentialityLevel', payload.confidentialityLevel);
    if (payload.tags) {
      payload.tags.forEach(tag => form.append('tags', tag));
    }
    if (payload.metadata) {
      form.append('metadataJson', JSON.stringify(payload.metadata));
    }
    if (payload.retentionMonths) form.append('retentionMonths', payload.retentionMonths.toString());

    const res = await fetch(`${API_BASE}/api/v1/external/ingest`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body: form,
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw Object.assign(new Error('Ingestion failed'), { status: res.status, data: err });
    }
    return res.json();
  },
};
