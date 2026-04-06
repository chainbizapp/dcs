'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { DocumentForm } from '@/components/documents/DocumentForm';
import type { CreateDocumentPayload } from '@/lib/api-client';
import { documentsApi } from '@/lib/api-client';
import { acquireToken } from '@/lib/msal-config';

export default function NewDocumentPage() {
  const router  = useRouter();
  const [error, setError]       = useState<string | null>(null);
  const [loading, setLoading]   = useState(false);

  async function handleCreate(payload: CreateDocumentPayload) {
    setError(null);
    setLoading(true);
    try {
      const token = await acquireToken();
      const doc   = await documentsApi.create(payload, token);
      router.push(`/documents/${doc.id}`);
    } catch (err: any) {
      if (err?.status === 409) {
        setError('A document with this code already exists. Please use a different document code.');
      } else if (err?.status === 422 || err?.data?.errors) {
        const messages = err?.data?.errors ?? [err.message];
        setError(Array.isArray(messages) ? messages.join(' ') : String(messages));
      } else {
        setError('An unexpected error occurred. Please try again.');
      }
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="p-8 max-w-3xl mx-auto">
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-gray-900">Register New Document</h1>
        <p className="mt-1 text-sm text-gray-500">
          Create a new document record. You can upload a file after registration.
        </p>
      </div>

      <DocumentForm onSubmit={handleCreate} isLoading={loading} error={error} />
    </main>
  );
}
