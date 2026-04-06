import { apiFetch } from './client';
import type { PaginatedResult } from './documents';

// ─── Categories ───────────────────────────────────────────────────────────────

export interface CategoryAdminDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
  workflowTemplateId: string | null;
  workflowTemplateName: string | null;
  retentionMonths: number | null;
}

export function listCategories(): Promise<CategoryAdminDto[]> {
  return apiFetch<CategoryAdminDto[]>('/api/v1/admin/categories');
}

export function createCategory(body: {
  name: string;
  code: string;
  description?: string;
  workflowTemplateId?: string;
  retentionMonths?: number;
}): Promise<CategoryAdminDto> {
  return apiFetch<CategoryAdminDto>('/api/v1/admin/categories', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

export function updateCategory(id: string, body: {
  name: string;
  code: string;
  description?: string;
  workflowTemplateId?: string;
  retentionMonths?: number;
}): Promise<void> {
  return apiFetch<void>(`/api/v1/admin/categories/${id}`, {
    method: 'PUT',
    body: JSON.stringify(body),
  });
}

export function deleteCategory(id: string): Promise<void> {
  return apiFetch<void>(`/api/v1/admin/categories/${id}`, { method: 'DELETE' });
}

// ─── Departments ──────────────────────────────────────────────────────────────

export interface DepartmentAdminDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
}

export function listDepartments(): Promise<DepartmentAdminDto[]> {
  return apiFetch<DepartmentAdminDto[]>('/api/v1/admin/departments');
}

export function createDepartment(body: {
  name: string;
  code: string;
  description?: string;
}): Promise<DepartmentAdminDto> {
  return apiFetch<DepartmentAdminDto>('/api/v1/admin/departments', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

// ─── Roles ────────────────────────────────────────────────────────────────────

export interface RoleAdminDto {
  id: string;
  name: string;
  description: string | null;
  permissions: string[];
}

export function listRoles(): Promise<RoleAdminDto[]> {
  return apiFetch<RoleAdminDto[]>('/api/v1/admin/roles');
}

// ─── Workflow Templates ───────────────────────────────────────────────────────

export interface WorkflowTemplateAdminDto {
  id: string;
  name: string;
  description: string | null;
  steps: WorkflowStepAdminDto[];
}

export interface WorkflowStepAdminDto {
  stepOrder: number;
  name: string;
  approvalMode: string;
  requiredApprovals: number;
  requiredRoleId: string | null;
  requiredRoleName: string | null;
}

export function listWorkflowTemplates(): Promise<WorkflowTemplateAdminDto[]> {
  return apiFetch<WorkflowTemplateAdminDto[]>('/api/v1/admin/workflow-templates');
}

export function createWorkflowTemplate(body: {
  name: string;
  description?: string;
  steps: Array<{
    name: string;
    approvalMode: string;
    requiredApprovals: number;
    requiredRoleId?: string;
  }>;
}): Promise<WorkflowTemplateAdminDto> {
  return apiFetch<WorkflowTemplateAdminDto>('/api/v1/admin/workflow-templates', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

// ─── Users ────────────────────────────────────────────────────────────────────

export interface UserAdminDto {
  id: string;
  displayName: string;
  email: string | null;
  roles: string[];
  lastLoginAt: string | null;
}

export function listUsers(params: { q?: string; page?: number; pageSize?: number } = {}): Promise<PaginatedResult<UserAdminDto>> {
  const qs = new URLSearchParams();
  if (params.q) qs.set('q', params.q);
  qs.set('page',     String(params.page     ?? 1));
  qs.set('pageSize', String(params.pageSize ?? 25));
  return apiFetch<PaginatedResult<UserAdminDto>>(`/api/v1/admin/users?${qs}`);
}

export function assignRole(userId: string, roleId: string): Promise<void> {
  return apiFetch<void>(`/api/v1/admin/users/${userId}/roles`, {
    method: 'POST',
    body: JSON.stringify({ roleId }),
  });
}

export function removeRole(userId: string, roleId: string): Promise<void> {
  return apiFetch<void>(`/api/v1/admin/users/${userId}/roles/${roleId}`, { method: 'DELETE' });
}

// ─── System Settings ──────────────────────────────────────────────────────────

export interface SystemSettingDto {
  key: string;
  value: string;
  description: string | null;
  updatedAt: string | null;
}

export function listSettings(): Promise<SystemSettingDto[]> {
  return apiFetch<SystemSettingDto[]>('/api/v1/admin/settings');
}

export function updateSetting(key: string, value: string): Promise<void> {
  return apiFetch<void>(`/api/v1/admin/settings/${encodeURIComponent(key)}`, {
    method: 'PUT',
    body: JSON.stringify({ value }),
  });
}
