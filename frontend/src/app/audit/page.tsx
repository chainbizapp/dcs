'use client';

import { useState, useEffect, useCallback } from 'react';
import Link from 'next/link';
import { auditApi, AuditLogEntryDto, AuditLogFilters } from '@/lib/api-client';
import { AuditLogTable } from '@/components/audit/AuditLogTable';
import { Pagination } from '@/components/shared/Pagination';

const DEV_TOKEN  = 'dev-token';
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
        const data = await auditApi.list(buildFilters(), DEV_TOKEN);
        if (!cancelled) {
          setEntries(data.items ?? []);
          setTotalCount(data.totalCount ?? 0);
        }
      } catch (e) {
        if (!cancelled) setError(e instanceof Error ? e.message : 'Failed to load audit log');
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

  const exportFilters: AuditLogFilters = {
    documentId:   documentId   || undefined,
    actorId:      actorId      || undefined,
    actionType:   actionType   || undefined,
    resourceType: resourceType || undefined,
    from:         from         || undefined,
    to:           to           || undefined,
  };

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Header */}
      <header className="bg-white border-b px-6 py-4 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <Link href="/documents" className="text-gray-400 hover:text-gray-600">← Documents</Link>
          <h1 className="text-lg font-semibold text-gray-900">Audit Log</h1>
        </div>
        <a
          href={`${API_BASE}/api/v1/audit/export?${new URLSearchParams(
            Object.fromEntries(
              Object.entries(exportFilters).filter(([, v]) => v !== undefined).map(([k, v]) => [k, String(v)])
            )
          ).toString()}`}
          className="text-sm bg-white border border-gray-300 text-gray-700 px-3 py-1.5 rounded hover:bg-gray-50"
          download
        >
          Export CSV
        </a>
      </header>

      <main className="max-w-7xl mx-auto px-6 py-6">
        {/* Filters */}
        <div className="bg-white border rounded-lg p-4 mb-4">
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
          <div className="p-3 mb-4 bg-red-50 border border-red-200 rounded text-sm text-red-700">
            {error}
          </div>
        )}

        {/* Summary */}
        <div className="flex items-center justify-between mb-3">
          <p className="text-sm text-gray-500">
            {loading ? 'Loading…' : `${totalCount.toLocaleString()} entries`}
          </p>
        </div>

        <AuditLogTable entries={entries} loading={loading} />

        {!loading && totalCount > PAGE_SIZE && (
          <div className="mt-4">
            <Pagination
              page={page}
              totalPages={Math.ceil(totalCount / PAGE_SIZE)}
              hasNextPage={page < Math.ceil(totalCount / PAGE_SIZE)}
              hasPreviousPage={page > 1}
              onPageChange={setPage}
            />
          </div>
        )}
      </main>
    </div>
  );
}
