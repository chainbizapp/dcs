'use client';

import { useState } from 'react';
import { workflowApi, WorkflowInstanceDto } from '@/lib/api-client';

type WorkflowAction = 'approve' | 'reject' | 'send-back' | 'submit';

interface Props {
  documentId: string;
  versionId: string;
  versionLabel: string;
  documentState: string;
  workflow: WorkflowInstanceDto | null;
  /** Bearer token for API calls */
  token: string;
  file?: { fileName: string; fileSizeBytes: number } | null;
  onActionComplete: (newState: string, message: string) => void;
}

export function ApprovalPanel({
  documentId,
  versionId,
  versionLabel,
  documentState,
  workflow,
  token,
  file,
  onActionComplete,
}: Props) {
  const [activeAction, setActiveAction] = useState<WorkflowAction | null>(null);
  const [comment,      setComment]      = useState('');
  const [reason,       setReason]       = useState('');
  const [loading,      setLoading]      = useState(false);
  const [error,        setError]        = useState<string | null>(null);

  const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

  const formatBytes = (bytes: number, decimals = 2) => {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const dm = decimals < 0 ? 0 : decimals;
    const sizes = ['Bytes', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(dm)) + ' ' + sizes[i];
  };

  const state = (documentState || '').toLowerCase();
  const canSubmit  = state === 'draft';
  const canApprove = state === 'inreview';
  const canReject  = state === 'inreview';
  const canSendBack = state === 'inreview';

  const reset = () => {
    setActiveAction(null);
    setComment('');
    setReason('');
    setError(null);
  };

  const handleSubmit = async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await workflowApi.submit(documentId, versionId, comment || undefined, token);
      reset();
      onActionComplete(result.documentState, result.message);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Submit failed');
    } finally {
      setLoading(false);
    }
  };

  const handleApprove = async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await workflowApi.approve(documentId, versionId, comment || undefined, token);
      reset();
      onActionComplete(result.documentState, result.message);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Approve failed');
    } finally {
      setLoading(false);
    }
  };

  const handleReject = async () => {
    if (!reason.trim()) {
      setError('A reason is required to reject.');
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const result = await workflowApi.reject(documentId, versionId, reason, token);
      reset();
      onActionComplete(result.documentState, result.message);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Reject failed');
    } finally {
      setLoading(false);
    }
  };

  const handleSendBack = async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await workflowApi.sendBack(documentId, versionId, comment || undefined, token);
      reset();
      onActionComplete(result.documentState, result.message);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Send back failed');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="border rounded-lg p-4 space-y-4">
      <h3 className="text-lg font-semibold">
        Workflow — {versionLabel}
      </h3>

      {/* Current state badge */}
      <div className="flex items-center gap-2">
        <span className="text-sm text-gray-500">State:</span>
        <StateBadge state={documentState} />
      </div>

      {/* Workflow step summary */}
      {workflow && (
        <WorkflowStepSummary workflow={workflow} />
      )}

      {/* Review download link */}
      {documentState === 'inreview' && file && (
        <div className="p-3 bg-blue-50 border border-blue-100 rounded text-sm">
          <p className="text-blue-800 font-medium overflow-hidden text-ellipsis mb-1">
            Review: {file.fileName}
          </p>
          <a
            href={`${API_BASE}/api/v1/documents/${documentId}/versions/${versionId}/download`}
            target="_blank"
            rel="noopener noreferrer"
            className="text-blue-600 hover:underline text-xs flex items-center gap-1"
          >
            <svg className="w-3 h-3" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 16v1a2 2 0 002 2h12a2 2 0 002-2v-1m-4-4l-4 4m0 0l-4-4m4 4V4" />
            </svg>
            Download for Review ({formatBytes(file.fileSizeBytes)})
          </a>
        </div>
      )}

      {/* Action buttons */}
      {!activeAction && (
        <div className="flex flex-wrap gap-2">
          {canSubmit && (
            <button
              onClick={() => setActiveAction('submit')}
              className="px-3 py-1.5 text-sm bg-blue-600 text-white rounded hover:bg-blue-700"
            >
              Submit for Review
            </button>
          )}
          {canApprove && (
            <button
              onClick={() => setActiveAction('approve')}
              className="px-3 py-1.5 text-sm bg-green-600 text-white rounded hover:bg-green-700"
            >
              Approve
            </button>
          )}
          {canReject && (
            <button
              onClick={() => setActiveAction('reject')}
              className="px-3 py-1.5 text-sm bg-red-600 text-white rounded hover:bg-red-700"
            >
              Reject
            </button>
          )}
          {canSendBack && (
            <button
              onClick={() => setActiveAction('send-back')}
              className="px-3 py-1.5 text-sm bg-amber-500 text-white rounded hover:bg-amber-600"
            >
              Send Back
            </button>
          )}
        </div>
      )}

      {/* Action form */}
      {activeAction && (
        <div className="border rounded p-3 space-y-3 bg-gray-50">
          <p className="font-medium capitalize">{activeAction.replace('-', ' ')}</p>

          {activeAction === 'reject' ? (
            <div>
              <label className="block text-sm font-medium mb-1">
                Reason <span className="text-red-500">*</span>
              </label>
              <textarea
                value={reason}
                onChange={e => setReason(e.target.value)}
                rows={3}
                className="w-full border rounded px-2 py-1.5 text-sm"
                placeholder="Explain why this document is being rejected..."
              />
            </div>
          ) : (
            <div>
              <label className="block text-sm font-medium mb-1">
                Comment (optional)
              </label>
              <textarea
                value={comment}
                onChange={e => setComment(e.target.value)}
                rows={3}
                className="w-full border rounded px-2 py-1.5 text-sm"
                placeholder="Add a note..."
              />
            </div>
          )}

          {error && (
            <p className="text-sm text-red-600">{error}</p>
          )}

          <div className="flex gap-2">
            <button
              onClick={
                activeAction === 'submit'   ? handleSubmit
                : activeAction === 'approve' ? handleApprove
                : activeAction === 'reject'  ? handleReject
                : handleSendBack
              }
              disabled={loading}
              className="px-3 py-1.5 text-sm bg-blue-600 text-white rounded hover:bg-blue-700 disabled:opacity-50"
            >
              {loading ? 'Please wait…' : 'Confirm'}
            </button>
            <button
              onClick={reset}
              disabled={loading}
              className="px-3 py-1.5 text-sm border rounded hover:bg-gray-100 disabled:opacity-50"
            >
              Cancel
            </button>
          </div>
        </div>
      )}
    </div>
  );
}

// ─── Sub-components ───────────────────────────────────────────────────────────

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

function WorkflowStepSummary({ workflow }: { workflow: WorkflowInstanceDto }) {
  return (
    <div className="space-y-2">
      <p className="text-sm text-gray-500">
        Workflow <span className="font-medium">{workflow.state}</span>
        {workflow.currentStepOrder != null && (
          <> · step {workflow.currentStepOrder}</>
        )}
      </p>
      <ol className="space-y-1">
        {workflow.steps.map(step => (
          <li key={step.stepOrder} className="flex items-start gap-2 text-sm">
            <StepIcon state={step.state} />
            <div>
              <span className="font-medium">{step.stepName}</span>
              <span className="text-gray-400 ml-1">({step.requiredRole} · {step.quorumType})</span>
              {step.approvals.length > 0 && (
                <ul className="mt-0.5 space-y-0.5">
                  {step.approvals.map(a => (
                    <li key={a.actorId} className="text-xs text-gray-500">
                      {a.actorDisplayName} — {a.action}
                      {a.comment && <span className="italic"> "{a.comment}"</span>}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </li>
        ))}
      </ol>
    </div>
  );
}

function StepIcon({ state }: { state?: string | null }) {
  const s = (state || '').toLowerCase();
  if (s === 'completed') return <span className="text-green-500 mt-0.5">✓</span>;
  if (s === 'active')    return <span className="text-blue-500 mt-0.5">→</span>;
  if (s === 'rejected')  return <span className="text-red-500 mt-0.5">✗</span>;
  return <span className="text-gray-300 mt-0.5">○</span>;
}
