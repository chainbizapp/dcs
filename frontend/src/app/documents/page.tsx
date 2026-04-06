'use client';

import { useState, useEffect, useCallback } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi, DocumentSummaryDto, PaginatedResult } from '@/lib/api-client';
import { DocumentList } from '@/components/documents/DocumentList';
import { FilterPanel, DocumentFilters } from '@/components/shared/FilterPanel';
import { SearchBar } from '@/components/shared/SearchBar';
import { Pagination } from '@/components/shared/Pagination';

const DEFAULT_FILTERS: DocumentFilters = {
  q: '',
  state: '',
  confidentialityLevel: '',
  sortBy: 'updatedAt',
  sortDir: 'desc',
};

export default function DocumentsPage() {
  const router       = useRouter();
  const searchParams = useSearchParams();

  const [filters, setFilters] = useState<DocumentFilters>(() => ({
    q:                    searchParams.get('q')                    ?? '',
    state:                searchParams.get('state')                ?? '',
    confidentialityLevel: searchParams.get('confidentialityLevel') ?? '',
    sortBy:               searchParams.get('sortBy')               ?? 'updatedAt',
    sortDir:              searchParams.get('sortDir')              ?? 'desc',
  }));
  const [page,    setPage]    = useState(() => Number(searchParams.get('page') ?? 1));
  const [result,  setResult]  = useState<PaginatedResult<DocumentSummaryDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error,   setError]   = useState<string | null>(null);

  const fetchDocuments = useCallback(async (f: DocumentFilters, p: number) => {
    setLoading(true);
    setError(null);
    try {
      const params: Record<string, string | number | undefined> = {
        page:   p,
        pageSize: 25,
        sortBy: f.sortBy,
        sortDir: f.sortDir,
      };
      if (f.q)                    params.q                    = f.q;
      if (f.state)                params.state                = f.state;
      if (f.confidentialityLevel) params.confidentialityLevel = f.confidentialityLevel;

      const token = await acquireToken();
      const data = await documentsApi.list(params, token);
      setResult(data);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load documents');
    } finally {
      setLoading(false);
    }
  }, []);

  // Sync URL search params when filters or page change
  useEffect(() => {
    const qs = new URLSearchParams();
    if (filters.q)                    qs.set('q', filters.q);
    if (filters.state)                qs.set('state', filters.state);
    if (filters.confidentialityLevel) qs.set('confidentialityLevel', filters.confidentialityLevel);
    if (filters.sortBy !== 'updatedAt') qs.set('sortBy', filters.sortBy);
    if (filters.sortDir !== 'desc')     qs.set('sortDir', filters.sortDir);
    if (page > 1)                       qs.set('page', String(page));

    const search = qs.toString();
    router.replace(search ? `?${search}` : '/documents', { scroll: false });

    fetchDocuments(filters, page);
  }, [filters, page, fetchDocuments, router]);

  const handleFilterChange = (partial: Partial<DocumentFilters>) => {
    setFilters(prev => ({ ...prev, ...partial }));
    setPage(1);
  };

  const handleReset = () => {
    setFilters(DEFAULT_FILTERS);
    setPage(1);
  };

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Header */}
      <header className="bg-white border-b px-6 py-4 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <Link href="/" className="text-gray-400 hover:text-gray-600">← Home</Link>
          <h1 className="text-lg font-semibold text-gray-900">Documents</h1>
          {result && (
            <span className="text-sm text-gray-500">
              {result.totalCount.toLocaleString()} document{result.totalCount !== 1 ? 's' : ''}
            </span>
          )}
        </div>
        <Link
          href="/documents/new"
          className="px-3 py-1.5 text-sm bg-blue-600 text-white rounded hover:bg-blue-700"
        >
          + New Document
        </Link>
      </header>

      <main className="max-w-7xl mx-auto px-6 py-6 grid grid-cols-1 lg:grid-cols-4 gap-6">
        {/* Sidebar: filters */}
        <aside className="lg:col-span-1 space-y-4">
          <FilterPanel
            filters={filters}
            onChange={handleFilterChange}
            onReset={handleReset}
          />
        </aside>

        {/* Main: search + list */}
        <div className="lg:col-span-3 space-y-4">
          <SearchBar
            value={filters.q}
            onChange={q => handleFilterChange({ q })}
            placeholder="Search by title or document code…"
            autoFocus
          />

          {error && (
            <div className="p-3 bg-red-50 border border-red-200 rounded text-sm text-red-700">
              {error}
            </div>
          )}

          <DocumentList
            documents={result?.items ?? []}
            loading={loading}
          />

          {result && result.totalPages > 1 && (
            <Pagination
              page={result.page}
              totalPages={result.totalPages}
              hasNextPage={result.hasNextPage}
              hasPreviousPage={result.hasPreviousPage}
              onPageChange={setPage}
              className="mt-4"
            />
          )}
        </div>
      </main>
    </div>
  );
}
