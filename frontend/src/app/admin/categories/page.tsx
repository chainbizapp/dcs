'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useMsal } from '@azure/msal-react';
import { apiScope } from '@/lib/msal-config';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

interface CategoryDto {
  id: string;
  name: string;
  code: string;
  description: string | null;
  workflowTemplateId: string | null;
  retentionMonths: number | null;
}

export default function AdminCategoriesPage() {
  const { instance, accounts } = useMsal();
  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [loading, setLoading]       = useState(true);
  const [error, setError]           = useState<string | null>(null);

  // Create form state
  const [name, setName]                       = useState('');
  const [code, setCode]                       = useState('');
  const [description, setDescription]         = useState('');
  const [retentionMonths, setRetentionMonths] = useState('');
  const [saving, setSaving]                   = useState(false);

  const getToken = async () => {
    const result = await instance.acquireTokenSilent({ scopes: [apiScope], account: accounts[0] });
    return result.accessToken;
  };

  const fetchCategories = async () => {
    try {
      const token = await getToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/categories`, {
        headers: { Authorization: `Bearer ${token}` },
      });
      if (!res.ok) throw new Error(`Failed to load categories: ${res.status}`);
      setCategories(await res.json());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchCategories(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      const token = await getToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/categories`, {
        method:  'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body:    JSON.stringify({
          name,
          code,
          description:     description || null,
          workflowTemplateId: null,
          retentionMonths: retentionMonths ? parseInt(retentionMonths) : null,
        }),
      });
      if (!res.ok) throw new Error(await res.text());
      setName(''); setCode(''); setDescription(''); setRetentionMonths('');
      await fetchCategories();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Create failed');
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async (id: string) => {
    if (!confirm('Delete this category?')) return;
    try {
      const token = await getToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/categories/${id}`, {
        method:  'DELETE',
        headers: { Authorization: `Bearer ${token}` },
      });
      if (!res.ok) throw new Error(await res.text());
      await fetchCategories();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed');
    }
  };

  return (
    <main className="min-h-screen bg-gray-50">
      <header className="bg-white border-b border-gray-200 px-6 py-4">
        <div className="max-w-4xl mx-auto flex items-center justify-between">
          <h1 className="text-xl font-bold text-gray-900">Document Categories</h1>
          <Link href="/admin" className="text-sm text-blue-600 hover:underline">← Admin</Link>
        </div>
      </header>

      <div className="max-w-4xl mx-auto px-6 py-8 space-y-8">
        {error && (
          <div className="rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        {/* Create form */}
        <section className="bg-white rounded-lg border border-gray-200 p-6">
          <h2 className="font-semibold text-gray-800 mb-4">Create Category</h2>
          <form onSubmit={handleCreate} className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Name *</label>
              <input value={name} onChange={(e) => setName(e.target.value)} required
                className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Code *</label>
              <input value={code} onChange={(e) => setCode(e.target.value)} required
                className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm uppercase" />
            </div>
            <div className="col-span-2">
              <label className="block text-xs font-medium text-gray-600 mb-1">Description</label>
              <input value={description} onChange={(e) => setDescription(e.target.value)}
                className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium text-gray-600 mb-1">Retention (months)</label>
              <input type="number" value={retentionMonths} onChange={(e) => setRetentionMonths(e.target.value)}
                min={1} className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm" />
            </div>
            <div className="flex items-end">
              <button type="submit" disabled={saving}
                className="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                {saving ? 'Creating…' : 'Create'}
              </button>
            </div>
          </form>
        </section>

        {/* List */}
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
                  {['Name', 'Code', 'Retention (mo)', ''].map((h) => (
                    <th key={h} className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">{h}</th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {categories.map((c) => (
                  <tr key={c.id}>
                    <td className="px-4 py-3">{c.name}</td>
                    <td className="px-4 py-3 font-mono text-xs">{c.code}</td>
                    <td className="px-4 py-3">{c.retentionMonths ?? '—'}</td>
                    <td className="px-4 py-3 text-right">
                      <button onClick={() => handleDelete(c.id)}
                        className="text-xs text-red-600 hover:underline">Delete</button>
                    </td>
                  </tr>
                ))}
                {categories.length === 0 && (
                  <tr><td colSpan={4} className="px-4 py-6 text-center text-gray-400">No categories yet.</td></tr>
                )}
              </tbody>
            </table>
          )}
        </section>
      </div>
    </main>
  );
}
