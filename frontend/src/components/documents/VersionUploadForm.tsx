'use client';

import { useRef, useState } from 'react';
import type { DocumentVersionDto } from '@/lib/api-client';

interface VersionUploadFormProps {
  documentId: string;
  onUpload: (
    file: File,
    versionType: 'major' | 'minor',
    changeSummary: string | undefined
  ) => Promise<DocumentVersionDto>;
  currentVersionLabel?: string | null;
}

export function VersionUploadForm({
  documentId,
  onUpload,
  currentVersionLabel,
}: VersionUploadFormProps) {
  const fileInputRef                = useRef<HTMLInputElement>(null);
  const [file, setFile]             = useState<File | null>(null);
  const [versionType, setVersionType] = useState<'major' | 'minor'>('minor');
  const [changeSummary, setChangeSummary] = useState('');
  const [loading, setLoading]       = useState(false);
  const [error, setError]           = useState<string | null>(null);
  const [success, setSuccess]       = useState<DocumentVersionDto | null>(null);
  const [progress, setProgress]     = useState(0);

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const selected = e.target.files?.[0] ?? null;
    setFile(selected);
    setError(null);
    setSuccess(null);
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!file) {
      setError('Please select a file to upload.');
      return;
    }
    setError(null);
    setLoading(true);
    setProgress(10);

    try {
      setProgress(40);
      const result = await onUpload(file, versionType, changeSummary || undefined);
      setProgress(100);
      setSuccess(result);
      setFile(null);
      setChangeSummary('');
      if (fileInputRef.current) fileInputRef.current.value = '';
    } catch (err: any) {
      if (err?.status === 409) {
        setError('A version is currently in review. Complete or recall it before uploading a new version.');
      } else if (err?.status === 404) {
        setError('Document not found.');
      } else {
        setError('Upload failed. Please try again.');
      }
    } finally {
      setLoading(false);
      setTimeout(() => setProgress(0), 2000);
    }
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="space-y-4">
      {currentVersionLabel && (
        <p className="text-sm text-gray-500">
          Current version: <span className="font-semibold">{currentVersionLabel}</span>
        </p>
      )}

      {error && (
        <div className="rounded-md bg-red-50 p-3 text-sm text-red-700 border border-red-200">
          {error}
        </div>
      )}

      {success && (
        <div className="rounded-md bg-green-50 p-3 text-sm text-green-700 border border-green-200">
          Version <strong>{success.versionLabel}</strong> uploaded successfully.
        </div>
      )}

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">File *</label>
        <input
          ref={fileInputRef}
          type="file"
          onChange={handleFileChange}
          disabled={loading}
          className="block w-full text-sm text-gray-700 file:mr-3 file:rounded-md file:border-0 file:bg-blue-50 file:px-3 file:py-2 file:text-sm file:font-semibold file:text-blue-700 hover:file:bg-blue-100"
        />
        {file && (
          <p className="mt-1 text-xs text-gray-500">
            {file.name} ({(file.size / 1024).toFixed(1)} KB)
          </p>
        )}
      </div>

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">Version Type *</label>
        <div className="flex gap-4">
          {(['minor', 'major'] as const).map(type => (
            <label key={type} className="flex items-center gap-2 text-sm cursor-pointer">
              <input
                type="radio"
                name="versionType"
                value={type}
                checked={versionType === type}
                onChange={() => setVersionType(type)}
                disabled={loading}
                className="accent-blue-600"
              />
              {type.charAt(0).toUpperCase() + type.slice(1)}
              <span className="text-gray-400 text-xs">
                {type === 'minor' ? '(e.g. 1.0 → 1.1)' : '(e.g. 1.1 → 2.0)'}
              </span>
            </label>
          ))}
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">
          Change Summary <span className="text-gray-400 font-normal">(optional)</span>
        </label>
        <textarea
          value={changeSummary}
          onChange={e => setChangeSummary(e.target.value)}
          disabled={loading}
          rows={3}
          placeholder="Describe what changed in this version…"
          className="block w-full rounded-md border border-gray-300 px-3 py-2 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
        />
      </div>

      {loading && progress > 0 && (
        <div className="w-full bg-gray-200 rounded-full h-1.5">
          <div
            className="bg-blue-600 h-1.5 rounded-full transition-all duration-300"
            style={{ width: `${progress}%` }}
          />
        </div>
      )}

      <button
        type="submit"
        disabled={loading || !file}
        className="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed"
      >
        {loading ? 'Uploading…' : 'Upload Version'}
      </button>
    </form>
  );
}
