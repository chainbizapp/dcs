'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import Link from 'next/link';
import { useMsal } from '@azure/msal-react';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi, DocumentSummaryDto } from '@/lib/api-client';
import { Header } from '@/components/shared/Header';

// ── Announcement feed helpers ────────────────────────────────────────────────

function AnnouncementBanner({ docs, loading }: {
  docs: DocumentSummaryDto[];
  loading: boolean;
}) {
  const [expanded, setExpanded] = useState(false);
  const visible = expanded ? docs : docs.slice(0, 3);

  if (loading) {
    return (
      <div className="bg-gradient-to-r from-emerald-600 to-teal-600 rounded-xl p-5 text-white mb-6">
        <div className="flex items-center gap-2 mb-3">
          <span className="text-lg">📢</span>
          <span className="font-bold text-sm uppercase tracking-wider opacity-90">Recent Publications</span>
        </div>
        {Array.from({ length: 2 }).map((_, i) => (
          <div key={i} className="h-10 bg-white/10 rounded-lg mb-2 animate-pulse" />
        ))}
      </div>
    );
  }

  if (docs.length === 0) {
    return (
      <div className="bg-gradient-to-r from-emerald-600 to-teal-600 rounded-xl p-5 text-white mb-6 shadow-md">
        <div className="flex items-center gap-2 mb-3">
          <span className="text-lg">📢</span>
          <span className="font-bold text-sm uppercase tracking-wider opacity-90">Published Documents</span>
        </div>
        <p className="text-sm opacity-70 text-center py-4">
          No published documents yet. Documents will appear here once they are marked Effective.
        </p>
      </div>
    );
  }

  return (
    <div className="bg-gradient-to-r from-emerald-600 to-teal-600 rounded-xl p-5 text-white mb-6 shadow-md">
      <div className="flex items-center justify-between mb-3">
        <div className="flex items-center gap-2">
          <span className="text-lg">📢</span>
          <span className="font-bold text-sm uppercase tracking-wider opacity-90">Published Documents</span>
          <span className="text-xs font-bold bg-white/20 rounded-full px-2 py-0.5">{docs.length}</span>
        </div>
        <span className="text-xs opacity-70">Most recent first</span>
      </div>

      <div className="space-y-2">
        {visible.map(doc => (
          <Link
            key={doc.id}
            href={`/documents/${doc.id}`}
            className="flex items-center justify-between bg-white/10 hover:bg-white/20 rounded-lg px-4 py-2.5 transition-colors group"
          >
            <div className="flex items-center gap-3 min-w-0">
              <div className="w-2 h-2 rounded-full bg-emerald-200 shrink-0" />
              <div className="min-w-0">
                <p className="text-sm font-semibold text-white truncate group-hover:underline">
                  {doc.title}
                </p>
                <p className="text-xs opacity-70">
                  {doc.documentCode}
                  {doc.departmentName && <> · {doc.departmentName}</>}
                </p>
              </div>
            </div>
            <span className="text-xs font-semibold bg-white/20 rounded-full px-2.5 py-1 ml-3 shrink-0 capitalize">
              {doc.versionLabel ? `v${doc.versionLabel}` : 'New'}
            </span>
          </Link>
        ))}
      </div>

      {docs.length > 3 && (
        <button
          type="button"
          onClick={() => setExpanded(e => !e)}
          className="mt-3 text-xs font-medium text-white/70 hover:text-white transition-colors w-full text-center"
        >
          {expanded ? '▲ Show less' : `▼ Show ${docs.length - 3} more`}
        </button>
      )}
    </div>
  );
}

// ── Constants ────────────────────────────────────────────────────────────────

const STATE_META: Record<string, { label: string; dot: string; badge: string }> = {
  draft:     { label: 'Draft',     dot: 'bg-gray-400',   badge: 'bg-gray-100 text-gray-600' },
  inreview:  { label: 'In Review', dot: 'bg-amber-400',  badge: 'bg-amber-50 text-amber-700' },
  approved:  { label: 'Approved',  dot: 'bg-blue-400',   badge: 'bg-blue-50 text-blue-700' },
  effective: { label: 'Effective', dot: 'bg-emerald-400',badge: 'bg-emerald-50 text-emerald-700' },
  rejected:  { label: 'Rejected',  dot: 'bg-red-400',    badge: 'bg-red-50 text-red-700' },
  obsolete:  { label: 'Obsolete',  dot: 'bg-purple-300', badge: 'bg-purple-50 text-purple-600' },
  archived:  { label: 'Archived',  dot: 'bg-gray-300',   badge: 'bg-gray-50 text-gray-400' },
};

const CONF_BADGE: Record<string, string> = {
  public:       'text-emerald-600 bg-emerald-50 ring-1 ring-emerald-200',
  internal:     'text-blue-600 bg-blue-50 ring-1 ring-blue-200',
  confidential: 'text-amber-700 bg-amber-50 ring-1 ring-amber-200',
  restricted:   'text-red-700 bg-red-50 ring-1 ring-red-200',
};

const STAT_STATES = ['effective', 'inreview', 'draft', 'approved'] as const;

// ── Sub-components ───────────────────────────────────────────────────────────

function SkeletonRow() {
  return (
    <div className="flex items-center gap-3 px-4 py-3">
      <div className="w-2 h-2 rounded-full bg-gray-200 shrink-0" />
      <div className="flex-1 space-y-1.5">
        <div className="h-3.5 bg-gray-200 rounded w-2/3 animate-pulse" />
        <div className="h-2.5 bg-gray-100 rounded w-1/3 animate-pulse" />
      </div>
      <div className="h-5 w-16 bg-gray-100 rounded-full animate-pulse" />
    </div>
  );
}

function CategorySection({
  category,
  docs,
  defaultOpen,
}: {
  category: string;
  docs: DocumentSummaryDto[];
  defaultOpen: boolean;
}) {
  const [open, setOpen] = useState(defaultOpen);

  return (
    <section className="bg-white rounded-xl border border-gray-200 shadow-sm overflow-hidden">
      {/* Category header — clickable accordion toggle */}
      <button
        type="button"
        onClick={() => setOpen(o => !o)}
        className="w-full flex items-center justify-between px-5 py-3.5 hover:bg-gray-50 transition-colors"
      >
        <div className="flex items-center gap-3">
          <div className="w-7 h-7 rounded-lg bg-blue-50 flex items-center justify-center">
            <svg className="w-3.5 h-3.5 text-blue-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
            </svg>
          </div>
          <span className="text-sm font-semibold text-gray-800">{category}</span>
          <span className="text-xs font-medium text-gray-400 bg-gray-100 rounded-full px-2 py-0.5">
            {docs.length}
          </span>
        </div>
        <svg
          className={`w-4 h-4 text-gray-400 transition-transform duration-200 ${open ? 'rotate-180' : ''}`}
          fill="none" viewBox="0 0 24 24" stroke="currentColor"
        >
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 9l-7 7-7-7" />
        </svg>
      </button>

      {/* Document rows */}
      {open && (
        <div className="divide-y divide-gray-100 border-t border-gray-100">
          {docs.map(doc => {
            const key   = doc.state?.toLowerCase() ?? '';
            const meta  = STATE_META[key];
            const cConf = CONF_BADGE[doc.confidentialityLevel?.toLowerCase() ?? ''];

            return (
              <Link
                key={doc.id}
                href={`/documents/${doc.id}`}
                className="flex items-center gap-4 px-5 py-3 hover:bg-gray-50 transition-colors group"
              >
                {/* State dot */}
                <div className={`w-2 h-2 rounded-full shrink-0 ${meta?.dot ?? 'bg-gray-300'}`} />

                {/* Main info */}
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2 flex-wrap">
                    {doc.documentCode && (
                      <span className="text-[11px] font-mono text-gray-400 shrink-0 hidden sm:inline">
                        {doc.documentCode}
                      </span>
                    )}
                    <span className="text-sm font-medium text-gray-800 group-hover:text-blue-600 transition-colors truncate">
                      {doc.title}
                    </span>
                  </div>
                  <div className="flex items-center gap-2 mt-0.5">
                    {doc.departmentName && (
                      <span className="text-[11px] text-gray-400 truncate">{doc.departmentName}</span>
                    )}
                    {doc.departmentName && doc.ownerDisplayName && (
                      <span className="text-gray-300 text-[11px]">·</span>
                    )}
                    {doc.ownerDisplayName && (
                      <span className="text-[11px] text-gray-400 truncate">{doc.ownerDisplayName}</span>
                    )}
                  </div>
                </div>

                {/* Badges */}
                <div className="flex items-center gap-2 shrink-0">
                  {doc.confidentialityLevel && cConf && (
                    <span className={`hidden sm:inline-flex text-[10px] font-semibold uppercase tracking-wide px-2 py-0.5 rounded-full ${cConf}`}>
                      {doc.confidentialityLevel}
                    </span>
                  )}
                  {meta && (
                    <span className={`text-[11px] font-medium px-2.5 py-0.5 rounded-full ${meta.badge}`}>
                      {meta.label}
                    </span>
                  )}
                  {doc.versionLabel && (
                    <span className="text-[11px] font-mono text-gray-400 hidden md:inline">
                      v{doc.versionLabel}
                    </span>
                  )}
                  <svg className="w-3.5 h-3.5 text-gray-300 group-hover:text-blue-400 transition-colors" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
                  </svg>
                </div>
              </Link>
            );
          })}
        </div>
      )}
    </section>
  );
}

// ── Page ─────────────────────────────────────────────────────────────────────

export default function HomePage() {
  const { accounts } = useMsal();
  const [allDocs, setAllDocs]         = useState<DocumentSummaryDto[]>([]);
  const [recentDocs, setRecentDocs]   = useState<DocumentSummaryDto[]>([]);
  const [token, setToken]             = useState('');
  const [loading, setLoading]         = useState(true);
  const [announcingLoading, setAnnouncingLoading] = useState(true);
  const [error, setError]             = useState<string | null>(null);
  const [search, setSearch]           = useState('');
  const [activeState, setActiveState] = useState<string | null>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    (async () => {
      try {
        const t = await acquireToken();
        setToken(t);

        // Load all documents + recent effective docs in parallel
        const [page, recent] = await Promise.all([
          documentsApi.list({ pageSize: 500, sortBy: 'title', sortDir: 'asc' }, t),
          // All effective docs, sorted newest first — no date cutoff
          documentsApi.list({ state: 'Effective', pageSize: 20, sortBy: 'updatedAt', sortDir: 'desc' }, t)
            .catch(() => ({ items: [] as DocumentSummaryDto[], totalCount: 0 })),
        ]);

        setAllDocs(page.items);
        setRecentDocs(recent.items);
      } catch (err) {
        const status = (err as { status?: number }).status;
        setError(
          status === 403
            ? 'You do not have permission to view documents. Contact your administrator.'
            : err instanceof Error ? err.message : 'Failed to load documents',
        );
      } finally {
        setLoading(false);
        setAnnouncingLoading(false);
      }
    })();
  }, []);

  // ── Stats ─────────────────────────────────────────────────────────────────
  const stats = useMemo(() => {
    const counts: Record<string, number> = {};
    for (const d of allDocs) {
      const s = d.state?.toLowerCase() ?? 'unknown';
      counts[s] = (counts[s] ?? 0) + 1;
    }
    return counts;
  }, [allDocs]);

  // ── Filter + group ────────────────────────────────────────────────────────
  const byCategory = useMemo<[string, DocumentSummaryDto[]][]>(() => {
    const q = search.trim().toLowerCase();
    const filtered = allDocs.filter(doc => {
      const matchesState = !activeState || doc.state?.toLowerCase() === activeState;
      const matchesSearch = !q
        || doc.title.toLowerCase().includes(q)
        || doc.documentCode?.toLowerCase().includes(q)
        || doc.categoryName?.toLowerCase().includes(q)
        || doc.departmentName?.toLowerCase().includes(q);
      return matchesState && matchesSearch;
    });

    const map = new Map<string, DocumentSummaryDto[]>();
    for (const doc of filtered) {
      const cat = doc.categoryName ?? 'Uncategorised';
      if (!map.has(cat)) map.set(cat, []);
      map.get(cat)!.push(doc);
    }
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b));
  }, [allDocs, search, activeState]);

  const user = accounts[0];
  const greeting = (() => {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  })();
  const firstName = user?.name?.split(' ')[0] ?? user?.username ?? '';

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

      {/* Hero banner */}
      <div className="bg-white border-b border-gray-200">
        <div className="max-w-5xl mx-auto px-6 py-6 flex flex-col sm:flex-row sm:items-end sm:justify-between gap-4">
          <div>
            <p className="text-xs font-semibold uppercase tracking-widest text-blue-500 mb-1">
              Document Control System
            </p>
            <h2 className="text-2xl font-bold text-gray-900">
              {greeting}{firstName ? `, ${firstName}` : ''}.
            </h2>
            <p className="text-sm text-gray-500 mt-1">
              {loading ? 'Loading your documents…' : `${allDocs.length} document${allDocs.length !== 1 ? 's' : ''} accessible to you`}
            </p>
          </div>

          {/* Stat pills */}
          {!loading && !error && allDocs.length > 0 && (
            <div className="flex flex-wrap gap-2">
              {STAT_STATES.map(s => {
                const count = stats[s] ?? 0;
                if (count === 0) return null;
                const meta = STATE_META[s];
                const isActive = activeState === s;
                return (
                  <button
                    key={s}
                    type="button"
                    onClick={() => setActiveState(isActive ? null : s)}
                    className={`flex items-center gap-1.5 text-xs font-semibold px-3 py-1.5 rounded-full border transition-all ${
                      isActive
                        ? 'border-blue-400 bg-blue-50 text-blue-700 shadow-sm'
                        : 'border-gray-200 bg-white text-gray-600 hover:border-gray-300 hover:bg-gray-50'
                    }`}
                  >
                    <span className={`w-2 h-2 rounded-full ${meta.dot}`} />
                    {meta.label}
                    <span className="font-bold">{count}</span>
                  </button>
                );
              })}
            </div>
          )}
        </div>
      </div>

      {/* Search + content */}
      <div className="max-w-5xl mx-auto px-6 py-6 w-full flex-1 flex flex-col gap-4">

        {/* Announcement banner */}
        <AnnouncementBanner docs={recentDocs} loading={announcingLoading} />

        {/* Search bar */}
        {!loading && !error && allDocs.length > 0 && (
          <div className="relative">
            <svg className="absolute left-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
            </svg>
            <input
              ref={searchRef}
              type="text"
              value={search}
              onChange={e => setSearch(e.target.value)}
              placeholder="Search by title, code, category, or department…"
              className="w-full pl-10 pr-10 py-2.5 rounded-lg border border-gray-200 bg-white text-sm shadow-sm placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-400 focus:border-transparent transition"
            />
            {search && (
              <button
                type="button"
                onClick={() => { setSearch(''); searchRef.current?.focus(); }}
                className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600"
              >
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            )}
          </div>
        )}

        {/* Filter summary */}
        {(search || activeState) && (
          <div className="flex items-center justify-between text-xs text-gray-500">
            <span>
              {byCategory.reduce((n, [, docs]) => n + docs.length, 0)} result{byCategory.reduce((n, [, docs]) => n + docs.length, 0) !== 1 ? 's' : ''} found
            </span>
            <button
              type="button"
              onClick={() => { setSearch(''); setActiveState(null); }}
              className="text-blue-600 hover:underline font-medium"
            >
              Clear filters
            </button>
          </div>
        )}

        {/* Loading skeleton */}
        {loading && (
          <div className="space-y-4">
            {Array.from({ length: 3 }).map((_, i) => (
              <div key={i} className="bg-white rounded-xl border border-gray-200 shadow-sm overflow-hidden">
                <div className="flex items-center justify-between px-5 py-3.5">
                  <div className="flex items-center gap-3">
                    <div className="w-7 h-7 rounded-lg bg-gray-100 animate-pulse" />
                    <div className="h-3.5 w-32 bg-gray-200 rounded animate-pulse" />
                    <div className="h-4 w-6 bg-gray-100 rounded-full animate-pulse" />
                  </div>
                </div>
                <div className="border-t border-gray-100 divide-y divide-gray-50">
                  {Array.from({ length: 3 + i }).map((_, j) => <SkeletonRow key={j} />)}
                </div>
              </div>
            ))}
          </div>
        )}

        {/* Error */}
        {error && (
          <div className="flex items-start gap-3 rounded-xl bg-red-50 border border-red-200 px-5 py-4">
            <svg className="w-5 h-5 text-red-500 shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
            </svg>
            <div>
              <p className="text-sm font-semibold text-red-700">Access error</p>
              <p className="text-sm text-red-600 mt-0.5">{error}</p>
            </div>
          </div>
        )}

        {/* Empty state */}
        {!loading && !error && allDocs.length === 0 && (
          <div className="flex flex-col items-center justify-center py-20 text-center">
            <div className="w-16 h-16 rounded-2xl bg-gray-100 flex items-center justify-center mb-4">
              <svg className="w-8 h-8 text-gray-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
              </svg>
            </div>
            <p className="text-sm font-semibold text-gray-700">No documents yet</p>
            <p className="text-sm text-gray-400 mt-1">Create your first document to get started.</p>
            <Link
              href="/documents/new"
              className="mt-4 rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 transition-colors"
            >
              Register Document
            </Link>
          </div>
        )}

        {/* No filter results */}
        {!loading && !error && allDocs.length > 0 && byCategory.length === 0 && (
          <div className="flex flex-col items-center py-16 text-center">
            <svg className="w-8 h-8 text-gray-300 mb-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
            </svg>
            <p className="text-sm font-medium text-gray-500">No documents match your search.</p>
            <button
              type="button"
              onClick={() => { setSearch(''); setActiveState(null); }}
              className="mt-2 text-sm text-blue-600 hover:underline"
            >
              Clear filters
            </button>
          </div>
        )}

        {/* Category sections */}
        {!loading && !error && byCategory.length > 0 && (
          <>
            <div className="space-y-3">
              {byCategory.map(([category, docs], i) => (
                <CategorySection
                  key={category}
                  category={category}
                  docs={docs}
                  defaultOpen={i < 3}
                />
              ))}
            </div>

            {/* Footer link */}
            <div className="flex justify-center pt-2 pb-4">
              <Link href="/documents" className="text-xs text-gray-400 hover:text-blue-600 transition-colors flex items-center gap-1">
                Advanced search &amp; filters
                <svg className="w-3 h-3" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
                </svg>
              </Link>
            </div>
          </>
        )}
      </div>
    </main>
  );
}
