'use client';

import { useState, useEffect, useCallback } from 'react';
import Link from 'next/link';
import { auditApi, AuditLogEntryDto, AuditLogFilters } from '@/lib/api-client';
import { AuditLogTable } from '@/components/audit/AuditLogTable';
import { Pagination } from '@/components/shared/Pagination';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';

const API_BASE   = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';
const PAGE_SIZE  = 50;

const ACTION_TYPES = [
  'DOCUMENT_CREATED', 'DOCUMENT_METADATA_UPDATED', 'VERSION_UPLOADED',
  'DOCUMENT_SUBMITTED', 'DOCUMENT_APPROVED', 'DOCUMENT_REJECTED',
  'DOCUMENT_SENT_BACK', 'DOCUMENT_MARKED_EFFECTIVE', 'DOCUMENT_MARKED_OBSOLETE',
  'FILE_DOWNLOADED', 'USER_ROLE_ASSIGNED', 'USER_ROLE_REMOVED',
  'REVIEW_REMINDER_SENT', 'SYSTEM_SETTING_CHANGED',
];

export default function AuditLogPage() {
  const [entries,    setEntries]    = useState<AuditLogEntryDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page,       setPage]       = useState(1);
  const [token,      setToken]      = useState('');
  const [loading,    setLoading]    = useState(true);
  const [error,      setError]      = useState<string | null>(null);

  const [documentId,   setDocumentId]   = useState('');
  const [actorId,      setActorId]      = useState('');
  const [actionType,   setActionType]   = useState('');
  const [resourceType, setResourceType] = useState('');
  const [from,         setFrom]         = useState('');
  const [to,           setTo]           = useState('');

  const buildFilters = useCallback((): AuditLogFilters => ({
    documentId:   documentId   || undefined,
    actorId:      actorId      || undefined,
    actionType:   actionType   || undefined,
    resourceType: resourceType || undefined,
    from:         from         || undefined,
    to:           to           || undefined,
    page,
    pageSize: PAGE_SIZE,
  }), [documentId, actorId, actionType, resourceType, from, to, page]);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    (async () => {
      try {
        const t = await acquireToken();
        if (cancelled) return;
        setToken(t);
        const result = await auditApi.list(buildFilters(), t);
        if (cancelled) return;
        setEntries(result.items ?? []);
        setTotalCount(result.totalCount ?? 0);
      } catch (err) {
        if (cancelled) return;
        setError(err instanceof Error ? err.message : 'Failed to load audit logs');
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => { cancelled = true; };
  }, [buildFilters]);

  function handleFilterReset() {
    setDocumentId('');
    setActorId('');
    setActionType('');
    setResourceType('');
    setFrom('');
    setTo('');
    setPage(1);
  }

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

      <div className="max-w-7xl mx-auto px-6 py-8 w-full flex-1">
        {/* Header Section */}
        <div className="flex items-center justify-between mb-8">
          <div>
            <h1 className="text-2xl font-bold text-gray-900">Audit Log</h1>
            <p className="text-sm text-gray-500">Track all system activities and document metadata changes</p>
          </div>
          <div className="flex gap-2">
            <a
              href={`${API_BASE}/api/v1/audit/export?${new URLSearchParams(
                Object.entries(buildFilters())
                  .filter(([, v]) => v !== undefined)
                  .map(([k, v]) => [k, String(v)])
              ).toString()}&access_token=${token}`}
              className="px-4 py-2 bg-white border border-gray-300 rounded-md text-sm font-medium text-gray-700 hover:bg-gray-50 transition-colors shadow-sm"
              target="_blank"
              rel="noopener noreferrer"
            >
              Export CSV
            </a>
          </div>
        </div>

        {/* Filters */}
        <div className="bg-white border rounded-lg p-4 mb-6 shadow-sm">
          <div className="grid grid-cols-2 gap-3 md:grid-cols-3 lg:grid-cols-6 mb-3">
            <input
              type="text"
              placeholder="Document ID (UUID)"
              value={documentId}
              onChange={e => { setDocumentId(e.target.value); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            />
            <input
              type="text"
              placeholder="Actor ID (UUID)"
              value={actorId}
              onChange={e => { setActorId(e.target.value); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            />
            <select
              value={actionType}
              onChange={e => { setActionType(e.target.value); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            >
              <option value="">All Actions</option>
              {ACTION_TYPES.map(a => <option key={a} value={a}>{a}</option>)}
            </select>
            <input
              type="text"
              placeholder="Resource Type"
              value={resourceType}
              onChange={e => { setResourceType(e.target.value); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            />
            <input
              type="datetime-local"
              value={from}
              onChange={e => { setFrom(e.target.value ? new Date(e.target.value).toISOString() : ''); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            />
            <input
              type="datetime-local"
              value={to}
              onChange={e => { setTo(e.target.value ? new Date(e.target.value).toISOString() : ''); setPage(1); }}
              className="border rounded px-2 py-1.5 text-sm"
            />
          </div>
          <button
            onClick={handleFilterReset}
            className="text-xs text-gray-500 hover:text-gray-700 underline"
          >
            Reset filters
          </button>
        </div>

        {error && (
          <div className="p-4 mb-6 bg-red-50 border border-red-200 rounded-lg text-sm text-red-700">
            {error}
          </div>
        )}

        {/* Summary & Table */}
        <div className="flex items-center justify-between mb-4">
          <p className="text-sm text-gray-500 font-medium">
            {loading ? 'Fetching logs…' : `Showing ${entries.length} of ${totalCount.toLocaleString()} entries`}
          </p>
        </div>

        <div className="bg-white rounded-lg border shadow-sm overflow-hidden">
          <AuditLogTable entries={entries} loading={loading} />
        </div>

        {!loading && totalCount > PAGE_SIZE && (
          <div className="mt-8">
            <Pagination
              page={page}
              totalPages={Math.ceil(totalCount / PAGE_SIZE)}
              hasNextPage={page < Math.ceil(totalCount / PAGE_SIZE)}
              hasPreviousPage={page > 1}
              onPageChange={setPage}
            />
          </div>
        )}
      </div>
    </main>
  );
}
