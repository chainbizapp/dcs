'use client';

import { useState, use } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi } from '@/lib/api-client';

export default function UploadVersionPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const router = useRouter();

  const [file, setFile] = useState<File | null>(null);
  const [versionType, setVersionType] = useState<'major' | 'minor'>('major');
  const [changeSummary, setChangeSummary] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file) return;

    setLoading(true);
    setError(null);
    try {
      const token = await acquireToken();
      await documentsApi.uploadVersion(id, file, versionType, changeSummary || undefined, token);
      router.push(`/documents/${id}`);
    } catch (err: any) {
      setError(err?.message || 'Failed to upload document version');
    } finally {
      setLoading(false);
    }
  };

  return (
    <main className="max-w-xl mx-auto p-8">
      <header className="mb-8 flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Upload New Version</h1>
          <p className="text-sm text-gray-500 mt-1">Add a file to this document record.</p>
        </div>
        <Link href={`/documents/${id}`} className="text-sm text-gray-500 hover:text-gray-800">
          Cancel
        </Link>
      </header>

      {error && (
        <div className="mb-6 p-4 bg-red-50 border border-red-200 text-red-700 text-sm rounded">
          {error}
        </div>
      )}

      <form onSubmit={handleUpload} className="space-y-6">
        <section className="bg-white p-6 border rounded-lg shadow-sm space-y-4">
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">Select File</label>
            <div className={`border-2 border-dashed rounded-lg p-8 text-center transition-colors ${file ? 'border-blue-400 bg-blue-50' : 'border-gray-300 hover:border-gray-400'}`}>
              <input
                type="file"
                className="hidden"
                id="file-upload"
                onChange={(e) => setFile(e.target.files?.[0] || null)}
                required
              />
              <label htmlFor="file-upload" className="cursor-pointer">
                {file ? (
                  <div className="space-y-1">
                    <p className="font-medium text-blue-600">{file.name}</p>
                    <p className="text-xs text-gray-500">{(file.size / 1024 / 1024).toFixed(2)} MB</p>
                  </div>
                ) : (
                  <div className="space-y-1">
                    <p className="text-gray-600">Click to browse or drag and drop</p>
                    <p className="text-xs text-gray-500">Any document format (PDF, DOCX, ZIP, etc.)</p>
                  </div>
                )}
              </label>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">Version Type</label>
              <select
                className="w-full border rounded px-3 py-2 text-sm focus:ring-blue-500 focus:border-blue-500"
                value={versionType}
                onChange={(e) => setVersionType(e.target.value as 'major' | 'minor')}
              >
                <option value="major">Major (v1.0, v2.0)</option>
                <option value="minor">Minor (v0.1, v0.2)</option>
              </select>
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">Change Summary</label>
            <textarea
              className="w-full border rounded px-3 py-2 text-sm h-24 focus:ring-blue-500 focus:border-blue-500"
              placeholder="Explain what changed in this version..."
              value={changeSummary}
              onChange={(e) => setChangeSummary(e.target.value)}
            />
          </div>
        </section>

        <button
          type="submit"
          disabled={loading || !file}
          className="w-full bg-blue-600 text-white rounded-md py-3 text-sm font-semibold hover:bg-blue-700 disabled:bg-gray-300 disabled:cursor-not-allowed shadow-sm transition-colors"
        >
          {loading ? 'Uploading...' : 'Confirm Upload'}
        </button>
      </form>
    </main>
  );
}
