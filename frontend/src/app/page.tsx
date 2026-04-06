'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useMsal } from '@azure/msal-react';
import { apiScope } from '@/lib/msal-config';
import { NotificationBell } from '@/components/shared/NotificationBell';
import { listDocuments, DocumentDto } from '@/lib/api/documents';
import { ApiError } from '@/lib/api/client';

// ── Confidentiality badge config ─────────────────────────────────────────────

const CONF_BADGE: Record<string, { label: string; cls: string }> = {
  Public:       { label: 'Public',       cls: 'bg-green-100 text-green-700' },
  Internal:     { label: 'Internal',     cls: 'bg-blue-100 text-blue-700' },
  Confidential: { label: 'Confidential', cls: 'bg-yellow-100 text-yellow-700' },
  Restricted:   { label: 'Restricted',   cls: 'bg-red-100 text-red-700' },
};

const STATE_BADGE: Record<string, string> = {
  Draft:     'bg-gray-100 text-gray-500',
  InReview:  'bg-purple-100 text-purple-700',
  Effective: 'bg-green-100 text-green-700',
  Expired:   'bg-orange-100 text-orange-600',
  Archived:  'bg-gray-200 text-gray-400',
};

// ── Page ─────────────────────────────────────────────────────────────────────

export default function HomePage() {
  const { instance, accounts } = useMsal();
  const [byCategory, setByCategory] = useState<[string, DocumentDto[]][] | null>(null);
  const [token, setToken]           = useState('');
  const [loading, setLoading]       = useState(true);
  const [error, setError]           = useState<string | null>(null);
  const [accessDenied, setAccessDenied] = useState(false);

  useEffect(() => {
    if (!accounts.length) return;

    const load = async () => {
      try {
        const { accessToken } = await instance.acquireTokenSilent({
          scopes:  [apiScope],
          account: accounts[0],
        });
        setToken(accessToken);

        // Fetch up to 500 docs sorted by title so grouping is alphabetical
        const page = await listDocuments({ pageSize: 500, sortBy: 'title', sortDir: 'asc' });

        // Group by category name, preserving alphabetical order of categories
        const map = new Map<string, DocumentDto[]>();
        for (const doc of page.items) {
          const cat = doc.categoryName ?? 'Uncategorised';
          if (!map.has(cat)) map.set(cat, []);
          map.get(cat)!.push(doc);
        }

        setByCategory([...map.entries()].sort(([a], [b]) => a.localeCompare(b)));
      } catch (err) {
        if (err instanceof ApiError && err.status === 403) {
          setAccessDenied(true);
        } else {
          setError(err instanceof Error ? err.message : 'Failed to load documents');
        }
      } finally {
        setLoading(false);
      }
    };

    load();
  }, [instance, accounts]);

  const user = accounts[0];

  return (
    <main className="min-h-screen bg-gray-50">
      {/* ── Top header ── */}
      <header className="sticky top-0 z-10 bg-white border-b border-gray-200 px-6 py-4">
        <div className="max-w-5xl mx-auto flex items-center justify-between">
          <div>
            <h1 className="text-xl font-bold text-gray-900">Document Control System</h1>
            <p className="text-xs text-gray-500">ISO 27001-aligned document management</p>
          </div>
          <div className="flex items-center gap-3">
            {user && (
              <span className="text-sm text-gray-600">
                {user.name ?? user.username}
              </span>
            )}
            {token && <NotificationBell token={token} />}
            <Link
              href="/documents/new"
              className="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700"
            >
              + New Document
            </Link>
          </div>
        </div>
      </header>

      {/* ── Body ── */}
      <div className="max-w-5xl mx-auto px-6 py-8">

        {/* Title row */}
        <div className="flex items-center justify-between mb-6">
          <h2 className="text-lg font-semibold text-gray-800">Documents by Category</h2>
          <Link href="/documents" className="text-sm text-blue-600 hover:underline">
            Advanced search →
          </Link>
        </div>

        {/* Loading */}
        {loading && (
          <p className="text-sm text-gray-400">Loading documents…</p>
        )}

        {/* Access denied */}
        {accessDenied && (
          <div className="rounded-md bg-yellow-50 border border-yellow-200 px-4 py-4 text-sm text-yellow-800">
            <p className="font-medium">Access restricted</p>
            <p className="mt-1">You do not have permission to view the document library. Contact your administrator to request access.</p>
          </div>
        )}

        {/* General error */}
        {error && (
          <div className="rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">
            {error}
          </div>
        )}

        {/* Empty state */}
        {byCategory && byCategory.length === 0 && (
          <p className="text-sm text-gray-500">No documents are available to you yet.</p>
        )}

        {/* Category sections */}
        {byCategory && byCategory.map(([category, docs]) => (
          <section key={category} className="mb-8">
            {/* Category heading */}
            <div className="flex items-center gap-2 mb-2">
              <h3 className="text-sm font-semibold uppercase tracking-wide text-gray-500">
                {category}
              </h3>
              <span className="text-xs text-gray-400">
                {docs.length} doc{docs.length !== 1 ? 's' : ''}
              </span>
            </div>

            {/* Document rows */}
            <div className="flex flex-col gap-1.5">
              {docs.map(doc => {
                const confBadge  = CONF_BADGE[doc.confidentialityLevel];
                const stateCls   = STATE_BADGE[doc.state] ?? 'bg-gray-100 text-gray-500';
                const canRead    = doc.state === 'Effective';

                return (
                  <Link
                    key={doc.id}
                    href={`/documents/${doc.id}`}
                    aria-disabled={!canRead}
                    className={[
                      'flex items-center justify-between rounded-lg border px-4 py-3 transition-all group',
                      canRead
                        ? 'bg-white border-gray-200 hover:border-blue-400 hover:shadow-sm cursor-pointer'
                        : 'bg-gray-50 border-gray-100 cursor-default opacity-60 pointer-events-none',
                    ].join(' ')}
                  >
                    {/* Left: code + title + department */}
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2">
                        {doc.documentCode && (
                          <span className="text-xs font-mono text-gray-400 shrink-0">
                            {doc.documentCode}
                          </span>
                        )}
                        <span className={[
                          'text-sm font-medium truncate',
                          canRead ? 'text-gray-800 group-hover:text-blue-700' : 'text-gray-500',
                        ].join(' ')}>
                          {doc.title}
                        </span>
                      </div>
                      {doc.departmentName && (
                        <p className="text-xs text-gray-400 mt-0.5 ml-0">{doc.departmentName}</p>
                      )}
                    </div>

                    {/* Right: badges */}
                    <div className="flex items-center gap-2 ml-4 shrink-0">
                      {confBadge && (
                        <span className={`text-xs px-2 py-0.5 rounded-full font-medium ${confBadge.cls}`}>
                          {confBadge.label}
                        </span>
                      )}
                      <span className={`text-xs px-2 py-0.5 rounded-full font-medium ${stateCls}`}>
                        {doc.state}
                      </span>
                      {!canRead && (
                        <span className="text-xs text-gray-400" title="Not yet effective">
                          🔒
                        </span>
                      )}
                    </div>
                  </Link>
                );
              })}
            </div>
          </section>
        ))}
      </div>
    </main>
  );
}
