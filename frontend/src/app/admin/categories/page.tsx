'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

interface WorkflowTemplateDto { id: string; name: string; }

interface CategoryDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
  workflowTemplateId: string | null;
  retentionMonths: number | null;
}

function CategoryModal({
  category,
  workflows,
  token,
  onClose,
  onSaved,
}: {
  category: CategoryDto | null;  // null = create mode
  workflows: WorkflowTemplateDto[];
  token: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const isEdit = category !== null;
  const [name, setName]               = useState(category?.name ?? '');
  const [code, setCode]               = useState(category?.code ?? '');
  const [description, setDescription] = useState(category?.description ?? '');
  const [retentionMonths, setRetentionMonths] = useState(
    category?.retentionMonths != null ? String(category.retentionMonths) : '',
  );
  const [workflowTemplateId, setWorkflowTemplateId] = useState(category?.workflowTemplateId ?? '');
  const [saving, setSaving] = useState(false);
  const [error, setError]   = useState<string | null>(null);

  const inputCls = 'w-full border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500';

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim() || !code.trim()) { setError('Name and code are required.'); return; }

    setSaving(true);
    setError(null);
    try {
      const body = {
        name:               name.trim(),
        code:               code.trim().toUpperCase(),
        description:        description.trim() || null,
        workflowTemplateId: workflowTemplateId || null,
        retentionMonths:    retentionMonths ? parseInt(retentionMonths) : null,
      };
      const url    = isEdit
        ? `${API_BASE}/api/v1/admin/categories/${category.id}`
        : `${API_BASE}/api/v1/admin/categories`;
      const method = isEdit ? 'PATCH' : 'POST';
      const res = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body:    JSON.stringify(body),
      });
      if (!res.ok) throw new Error(await res.text());
      onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
      <div className="bg-white rounded-xl shadow-2xl w-full max-w-lg">
        <div className="flex items-center justify-between px-6 py-4 border-b border-gray-100">
          <h2 className="font-bold text-gray-900">{isEdit ? 'Edit Category' : 'New Category'}</h2>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 transition-colors">
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form onSubmit={handleSubmit} noValidate className="px-6 py-5 space-y-4">
          {error && (
            <div className="rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
          )}

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Name *</label>
              <input value={name} onChange={e => setName(e.target.value)} className={inputCls} />
            </div>
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Code *</label>
              <input value={code} onChange={e => setCode(e.target.value)} className={`${inputCls} uppercase`} />
            </div>
            <div className="col-span-2">
              <label className="block text-xs font-medium text-gray-600 mb-1">Description</label>
              <input value={description} onChange={e => setDescription(e.target.value)} className={inputCls} />
            </div>
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Retention (months)</label>
              <input
                type="text"
                inputMode="numeric"
                value={retentionMonths}
                onChange={e => setRetentionMonths(e.target.value)}
                className={inputCls}
                placeholder="e.g. 84"
              />
            </div>
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Workflow template</label>
              <select
                value={workflowTemplateId}
                onChange={e => setWorkflowTemplateId(e.target.value)}
                className={inputCls}
              >
                <option value="">None (no approval workflow)</option>
                {workflows.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
              </select>
            </div>
          </div>

          <div className="flex justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 text-sm font-medium text-gray-700 bg-white border border-gray-300 rounded-md hover:bg-gray-50"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-4 py-2 text-sm font-semibold text-white bg-blue-600 rounded-md hover:bg-blue-700 disabled:opacity-50"
            >
              {saving ? 'Saving…' : isEdit ? 'Save changes' : 'Create'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default function AdminCategoriesPage() {
  const [token, setToken]         = useState('');
  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [workflows, setWorkflows]   = useState<WorkflowTemplateDto[]>([]);
  const [loading, setLoading]       = useState(true);
  const [error, setError]           = useState<string | null>(null);

  const [modal, setModal] = useState<CategoryDto | null | undefined>(undefined);
  // undefined = closed, null = create, CategoryDto = edit

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const t = await acquireToken();
      setToken(t);
      const [cRes, wRes] = await Promise.all([
        fetch(`${API_BASE}/api/v1/admin/categories`,         { headers: { Authorization: `Bearer ${t}` } }),
        fetch(`${API_BASE}/api/v1/admin/workflow-templates`, { headers: { Authorization: `Bearer ${t}` } }),
      ]);
      if (!cRes.ok) throw new Error(`Failed to load categories: ${cRes.status}`);
      if (!wRes.ok) throw new Error(`Failed to load workflow templates: ${wRes.status}`);
      setCategories(await cRes.json());
      setWorkflows(await wRes.json());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  const handleDelete = async (id: string) => {
    if (!confirm('Delete this category?')) return;
    try {
      const t = await acquireToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/categories/${id}`, {
        method:  'DELETE',
        headers: { Authorization: `Bearer ${t}` },
      });
      if (!res.ok) throw new Error(await res.text());
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed');
    }
  };

  const workflowName = (id: string | null) =>
    id ? (workflows.find(w => w.id === id)?.name ?? '—') : '—';

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

      {/* Sub-Header */}
      <div className="bg-white border-b border-gray-100 px-6 py-3 shadow-sm z-0">
        <div className="max-w-4xl mx-auto flex items-center justify-between">
          <div className="flex items-center gap-3">
            <Link href="/admin" className="text-gray-400 hover:text-gray-600 transition-colors">
              <span className="text-lg">←</span>
            </Link>
            <div>
              <h1 className="text-sm font-bold text-gray-900 leading-tight">Document Categories</h1>
              <p className="text-[10px] text-gray-400 uppercase tracking-tight font-semibold">Administration</p>
            </div>
          </div>
          <button
            onClick={() => setModal(null)}
            className="flex items-center gap-2 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M12 4v16m8-8H4" />
            </svg>
            New Category
          </button>
        </div>
      </div>

      <div className="max-w-4xl mx-auto px-6 py-8 space-y-8 w-full">
        {error && (
          <div className="rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        <section className="bg-white rounded-lg border border-gray-200">
          <div className="px-6 py-4 border-b border-gray-100">
            <h2 className="font-semibold text-gray-800">All Categories</h2>
          </div>
          {loading ? (
            <p className="px-6 py-4 text-sm text-gray-400">Loading…</p>
          ) : (
            <table className="w-full text-sm">
              <thead className="bg-gray-50">
                <tr>
                  {['Name', 'Code', 'Retention (mo)', 'Workflow', ''].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {categories.map((c) => (
                  <tr key={c.id} className="hover:bg-gray-50">
                    <td className="px-4 py-3 font-medium text-gray-900">{c.name}</td>
                    <td className="px-4 py-3 font-mono text-xs text-gray-500">{c.code}</td>
                    <td className="px-4 py-3 text-gray-600">{c.retentionMonths ?? '—'}</td>
                    <td className="px-4 py-3">
                      {c.workflowTemplateId ? (
                        <span className="inline-flex items-center gap-1 text-xs font-medium text-blue-700 bg-blue-50 rounded-full px-2.5 py-0.5">
                          <svg className="w-3 h-3" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                            <path strokeLinecap="round" strokeLinejoin="round" d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2" />
                          </svg>
                          {workflowName(c.workflowTemplateId)}
                        </span>
                      ) : (
                        <span className="text-xs text-gray-400">None</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <div className="flex items-center justify-end gap-3">
                        <button
                          onClick={() => setModal(c)}
                          className="text-xs text-blue-600 hover:underline"
                        >
                          Edit
                        </button>
                        <button
                          onClick={() => handleDelete(c.id)}
                          className="text-xs text-red-600 hover:underline"
                        >
                          Delete
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
                {categories.length === 0 && (
                  <tr>
                    <td colSpan={5} className="px-4 py-6 text-center text-gray-400">No categories yet.</td>
                  </tr>
                )}
              </tbody>
            </table>
          )}
        </section>
      </div>

      {modal !== undefined && (
        <CategoryModal
          category={modal}
          workflows={workflows}
          token={token}
          onClose={() => setModal(undefined)}
          onSaved={() => { setModal(undefined); load(); }}
        />
      )}
    </main>
  );
}
