'use client';

import { useState, useEffect, use } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi, workflowApi, DocumentDto, WorkflowInstanceDto } from '@/lib/api-client';
import { ApprovalPanel } from '@/components/documents/ApprovalPanel';
import { Header } from '@/components/shared/Header';
import { StateBadge } from '@/components/documents/StateBadge';
import { FileRow } from '@/components/documents/FileRow';
import { PDFPreviewModal } from '@/components/documents/PDFPreviewModal';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

export default function DocumentDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const router = useRouter();

  const [document, setDocument] = useState<DocumentDto | null>(null);
  const [workflow, setWorkflow] = useState<WorkflowInstanceDto | null>(null);
  const [activeVersionId, setActiveVersionId] = useState<string | null>(null);
  const [activeVersion,   setActiveVersion]   = useState<any | null>(null);
  const [actionMessage, setActionMessage] = useState<string | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [previewData, setPreviewData] = useState<{ isOpen: boolean; url: string; title: string }>({
    isOpen: false,
    url: '',
    title: '',
  });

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
          `${API_BASE}/api/v1/documents/${id}/versions`,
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

  const handleDelete = async () => {
    if (!token || !window.confirm('คุณแน่ใจหรือไม่ว่าต้องการลบเอกสารนี้? การดำเนินการนี้ไม่สามารถย้อนกลับได้')) {
      return;
    }

    try {
      await documentsApi.delete(id, token);
      router.push('/');
    } catch (e: any) {
      alert(`ไม่สามารถลบเอกสารได้: ${e.message}`);
    }
  };

  const handleDownload = async (url: string, fileName: string) => {
    try {
      const t = await acquireToken();
      const res = await fetch(url, {
        headers: { Authorization: `Bearer ${t}` }
      });
      if (!res.ok) throw new Error('Failed to download file');
      
      const blob = await res.blob();
      const blobUrl = window.URL.createObjectURL(blob);
      const link = window.document.createElement('a');
      link.href = blobUrl;
      link.download = fileName;
      window.document.body.appendChild(link);
      link.click();
      window.document.body.removeChild(link);
      window.URL.revokeObjectURL(blobUrl);
    } catch (err: any) {
      alert(`Download failed: ${err.message}`);
    }
  };

  if (loading) return <div className="p-8">Loading…</div>;
  if (error)   return <div className="p-8 text-red-600">{error}</div>;
  if (!document) return <div className="p-8">Document not found.</div>;

  return (
    <div className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token!} />
      
      {/* Sub-Header: Document Context */}
      <div className="bg-white border-b border-gray-100 px-6 py-3 shadow-sm z-0">
        <div className="max-w-7xl mx-auto flex items-center justify-between">
          <div className="flex items-center gap-4">
            <Link href="/" className="text-gray-400 hover:text-gray-600 transition-colors">
              <span className="text-lg">←</span>
            </Link>
            <div className="flex flex-col">
              <div className="flex items-center gap-2">
                <h1 className="text-sm font-bold text-gray-900">{document.title}</h1>
                <StateBadge state={document.state} />
              </div>
              <p className="text-[10px] text-gray-400 font-mono tracking-tight -mt-0.5">
                {document.documentCode}
              </p>
            </div>
          </div>
        </div>
      </div>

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
            
            {/* Custom Metadata section (for external records) */}
            {document.metadata && Object.keys(document.metadata).length > 0 && (
              <section className="bg-blue-50/50 rounded-lg border border-blue-100 p-4 space-y-3">
                <h2 className="font-semibold text-blue-800 text-sm uppercase tracking-wider">External Metadata</h2>
                <dl className="grid grid-cols-2 gap-x-4 gap-y-2 text-sm">
                  {Object.entries(document.metadata).map(([key, value]) => (
                    <div key={key} className="contents">
                      <dt className="text-blue-600/70 font-medium">{key}</dt>
                      <dd className="text-blue-900 truncate" title={value}>{value}</dd>
                    </div>
                  ))}
                </dl>
              </section>
            )}

          {/* Action buttons */}
          <div className="flex gap-2">
            <Link
              href={`/documents/${id}/upload`}
              className="text-sm px-3 py-1.5 border rounded hover:bg-gray-50 bg-white"
            >
              Upload New Version
            </Link>
            
            {/* Delete button (only for non-effective documents) */}
            {document?.state?.toLowerCase() !== 'effective' && (
              <button
                onClick={handleDelete}
                className="text-sm px-3 py-1.5 border border-red-200 text-red-600 rounded hover:bg-red-50 bg-white"
              >
                Delete Document
              </button>
            )}
          </div>
          <div className="pt-4 border-t border-gray-100 space-y-2">
            <h3 className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Files</h3>

            {/* PDF review copy */}
            {activeVersion?.file ? (
              <FileRow
                label="Review Copy (PDF)"
                file={activeVersion.file}
                downloadUrl={`${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/download`}
                colorClass="bg-blue-50 border-blue-100 text-blue-900"
                badgeClass="bg-blue-600 hover:bg-blue-700"
                hint="Immutable PDF used for review and approval"
                onPreview={async () => {
                  try {
                    const t = await acquireToken();
                    const res = await fetch(`${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/preview-url`, {
                      headers: { Authorization: `Bearer ${t}` }
                    });
                    if (!res.ok) throw new Error('Failed to get preview URL');
                    const { url } = await res.json();
                    setPreviewData({
                      isOpen: true,
                      url: url,
                      title: activeVersion.file.fileName
                    });
                  } catch (err: any) {
                    alert(err.message);
                  }
                }}
                onDownload={() => handleDownload(
                  `${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/download`,
                  activeVersion.file.objectKey ?? activeVersion.file.fileName
                )}
              />
            ) : (
              <p className="text-sm text-gray-400 italic">
                PDF will be generated automatically when submitted for review.
              </p>
            )}

            {/* Original Word source */}
            {activeVersion?.sourceFile && (
              <FileRow
                label="Source File (Word)"
                file={activeVersion.sourceFile}
                downloadUrl={`${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/download?role=source`}
                colorClass="bg-gray-50 border-gray-200 text-gray-800"
                badgeClass="bg-gray-600 hover:bg-gray-700"
                hint="Original editable file — used as basis for the next version"
                onDownload={() => handleDownload(
                  `${API_BASE}/api/v1/documents/${document.id}/versions/${activeVersion.id}/download?role=source`,
                  activeVersion.sourceFile.objectKey ?? activeVersion.sourceFile.fileName
                )}
              />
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

      <PDFPreviewModal
        isOpen={previewData.isOpen}
        onClose={() => setPreviewData(p => ({ ...p, isOpen: false }))}
        pdfUrl={previewData.url}
        title={previewData.title}
      />
    </div>
  );
}
