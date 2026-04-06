'use client';

import { useState, useEffect, use } from 'react';
import Link from 'next/link';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi, workflowApi, DocumentDto, WorkflowInstanceDto } from '@/lib/api-client';
import { ApprovalPanel } from '@/components/documents/ApprovalPanel';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

export default function DocumentDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);

  const [document, setDocument] = useState<DocumentDto | null>(null);
  const [workflow, setWorkflow] = useState<WorkflowInstanceDto | null>(null);
  const [activeVersionId, setActiveVersionId] = useState<string | null>(null);
  const [activeVersion,   setActiveVersion]   = useState<any | null>(null);
  const [actionMessage, setActionMessage] = useState<string | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    (async () => {
      setLoading(true);
      try {
        const t = await acquireToken();
        setToken(t);
        const doc = await documentsApi.getById(id, t);
        setDocument(doc);

        // Load versions to find the active/latest version for workflow
        const versionsRes = await fetch(
          `${process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000'}/api/v1/documents/${id}/versions`,
          { headers: { Authorization: `Bearer ${t}` } }
        );
        if (versionsRes.ok) {
          const versions: { items: Array<{ id: string; state: string }> } = await versionsRes.json();
          const active = versions.items?.find(v =>
            ['inreview', 'draft', 'approved'].includes((v.state || '').toLowerCase())
          );
          if (active) {
            setActiveVersionId(active.id);
            setActiveVersion(active);
            const wf = await workflowApi.getWorkflow(id, active.id, t);
            setWorkflow(wf);
          }
        }
      } catch (e) {
        setError(e instanceof Error ? e.message : 'Failed to load document');
      } finally {
        setLoading(false);
      }
    })();
  }, [id, acquireToken]);

  const handleActionComplete = async (newState: string, message: string) => {
    setDocument(prev => prev ? { ...prev, state: newState as DocumentDto['state'] } : prev);
    setActionMessage(message);
    // Reload workflow state
    if (activeVersionId) {
      const t = await acquireToken();
      workflowApi.getWorkflow(id, activeVersionId, t).then(setWorkflow);
    }
  };

  if (loading) return <div className="p-8">Loading…</div>;
  if (error)   return <div className="p-8 text-red-600">{error}</div>;
  if (!document) return <div className="p-8">Document not found.</div>;

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Header */}
      <header className="bg-white border-b px-6 py-4 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <Link href="/" className="text-gray-400 hover:text-gray-600">← Back</Link>
          <h1 className="text-lg font-semibold text-gray-900">{document.title}</h1>
          <StateBadge state={document.state} />
        </div>
        <span className="text-sm text-gray-400">{document.documentCode}</span>
      </header>

      {/* Action message */}
      {actionMessage && (
        <div className="mx-6 mt-4 p-3 bg-green-50 border border-green-200 rounded text-sm text-green-800">
          {actionMessage}
          <button
            onClick={() => setActionMessage(null)}
            className="float-right text-green-600 hover:text-green-800"
          >
            ✕
          </button>
        </div>
      )}

      <main className="max-w-5xl mx-auto p-6 grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Left: Document metadata */}
        <div className="lg:col-span-2 space-y-6">
          <section className="bg-white rounded-lg border p-4 space-y-3">
            <h2 className="font-semibold text-gray-700">Document Details</h2>
            <dl className="grid grid-cols-2 gap-x-4 gap-y-2 text-sm">
              <dt className="text-gray-500">Code</dt>
              <dd className="font-mono">{document.documentCode}</dd>
              <dt className="text-gray-500">Title</dt>
              <dd>{document.title}</dd>
              <dt className="text-gray-500">Owner</dt>
              <dd>{document.ownerDisplayName}</dd>
              <dt className="text-gray-500">Category</dt>
              <dd>{document.categoryName}</dd>
              {document.departmentName && (
                <>
                  <dt className="text-gray-500">Department</dt>
                  <dd>{document.departmentName}</dd>
                </>
              )}
              <dt className="text-gray-500">Confidentiality</dt>
              <dd className="capitalize">{document.confidentialityLevel}</dd>
              {document.effectiveDate && (
                <>
                  <dt className="text-gray-500">Effective Date</dt>
                  <dd>{new Date(document.effectiveDate).toLocaleDateString()}</dd>
                </>
              )}
              {document.reviewDueDate && (
                <>
                  <dt className="text-gray-500">Review Due</dt>
                  <dd>{new Date(document.reviewDueDate).toLocaleDateString()}</dd>
                </>
              )}
            </dl>
            {document.tags?.length > 0 && (
              <div className="flex flex-wrap gap-1 pt-1">
                {document.tags.map(tag => (
                  <span key={tag} className="text-xs bg-gray-100 text-gray-600 px-2 py-0.5 rounded">
                    {tag}
                  </span>
                ))}
              </div>
            )}
          </section>

          {/* Upload new version link */}
          <div className="flex gap-2">
            <Link
              href={`/documents/${id}/upload`}
              className="text-sm px-3 py-1.5 border rounded hover:bg-gray-50"
            >
              Upload New Version
            </Link>
          </div>
          <div className="pt-4 border-t border-gray-100">
            <h3 className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Primary File</h3>
            {activeVersion?.file ? (
              <div className="flex items-center gap-3 p-3 bg-blue-50 border border-blue-100 rounded-md">
                <div className="flex-1 min-w-0">
                  <p className="text-sm font-medium text-blue-900 truncate" title={activeVersion.file.fileName}>
                    {activeVersion.file.fileName}
                  </p>
                  <p className="text-xs text-blue-600">
                    {formatBytes(activeVersion.file.fileSizeBytes)} · v{activeVersion.versionLabel}
                  </p>
                </div>
                <a
                  href={`${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/download`}
                  className="px-3 py-1 bg-blue-600 text-white text-xs font-semibold rounded hover:bg-blue-700 transition-colors"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  Download
                </a>
              </div>
            ) : (
              <p className="text-sm text-gray-400 italic">No file uploaded for current version</p>
            )}
          </div>
        </div>

        {/* Right: Approval panel */}
        <div className="lg:col-span-1">
          {activeVersionId ? (
            <ApprovalPanel
              documentId={id}
              versionId={activeVersionId}
              versionLabel={document.versionLabel ?? 'v?'}
              documentState={document.state}
              workflow={workflow}
              token={token!}
              file={document.activeVersion?.file}
              onActionComplete={handleActionComplete}
            />
          ) : (
            <div className="border rounded-lg p-4 text-sm text-gray-500">
              No active version for workflow actions.
            </div>
          )}
        </div>
      </main>
    </div>
  );
}

function StateBadge({ state }: { state?: string | null }) {
  if (!state) return null;
  const s = state.toLowerCase();
  const colour =
    s === 'draft'     ? 'bg-gray-100 text-gray-700' :
    s === 'inreview'  ? 'bg-yellow-100 text-yellow-800' :
    s === 'approved'  ? 'bg-blue-100 text-blue-800' :
    s === 'effective' ? 'bg-green-100 text-green-800' :
    s === 'rejected'  ? 'bg-red-100 text-red-800' :
    s === 'obsolete'  ? 'bg-purple-100 text-purple-800' :
    'bg-gray-100 text-gray-600';

  return (
    <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${colour}`}>
      {state}
    </span>
  );
}

function formatBytes(bytes: number): string {
  if (bytes < 1024)        return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
