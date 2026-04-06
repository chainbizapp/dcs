'use client';

import { useState, useEffect, use } from 'react';
import Link from 'next/link';
import { documentsApi, DocumentVersionDto } from '@/lib/api-client';

const DEV_TOKEN = 'dev-token';
const API_BASE  = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

export default function VersionHistoryPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);

  const [versions, setVersions] = useState<DocumentVersionDto[]>([]);
  const [loading,  setLoading]  = useState(true);
  const [error,    setError]    = useState<string | null>(null);

  useEffect(() => {
    (async () => {
      setLoading(true);
      try {
        const data = await documentsApi.listVersions(id, DEV_TOKEN);
        setVersions(data.items ?? []);
      } catch (e) {
        setError(e instanceof Error ? e.message : 'Failed to load versions');
      } finally {
        setLoading(false);
      }
    })();
  }, [id]);

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Header */}
      <header className="bg-white border-b px-6 py-4 flex items-center gap-3">
        <Link href={`/documents/${id}`} className="text-gray-400 hover:text-gray-600">
          ← Document
        </Link>
        <h1 className="text-lg font-semibold text-gray-900">Version History</h1>
      </header>

      <main className="max-w-4xl mx-auto px-6 py-6">
        {error && (
          <div className="p-3 mb-4 bg-red-50 border border-red-200 rounded text-sm text-red-700">
            {error}
          </div>
        )}

        {loading ? (
          <div className="space-y-2">
            {[1, 2, 3].map(i => (
              <div key={i} className="h-16 bg-gray-100 rounded animate-pulse" />
            ))}
          </div>
        ) : versions.length === 0 ? (
          <div className="text-center py-12 text-gray-500">
            <p>No versions uploaded yet.</p>
            <Link
              href={`/documents/${id}/upload`}
              className="mt-3 inline-block text-sm text-blue-600 hover:underline"
            >
              Upload first version →
            </Link>
          </div>
        ) : (
          <div className="bg-white border rounded-lg divide-y overflow-hidden">
            {/* Column headers */}
            <div className="grid grid-cols-5 gap-4 px-4 py-2 bg-gray-50 text-xs font-medium text-gray-500 uppercase tracking-wide">
              <span>Version</span>
              <span>State</span>
              <span>Uploaded By</span>
              <span>Date</span>
              <span className="text-right">File</span>
            </div>

            {versions.map(v => (
              <div key={v.id} className="grid grid-cols-5 gap-4 px-4 py-3 items-center text-sm">
                <span className="font-mono font-medium">{v.versionLabel}</span>
                <StateBadge state={v.state} />
                <span className="text-gray-600 truncate">{v.createdByName}</span>
                <span className="text-gray-500 text-xs">
                  {new Date(v.createdAt).toLocaleDateString(undefined, {
                    year: 'numeric', month: 'short', day: 'numeric',
                  })}
                </span>
                <div className="text-right">
                  {v.file ? (
                    <a
                      href={`${API_BASE}/api/v1/documents/${id}/versions/${v.id}/download`}
                      className="text-blue-600 hover:underline text-xs"
                      target="_blank"
                      rel="noopener noreferrer"
                      title={`Download ${v.file.fileName}`}
                    >
                      ↓ {formatBytes(v.file.fileSizeBytes)}
                    </a>
                  ) : (
                    <span className="text-gray-400 text-xs">No file</span>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </main>
    </div>
  );
}

function StateBadge({ state }: { state?: string | null }) {
  if (!state) return null;
  const s = state.toLowerCase();
  const colour =
    s === 'draft'     ? 'bg-gray-100 text-gray-600' :
    s === 'inreview'  ? 'bg-yellow-100 text-yellow-700' :
    s === 'approved'  ? 'bg-blue-100 text-blue-700' :
    s === 'effective' ? 'bg-green-100 text-green-700' :
    s === 'rejected'  ? 'bg-red-100 text-red-700' :
    s === 'obsolete'  ? 'bg-purple-100 text-purple-700' :
    'bg-gray-100 text-gray-500';

  return (
    <span className={`inline-block text-xs font-medium px-1.5 py-0.5 rounded ${colour}`}>
      {state}
    </span>
  );
}

function formatBytes(bytes: number): string {
  if (bytes < 1024)        return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
