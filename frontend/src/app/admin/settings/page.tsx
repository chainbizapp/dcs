'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

interface SettingDto { key: string; value: string; description: string | null; }

export default function AdminSettingsPage() {
  const [settings, setSettings] = useState<SettingDto[]>([]);
  const [token, setToken]       = useState('');
  const [loading, setLoading]   = useState(true);
  const [error, setError]       = useState<string | null>(null);
  const [editing, setEditing]   = useState<Record<string, string>>({});
  const [saving, setSaving]     = useState<string | null>(null);

  const fetchSettings = async () => {
    try {
      const t = await acquireToken();
      setToken(t);
      const res = await fetch(`${API_BASE}/api/v1/admin/settings`, {
        headers: { Authorization: `Bearer ${t}` },
      });
      if (!res.ok) throw new Error(`Failed: ${res.status}`);
      const data: SettingDto[] = await res.json();
      setSettings(data);
      setEditing(Object.fromEntries(data.map((s) => [s.key, s.value])));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Load failed');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchSettings(); }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const handleSave = async (key: string) => {
    setSaving(key);
    try {
      const t = await acquireToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/settings/${encodeURIComponent(key)}`, {
        method:  'PUT',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${t}` },
        body:    JSON.stringify({ value: editing[key] }),
      });
      if (!res.ok) {
        const errBody = await res.text();
        throw new Error(errBody || `Save failed: ${res.status}`);
      }
      await fetchSettings();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(null);
    }
  };

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />
      
      {/* Sub-Header: Secondary Navigation */}
      <div className="bg-white border-b border-gray-100 px-6 py-3 shadow-sm z-0">
        <div className="max-w-3xl mx-auto flex items-center justify-between">
          <div className="flex items-center gap-3">
            <Link href="/admin" className="text-gray-400 hover:text-gray-600 transition-colors">
              <span className="text-lg">←</span>
            </Link>
            <div>
              <h1 className="text-sm font-bold text-gray-900 leading-tight">System Settings</h1>
              <p className="text-[10px] text-gray-400 uppercase tracking-tight font-semibold">
                Administration
              </p>
            </div>
          </div>
        </div>
      </div>

      <div className="max-w-3xl mx-auto px-6 py-8">
        {error && (
          <div className="mb-4 rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        {loading ? (
          <p className="text-sm text-gray-400">Loading…</p>
        ) : (
          <div className="space-y-4">
            {settings.map((s) => (
              <div key={s.key} className="bg-white rounded-lg border border-gray-200 p-5">
                <div className="flex items-start justify-between gap-4">
                  <div className="flex-1">
                    <p className="font-mono text-sm font-semibold text-gray-700">{s.key}</p>
                    {s.description && (
                      <p className="text-xs text-gray-500 mt-0.5">{s.description}</p>
                    )}
                    <div className="mt-3 flex items-center gap-2">
                      {s.key === 'storage.active_provider' ? (
                        <select
                          value={editing[s.key] ?? s.value}
                          onChange={(e) => setEditing((prev) => ({ ...prev, [s.key]: e.target.value }))}
                          className="border border-gray-300 rounded px-3 py-1.5 text-sm"
                        >
                          <option value="s3">AWS S3</option>
                          <option value="sharepoint">SharePoint</option>
                          <option value="local">Local</option>
                        </select>
                      ) : (
                        <input
                          type="text"
                          value={editing[s.key] ?? s.value}
                          onChange={(e) => setEditing((prev) => ({ ...prev, [s.key]: e.target.value }))}
                          className="border border-gray-300 rounded px-3 py-1.5 text-sm w-40"
                        />
                      )}
                      <button
                        onClick={() => handleSave(s.key)}
                        disabled={saving === s.key || editing[s.key] === s.value}
                        className="rounded-md bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-40"
                      >
                        {saving === s.key ? 'Saving…' : 'Save'}
                      </button>
                    </div>
                  </div>
                </div>
              </div>
            ))}
            {settings.length === 0 && (
              <p className="text-sm text-gray-400 text-center py-8">No settings configured.</p>
            )}
          </div>
        )}
      </div>
    </main>
  );
}
