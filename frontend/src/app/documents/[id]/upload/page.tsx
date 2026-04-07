'use client';

import { useState, use, useRef } from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { acquireToken } from '@/lib/msal-config';
import { documentsApi } from '@/lib/api-client';

export default function UploadVersionPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const router = useRouter();

  const [file, setFile] = useState<File | null>(null);
  const [pdfFile, setPdfFile] = useState<File | null>(null);
  const [isDragging, setIsDragging] = useState(false);
  const [isDraggingPdf, setIsDraggingPdf] = useState(false);
  const [versionType, setVersionType] = useState<'major' | 'minor'>('major');
  const [changeSummary, setChangeSummary] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fileInputRef = useRef<HTMLInputElement>(null);
  const pdfInputRef = useRef<HTMLInputElement>(null);

  const handleUpload = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file) return;

    setLoading(true);
    setError(null);
    try {
      const token = await acquireToken();
      await documentsApi.uploadVersion(id, file, versionType, changeSummary || undefined, pdfFile || undefined, token);
      router.push(`/documents/${id}`);
    } catch (err: any) {
      setError(err?.message || 'Failed to upload document version');
    } finally {
      setLoading(false);
    }
  };

  const triggerBrowse = () => fileInputRef.current?.click();
  const triggerBrowsePdf = () => pdfInputRef.current?.click();

  return (
    <main className="max-w-2xl mx-auto p-8">
      <header className="mb-8 flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Upload New Version</h1>
          <p className="text-sm text-gray-500 mt-1">Provide the source file and an optional review PDF.</p>
        </div>
        <Link href={`/documents/${id}`} className="text-sm text-gray-500 hover:text-gray-800">
          Cancel
        </Link>
      </header>

      {error && (
        <div className="mb-6 p-4 bg-red-50 border border-red-200 text-red-700 text-sm rounded transition-all">
          {error}
        </div>
      )}

      <form onSubmit={handleUpload} noValidate className="space-y-6">
        <section className="bg-white p-6 border rounded-xl shadow-sm space-y-6">
          {/* Source File Section */}
          <div>
            <label className="block text-sm font-semibold text-gray-800 mb-3 ml-1">
              Source File <span className="text-red-500">*</span>
            </label>
            <div 
              onDragOver={(e) => { e.preventDefault(); setIsDragging(true); }}
              onDragLeave={() => setIsDragging(false)}
              onDrop={(e) => {
                e.preventDefault();
                setIsDragging(false);
                if (e.dataTransfer.files?.[0]) setFile(e.dataTransfer.files[0]);
              }}
              onClick={triggerBrowse}
              className={`border-2 border-dashed rounded-xl p-6 text-center transition-all cursor-pointer ${
                isDragging ? 'border-blue-500 bg-blue-50/50 scale-[1.01]' : 
                file ? 'border-green-400 bg-green-50/30' : 'border-gray-200 hover:border-blue-400 hover:bg-gray-50'
              }`}
            >
              <input
                type="file"
                className="hidden"
                ref={fileInputRef}
                onChange={(e) => setFile(e.target.files?.[0] || null)}
              />
              <div className="pointer-events-none">
                {file ? (
                  <div className="flex items-center justify-center space-x-3 text-green-700">
                    <div className="bg-green-100 p-2 rounded-lg">📄</div>
                    <div className="text-left">
                      <p className="font-medium text-sm truncate max-w-[200px]">{file.name}</p>
                      <p className="text-[10px] opacity-70">{(file.size / 1024 / 1024).toFixed(2)} MB</p>
                    </div>
                  </div>
                ) : (
                  <div className="space-y-1">
                    <p className="text-sm font-medium text-gray-600">Select source document</p>
                    <p className="text-[10px] text-gray-400 font-normal">DOCX, DOC, ODT, etc.</p>
                  </div>
                )}
              </div>
            </div>
          </div>

          {/* Review PDF Section */}
          <div>
            <label className="block text-sm font-semibold text-gray-800 mb-3 ml-1">
              Review PDF <span className="text-gray-400 font-normal text-xs">(Manual Upload)</span>
            </label>
            <div 
              onDragOver={(e) => { e.preventDefault(); setIsDraggingPdf(true); }}
              onDragLeave={() => setIsDraggingPdf(false)}
              onDrop={(e) => {
                e.preventDefault();
                setIsDraggingPdf(false);
                if (e.dataTransfer.files?.[0]) setPdfFile(e.dataTransfer.files[0]);
              }}
              onClick={triggerBrowsePdf}
              className={`border-2 border-dashed rounded-xl p-6 text-center transition-all cursor-pointer ${
                isDraggingPdf ? 'border-blue-500 bg-blue-50/50 scale-[1.01]' : 
                pdfFile ? 'border-blue-400 bg-blue-50/30' : 'border-gray-200 hover:border-blue-400 hover:bg-gray-50'
              }`}
            >
              <input
                type="file"
                accept="application/pdf"
                className="hidden"
                ref={pdfInputRef}
                onChange={(e) => setPdfFile(e.target.files?.[0] || null)}
              />
              <div className="pointer-events-none">
                {pdfFile ? (
                  <div className="flex items-center justify-center space-x-3 text-blue-700">
                    <div className="bg-blue-100 p-2 rounded-lg">📕</div>
                    <div className="text-left">
                      <p className="font-medium text-sm truncate max-w-[200px]">{pdfFile.name}</p>
                      <p className="text-[10px] opacity-70">{(pdfFile.size / 1024 / 1024).toFixed(2)} MB</p>
                    </div>
                  </div>
                ) : (
                  <div className="space-y-1">
                    <p className="text-sm font-medium text-gray-600">Select PDF review copy</p>
                    <p className="text-[10px] text-gray-400 font-normal">Must be PDF format</p>
                  </div>
                )}
              </div>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-6 pt-2">
            <div>
              <label className="block text-sm font-semibold text-gray-700 mb-2 ml-1">Version Type</label>
              <select
                className="w-full border-gray-200 border rounded-lg px-4 py-3 text-sm focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500 outline-none transition-all"
                value={versionType}
                onChange={(e) => setVersionType(e.target.value as 'major' | 'minor')}
              >
                <option value="major">Major (v1.0, v2.0)</option>
                <option value="minor">Minor (v0.1, v0.2)</option>
              </select>
            </div>
          </div>

          <div>
            <label className="block text-sm font-semibold text-gray-700 mb-2 ml-1">Change Summary</label>
            <textarea
              className="w-full border-gray-200 border rounded-lg px-4 py-3 text-sm h-32 focus:ring-2 focus:ring-blue-500/20 focus:border-blue-500 outline-none transition-all resize-none"
              placeholder="Explain what changed in this version..."
              value={changeSummary}
              onChange={(e) => setChangeSummary(e.target.value)}
            />
          </div>
        </section>

        <button
          type="submit"
          disabled={loading || !file}
          className="w-full bg-blue-600 text-white rounded-xl py-4 text-sm font-bold hover:bg-blue-700 disabled:bg-gray-200 disabled:text-gray-400 disabled:cursor-not-allowed shadow-lg shadow-blue-600/20 transition-all active:scale-[0.98]"
        >
          {loading ? 'Processing...' : 'Confirm Upload Version'}
        </button>
      </form>
    </main>
  );
}
