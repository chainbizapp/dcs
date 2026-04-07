'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { Header } from '@/components/shared/Header';
import { acquireToken } from '@/lib/msal-config';

const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000';

// ─── Types ───────────────────────────────────────────────────────────────────

interface RoleDto { id: string; name: string; }

interface StepDto {
  id: string;
  stepOrder: number;
  name: string;
  requiredRoleId: string;
  requiredRoleName: string;
  quorumType: 'Unanimous' | 'AnyOne';
}

interface TemplateDto {
  id: string;
  name: string;
  description: string | null;
  steps: StepDto[];
}

interface StepForm {
  key: number;        // local React key (not persisted)
  stepOrder: number;
  name: string;
  requiredRoleId: string;
  quorumType: 'Unanimous' | 'AnyOne';
}

// ─── Helpers ─────────────────────────────────────────────────────────────────

let _keyCounter = 0;
const nextKey = () => ++_keyCounter;

function emptyStep(order: number): StepForm {
  return { key: nextKey(), stepOrder: order, name: '', requiredRoleId: '', quorumType: 'Unanimous' };
}

function stepsFromDto(steps: StepDto[]): StepForm[] {
  return steps.map(s => ({
    key: nextKey(),
    stepOrder: s.stepOrder,
    name: s.name,
    requiredRoleId: s.requiredRoleId,
    quorumType: s.quorumType,
  }));
}

// ─── Step editor row ─────────────────────────────────────────────────────────

function StepRow({
  step, index, roles, onChange, onRemove, canRemove,
}: {
  step: StepForm;
  index: number;
  roles: RoleDto[];
  onChange: (patch: Partial<StepForm>) => void;
  onRemove: () => void;
  canRemove: boolean;
}) {
  const inputCls = 'w-full border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500';
  return (
    <div className="grid grid-cols-[40px_1fr_1fr_120px_36px] gap-2 items-start">
      <div className="pt-2 text-center text-xs font-bold text-gray-400">{index + 1}</div>

      <div>
        <label className="block text-[10px] font-medium text-gray-500 mb-1">Step name *</label>
        <input
          value={step.name}
          onChange={e => onChange({ name: e.target.value })}
          className={inputCls}
          placeholder="e.g. Department Review"
        />
      </div>

      <div>
        <label className="block text-[10px] font-medium text-gray-500 mb-1">Required role *</label>
        <select
          value={step.requiredRoleId}
          onChange={e => onChange({ requiredRoleId: e.target.value })}
          className={inputCls}
        >
          <option value="">Select role…</option>
          {roles.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
        </select>
      </div>

      <div>
        <label className="block text-[10px] font-medium text-gray-500 mb-1">Quorum</label>
        <select
          value={step.quorumType}
          onChange={e => onChange({ quorumType: e.target.value as 'Unanimous' | 'AnyOne' })}
          className={inputCls}
        >
          <option value="Unanimous">All must approve</option>
          <option value="AnyOne">Any one approver</option>
        </select>
      </div>

      <div className="pt-6">
        <button
          type="button"
          onClick={onRemove}
          disabled={!canRemove}
          className="w-9 h-9 flex items-center justify-center rounded-md text-gray-400 hover:text-red-500 hover:bg-red-50 disabled:opacity-30 disabled:cursor-not-allowed transition-colors"
          title="Remove step"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>
    </div>
  );
}

// ─── Modal ────────────────────────────────────────────────────────────────────

function TemplateModal({
  template,
  roles,
  token,
  onClose,
  onSaved,
}: {
  template: TemplateDto | null;  // null = create mode
  roles: RoleDto[];
  token: string;
  onClose: () => void;
  onSaved: () => void;
}) {
  const isEdit = template !== null;
  const [name, setName]               = useState(template?.name ?? '');
  const [description, setDescription] = useState(template?.description ?? '');
  const [steps, setSteps]             = useState<StepForm[]>(
    template ? stepsFromDto(template.steps) : [emptyStep(1)],
  );
  const [saving, setSaving] = useState(false);
  const [error, setError]   = useState<string | null>(null);

  const updateStep = (idx: number, patch: Partial<StepForm>) =>
    setSteps(prev => prev.map((s, i) => i === idx ? { ...s, ...patch } : s));

  const removeStep = (idx: number) =>
    setSteps(prev => {
      const next = prev.filter((_, i) => i !== idx);
      return next.map((s, i) => ({ ...s, stepOrder: i + 1 }));
    });

  const addStep = () =>
    setSteps(prev => [...prev, emptyStep(prev.length + 1)]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) { setError('Name is required.'); return; }
    if (steps.length === 0) { setError('At least one step is required.'); return; }
    for (const s of steps) {
      if (!s.name.trim() || !s.requiredRoleId) {
        setError('All steps must have a name and a required role.'); return;
      }
    }

    setSaving(true);
    setError(null);
    try {
      const body = {
        name: name.trim(),
        description: description.trim() || null,
        steps: steps.map((s, i) => ({
          stepOrder:      i + 1,
          name:           s.name.trim(),
          requiredRoleId: s.requiredRoleId,
          quorumType:     s.quorumType,
        })),
      };

      const url    = isEdit
        ? `${API_BASE}/api/v1/admin/workflow-templates/${template.id}`
        : `${API_BASE}/api/v1/admin/workflow-templates`;
      const method = isEdit ? 'PATCH' : 'POST';

      const res = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body:    JSON.stringify(body),
      });

      if (!res.ok) throw new Error(await res.text());
      onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
      <div className="bg-white rounded-xl shadow-2xl w-full max-w-2xl max-h-[90vh] flex flex-col">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-gray-100">
          <h2 className="font-bold text-gray-900">
            {isEdit ? 'Edit Workflow Template' : 'New Workflow Template'}
          </h2>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 transition-colors">
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        {/* Body */}
        <form onSubmit={handleSubmit} noValidate className="flex-1 overflow-y-auto">
          <div className="px-6 py-5 space-y-5">
            {error && (
              <div className="rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
            )}

            <div className="grid grid-cols-2 gap-4">
              <div className="col-span-2">
                <label className="block text-xs font-medium text-gray-600 mb-1">Template name *</label>
                <input
                  value={name}
                  onChange={e => setName(e.target.value)}
                  className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                  placeholder="e.g. Standard Document Approval"
                />
              </div>
              <div className="col-span-2">
                <label className="block text-xs font-medium text-gray-600 mb-1">Description</label>
                <input
                  value={description}
                  onChange={e => setDescription(e.target.value)}
                  className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                  placeholder="Optional description"
                />
              </div>
            </div>

            {/* Steps */}
            <div>
              <div className="flex items-center justify-between mb-3">
                <h3 className="text-sm font-semibold text-gray-700">Approval Steps</h3>
                <button
                  type="button"
                  onClick={addStep}
                  className="text-xs text-blue-600 hover:text-blue-800 font-medium flex items-center gap-1"
                >
                  <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                    <path strokeLinecap="round" strokeLinejoin="round" d="M12 4v16m8-8H4" />
                  </svg>
                  Add step
                </button>
              </div>

              <div className="space-y-3">
                {steps.map((s, i) => (
                  <StepRow
                    key={s.key}
                    step={s}
                    index={i}
                    roles={roles}
                    onChange={patch => updateStep(i, patch)}
                    onRemove={() => removeStep(i)}
                    canRemove={steps.length > 1}
                  />
                ))}
              </div>

              {steps.length === 0 && (
                <p className="text-sm text-gray-400 text-center py-4">No steps added yet.</p>
              )}
            </div>
          </div>

          {/* Footer */}
          <div className="px-6 py-4 border-t border-gray-100 flex justify-end gap-3 bg-gray-50">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 text-sm font-medium text-gray-700 bg-white border border-gray-300 rounded-md hover:bg-gray-50"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={saving}
              className="px-4 py-2 text-sm font-semibold text-white bg-blue-600 rounded-md hover:bg-blue-700 disabled:opacity-50"
            >
              {saving ? 'Saving…' : isEdit ? 'Save changes' : 'Create template'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

// ─── Main page ────────────────────────────────────────────────────────────────

export default function AdminWorkflowsPage() {
  const [token, setToken]         = useState('');
  const [templates, setTemplates] = useState<TemplateDto[]>([]);
  const [roles, setRoles]         = useState<RoleDto[]>([]);
  const [loading, setLoading]     = useState(true);
  const [error, setError]         = useState<string | null>(null);

  const [modalTemplate, setModalTemplate] = useState<TemplateDto | null | undefined>(undefined);
  // undefined = closed, null = create mode, TemplateDto = edit mode

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const t = await acquireToken();
      setToken(t);
      const [tRes, rRes] = await Promise.all([
        fetch(`${API_BASE}/api/v1/admin/workflow-templates`, { headers: { Authorization: `Bearer ${t}` } }),
        fetch(`${API_BASE}/api/v1/admin/roles`,              { headers: { Authorization: `Bearer ${t}` } }),
      ]);
      if (!tRes.ok) throw new Error(`Failed to load templates: ${tRes.status}`);
      if (!rRes.ok) throw new Error(`Failed to load roles: ${rRes.status}`);
      setTemplates(await tRes.json());
      setRoles(await rRes.json());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  const handleDelete = async (id: string, name: string) => {
    if (!confirm(`Delete workflow template "${name}"?\nThis cannot be undone.`)) return;
    try {
      const t = await acquireToken();
      const res = await fetch(`${API_BASE}/api/v1/admin/workflow-templates/${id}`, {
        method:  'DELETE',
        headers: { Authorization: `Bearer ${t}` },
      });
      if (!res.ok) throw new Error(await res.text());
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed');
    }
  };

  const quorumLabel = (q: string) => q === 'AnyOne' ? 'Any one' : 'All';

  return (
    <main className="min-h-screen bg-gray-50 flex flex-col">
      <Header token={token} />

      {/* Sub-header */}
      <div className="bg-white border-b border-gray-100 px-6 py-3 shadow-sm">
        <div className="max-w-5xl mx-auto flex items-center justify-between">
          <div className="flex items-center gap-3">
            <Link href="/admin" className="text-gray-400 hover:text-gray-600 transition-colors">
              <span className="text-lg">←</span>
            </Link>
            <div>
              <h1 className="text-sm font-bold text-gray-900 leading-tight">Workflow Templates</h1>
              <p className="text-[10px] text-gray-400 uppercase tracking-tight font-semibold">Administration</p>
            </div>
          </div>
          <button
            onClick={() => setModalTemplate(null)}
            className="flex items-center gap-2 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
              <path strokeLinecap="round" strokeLinejoin="round" d="M12 4v16m8-8H4" />
            </svg>
            New Template
          </button>
        </div>
      </div>

      <div className="max-w-5xl mx-auto px-6 py-8 w-full">
        {error && (
          <div className="mb-6 rounded-md bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">{error}</div>
        )}

        {loading ? (
          <div className="bg-white rounded-lg border border-gray-200 p-8 text-center text-sm text-gray-400">
            Loading…
          </div>
        ) : templates.length === 0 ? (
          <div className="bg-white rounded-lg border border-gray-200 p-12 text-center">
            <div className="w-12 h-12 rounded-full bg-gray-100 flex items-center justify-center mx-auto mb-4">
              <svg className="w-6 h-6 text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5}
                  d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
              </svg>
            </div>
            <p className="text-sm font-medium text-gray-600">No workflow templates yet</p>
            <p className="text-xs text-gray-400 mt-1">Create your first template to define approval processes.</p>
          </div>
        ) : (
          <div className="space-y-4">
            {templates.map(t => (
              <div key={t.id} className="bg-white rounded-lg border border-gray-200 overflow-hidden">
                {/* Template header */}
                <div className="flex items-start justify-between px-5 py-4 border-b border-gray-50">
                  <div>
                    <p className="font-semibold text-gray-900">{t.name}</p>
                    {t.description && (
                      <p className="text-xs text-gray-500 mt-0.5">{t.description}</p>
                    )}
                    <p className="text-[11px] text-gray-400 mt-1">
                      {t.steps.length} step{t.steps.length !== 1 ? 's' : ''}
                    </p>
                  </div>
                  <div className="flex items-center gap-2 shrink-0 ml-4">
                    <button
                      onClick={() => setModalTemplate(t)}
                      className="px-3 py-1.5 text-xs font-medium text-gray-700 bg-gray-50 border border-gray-200 rounded-md hover:bg-gray-100 transition-colors"
                    >
                      Edit
                    </button>
                    <button
                      onClick={() => handleDelete(t.id, t.name)}
                      className="px-3 py-1.5 text-xs font-medium text-red-600 bg-red-50 border border-red-100 rounded-md hover:bg-red-100 transition-colors"
                    >
                      Delete
                    </button>
                  </div>
                </div>

                {/* Steps */}
                {t.steps.length > 0 && (
                  <div className="px-5 py-3">
                    <div className="flex items-center gap-2 flex-wrap">
                      {t.steps.map((s, idx) => (
                        <div key={s.id} className="flex items-center gap-2">
                          <div className="flex items-center gap-2 bg-gray-50 border border-gray-200 rounded-lg px-3 py-2">
                            <span className="w-5 h-5 rounded-full bg-blue-100 text-blue-700 text-[10px] font-bold flex items-center justify-center shrink-0">
                              {s.stepOrder}
                            </span>
                            <div>
                              <p className="text-xs font-medium text-gray-800 leading-tight">{s.name}</p>
                              <p className="text-[10px] text-gray-400 leading-tight">
                                {s.requiredRoleName} · {quorumLabel(s.quorumType)}
                              </p>
                            </div>
                          </div>
                          {idx < t.steps.length - 1 && (
                            <svg className="w-4 h-4 text-gray-300 shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                              <path strokeLinecap="round" strokeLinejoin="round" d="M9 5l7 7-7 7" />
                            </svg>
                          )}
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Modal */}
      {modalTemplate !== undefined && (
        <TemplateModal
          template={modalTemplate}
          roles={roles}
          token={token}
          onClose={() => setModalTemplate(undefined)}
          onSaved={() => { setModalTemplate(undefined); load(); }}
        />
      )}
    </main>
  );
}
