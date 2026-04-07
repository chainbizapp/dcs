'use client';

import { useState, useEffect } from 'react';
import { acquireToken } from '@/lib/msal-config';
import { 
  CreateDocumentPayload, 
  ConfidentialityLevel, 
  categoriesApi, 
  CategoryDto, 
  DepartmentDto, 
  departmentsApi 
} from '@/lib/api-client';

interface DocumentFormProps {
  onSubmit: (payload: CreateDocumentPayload) => Promise<void>;
  isLoading?: boolean;
  error?: string | null;
}

const CONFIDENTIALITY_LEVELS: ConfidentialityLevel[] = ['public', 'internal', 'confidential', 'restricted'];

export function DocumentForm({ onSubmit, isLoading = false, error }: DocumentFormProps) {
  const [documentCode, setDocumentCode]     = useState('');
  const [title, setTitle]                   = useState('');
  const [categoryId, setCategoryId]         = useState('');
  const [departmentId, setDepartmentId]     = useState('');
  const [confidentiality, setConfidentiality] = useState<ConfidentialityLevel>('internal');
  const [effectiveDate, setEffectiveDate]   = useState('');
  const [reviewDueDate, setReviewDueDate]   = useState('');
  const [retentionMonths, setRetentionMonths] = useState('');
  const [tags, setTags]                     = useState('');
  const [validationErrors, setValidationErrors] = useState<Record<string, string>>({});

  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [departments, setDepartments] = useState<DepartmentDto[]>([]);
  const [loadingMetadata, setLoadingMetadata] = useState(true);

  useEffect(() => {
    (async () => {
      try {
        const token = await acquireToken();
        const [catList, depList] = await Promise.all([
          categoriesApi.list(token),
          departmentsApi.list(token)
        ]);
        
        setCategories(catList);
        setDepartments(depList);
        
        if (catList.length > 0 && !categoryId) setCategoryId(catList[0].id);
        if (depList.length > 0 && !departmentId) setDepartmentId(depList[0].id);
        
      } catch (err) {
        console.error('Failed to load form metadata:', err);
      } finally {
        setLoadingMetadata(false);
      }
    })();
  }, []);

  const getCodePreview = () => {
    if (documentCode) return documentCode; // Manual override
    const cat = categories.find(c => c.id === categoryId);
    const dep = departments.find(d => d.id === departmentId);
    if (!cat || !dep) return '---';
    return `${cat.code}-${dep.code}-XXX`;
  };

  function validate(): boolean {
    const errors: Record<string, string> = {};
    if (documentCode.trim() && !/^[A-Za-z0-9\-_]+$/.test(documentCode))
      errors.documentCode = 'Only alphanumeric characters, hyphens, and underscores are allowed.';
    if (!title.trim())
      errors.title = 'Title is required.';
    if (!categoryId.trim())
      errors.categoryId = 'Category is required.';
    if (retentionMonths !== '' && (!/^\d+$/.test(retentionMonths) || parseInt(retentionMonths, 10) < 1))
      errors.retentionMonths = 'Retention must be a whole number greater than 0.';
    setValidationErrors(errors);
    return Object.keys(errors).length === 0;
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!validate()) return;

    const payload: CreateDocumentPayload = {
      documentCode: documentCode.trim() || undefined, // Send undefined if empty to trigger auto-gen
      title: title.trim(),
      categoryId: categoryId.trim(),
      departmentId: departmentId.trim(),
      confidentialityLevel: confidentiality,
      effectiveDate: effectiveDate || undefined,
      reviewDueDate: reviewDueDate || undefined,
      retentionMonths: retentionMonths ? parseInt(retentionMonths, 10) : undefined,
      tags: tags ? tags.split(',').map(t => t.trim()).filter(Boolean) : [],
    };

    await onSubmit(payload);
  }

  const field = (name: string, label: string, input: React.ReactNode) => (
    <div className="mb-4">
      <label htmlFor={name} className="block text-sm font-medium text-gray-700 mb-1">
        {label}
      </label>
      {input}
      {validationErrors[name] && (
        <p className="mt-1 text-sm text-red-600">{validationErrors[name]}</p>
      )}
    </div>
  );

  const inputClass = (name: string) =>
    `block w-full rounded-md border px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-blue-500 ${
      validationErrors[name] ? 'border-red-500' : 'border-gray-300'
    }`;

  return (
    <form onSubmit={handleSubmit} noValidate className="max-w-2xl space-y-2">
      {error && (
        <div className="rounded-md bg-red-50 p-3 text-sm text-red-700 border border-red-200">
          {error}
        </div>
      )}

      <div className="bg-blue-50 border border-blue-100 rounded-md p-3 mb-4">
        <label className="block text-xs font-semibold text-blue-800 uppercase tracking-wider mb-1">
          Generated Code Preview
        </label>
        <div className="text-lg font-mono font-bold text-blue-900">
          {getCodePreview()}
        </div>
        <p className="text-xs text-blue-600 mt-1">
          Code will be automatically assigned if the manual field below is left empty.
        </p>
      </div>

      {field('documentCode', 'Manual Document Code (Optional)', (
        <input
          id="documentCode"
          type="text"
          value={documentCode}
          onChange={e => setDocumentCode(e.target.value)}
          className={inputClass('documentCode')}
          placeholder="Leave empty for auto-generation"
          disabled={isLoading}
        />
      ))}

      {field('title', 'Title *', (
        <input
          id="title"
          type="text"
          value={title}
          onChange={e => setTitle(e.target.value)}
          className={inputClass('title')}
          placeholder="Document title"
          disabled={isLoading}
        />
      ))}

      <div className="grid grid-cols-2 gap-4">
        {field('categoryId', 'Category / Type *', (
          <select
            id="categoryId"
            value={categoryId}
            onChange={e => setCategoryId(e.target.value)}
            className={inputClass('categoryId')}
            disabled={isLoading || loadingMetadata}
          >
            {loadingMetadata ? (
              <option>Loading...</option>
            ) : categories.length === 0 ? (
              <option>No categories</option>
            ) : (
              categories.map(c => (
                <option key={c.id} value={c.id}>{c.code} - {c.name}</option>
              ))
            )}
          </select>
        ))}

        {field('departmentId', 'Department / System *', (
          <select
            id="departmentId"
            value={departmentId}
            onChange={e => setDepartmentId(e.target.value)}
            className={inputClass('departmentId')}
            disabled={isLoading || loadingMetadata}
          >
            {loadingMetadata ? (
              <option>Loading...</option>
            ) : departments.length === 0 ? (
              <option>No departments</option>
            ) : (
              departments.map(d => (
                <option key={d.id} value={d.id}>{d.code} - {d.name}</option>
              ))
            )}
          </select>
        ))}
      </div>

      {field('confidentiality', 'Confidentiality Level', (
        <select
          id="confidentiality"
          value={confidentiality}
          onChange={e => setConfidentiality(e.target.value as ConfidentialityLevel)}
          className="block w-full rounded-md border border-gray-300 px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
          disabled={isLoading}
        >
          {CONFIDENTIALITY_LEVELS.map(l => (
            <option key={l} value={l}>{l.charAt(0).toUpperCase() + l.slice(1)}</option>
          ))}
        </select>
      ))}

      <div className="grid grid-cols-2 gap-4">
        {field('effectiveDate', 'Effective Date', (
          <input
            id="effectiveDate"
            type="date"
            value={effectiveDate}
            onChange={e => setEffectiveDate(e.target.value)}
            className={inputClass('effectiveDate')}
            disabled={isLoading}
          />
        ))}
        {field('reviewDueDate', 'Review Due Date', (
          <input
            id="reviewDueDate"
            type="date"
            value={reviewDueDate}
            onChange={e => setReviewDueDate(e.target.value)}
            className={inputClass('reviewDueDate')}
            disabled={isLoading}
          />
        ))}
      </div>

      {field('retentionMonths', 'Retention (months)', (
        <input
          id="retentionMonths"
          type="text"
          inputMode="numeric"
          value={retentionMonths}
          onChange={e => setRetentionMonths(e.target.value)}
          className={inputClass('retentionMonths')}
          placeholder="e.g. 84"
          disabled={isLoading}
        />
      ))}

      {field('tags', 'Tags (comma-separated)', (
        <input
          id="tags"
          type="text"
          value={tags}
          onChange={e => setTags(e.target.value)}
          className={inputClass('tags')}
          placeholder="policy, security, iso27001"
          disabled={isLoading}
        />
      ))}

      <div className="pt-2">
        <button
          type="submit"
          disabled={isLoading}
          className="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {isLoading ? 'Creating…' : 'Create Document'}
        </button>
      </div>
    </form>
  );
}
