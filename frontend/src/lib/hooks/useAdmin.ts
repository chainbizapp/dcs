'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  assignRole,
  createCategory,
  createDepartment,
  createWorkflowTemplate,
  deleteCategory,
  listCategories,
  listDepartments,
  listRoles,
  listSettings,
  listUsers,
  listWorkflowTemplates,
  removeRole,
  updateCategory,
  updateSetting,
} from '@/lib/api/admin';

export function useCategories() {
  return useQuery({ queryKey: ['admin', 'categories'], queryFn: listCategories });
}

export function useCreateCategory() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: createCategory,
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'categories'] }),
  });
}

export function useUpdateCategory(id: string) {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: Parameters<typeof updateCategory>[1]) => updateCategory(id, body),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'categories'] }),
  });
}

export function useDeleteCategory() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: deleteCategory,
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'categories'] }),
  });
}

export function useDepartments() {
  return useQuery({ queryKey: ['admin', 'departments'], queryFn: listDepartments });
}

export function useCreateDepartment() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: createDepartment,
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'departments'] }),
  });
}

export function useRoles() {
  return useQuery({ queryKey: ['admin', 'roles'], queryFn: listRoles });
}

export function useWorkflowTemplates() {
  return useQuery({ queryKey: ['admin', 'workflow-templates'], queryFn: listWorkflowTemplates });
}

export function useCreateWorkflowTemplate() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: createWorkflowTemplate,
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'workflow-templates'] }),
  });
}

export function useUsers(params: { q?: string; page?: number } = {}) {
  return useQuery({
    queryKey: ['admin', 'users', params],
    queryFn: () => listUsers(params),
  });
}

export function useAssignRole() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ userId, roleId }: { userId: string; roleId: string }) =>
      assignRole(userId, roleId),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'users'] }),
  });
}

export function useRemoveRole() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ userId, roleId }: { userId: string; roleId: string }) =>
      removeRole(userId, roleId),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'users'] }),
  });
}

export function useSettings() {
  return useQuery({ queryKey: ['admin', 'settings'], queryFn: listSettings });
}

export function useUpdateSetting() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ key, value }: { key: string; value: string }) => updateSetting(key, value),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['admin', 'settings'] }),
  });
}
