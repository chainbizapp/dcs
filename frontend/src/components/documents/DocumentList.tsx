'use client';

import Link from 'next/link';
import { DocumentSummaryDto } from '@/lib/api-client';

interface Props {
  documents: DocumentSummaryDto[];
  loading?: boolean;
}

export function DocumentList({ documents, loading }: Props) {
  if (loading) {
    return (
      <div className="space-y-2">
        {Array.from({ length: 5 }).map((_, i) => (
          <div key={i} className="h-16 bg-gray-100 rounded animate-pulse" />
        ))}
      </div>
    );
  }

  if (documents.length === 0) {
    return (
      <div className="text-center py-12 text-gray-500">
        <p className="text-lg">No documents found</p>
        <p className="text-sm mt-1">Try adjusting your filters or search term.</p>
      </div>
    );
  }

  return (
    <div className="divide-y border rounded-lg bg-white overflow-hidden">
      {documents.map(doc => (
        <Link
          key={doc.id}
          href={`/documents/${doc.id}`}
          className="flex items-start gap-4 p-4 hover:bg-gray-50 transition-colors"
        >
          <div className="flex-1 min-w-0">
            <div className="flex items-center gap-2 flex-wrap">
              <span className="font-mono text-xs text-gray-500">{doc.documentCode}</span>
              <StateBadge state={doc.state} />
              <span className="text-xs text-gray-400 capitalize">{doc.confidentialityLevel}</span>
            </div>
            <p className="text-sm font-medium text-gray-900 mt-0.5 truncate">{doc.title}</p>
            <p className="text-xs text-gray-500 mt-0.5">
              {doc.categoryName}
              {doc.departmentName && <> · {doc.departmentName}</>}
              {doc.ownerDisplayName && <> · {doc.ownerDisplayName}</>}
            </p>
          </div>
          <div className="text-right shrink-0">
            {doc.versionLabel && (
              <span className="text-xs font-mono text-gray-600">{doc.versionLabel}</span>
            )}
            <p className="text-xs text-gray-400 mt-0.5">
              {formatDate(doc.updatedAt)}
            </p>
            {doc.reviewDueDate && (
              <p className={`text-xs mt-0.5 ${isOverdue(doc.reviewDueDate) ? 'text-red-500' : 'text-gray-400'}`}>
                Review: {formatDate(doc.reviewDueDate)}
              </p>
            )}
          </div>
        </Link>
      ))}
    </div>
  );
}

function StateBadge({ state }: { state?: string | null }) {
  if (!state) return null;
  const s = state.toLowerCase();
  const colour =
    s === 'draft'     ? 'bg-gray-100 text-gray-600' :
    s === 'inreview'  ? 'bg-yellow-100 text-yellow-700' :
    s === 'approved'  ? 'bg-blue-100 text-blue-700' :
    s === 'effective' ? 'bg-green-100 text-green-700' :
    s === 'rejected'  ? 'bg-red-100 text-red-700' :
    s === 'obsolete'  ? 'bg-purple-100 text-purple-700' :
    'bg-gray-100 text-gray-500';

  return (
    <span className={`text-xs font-medium px-1.5 py-0.5 rounded ${colour}`}>
      {state}
    </span>
  );
}

function formatDate(iso: string): string {
  try {
    return new Date(iso).toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
  } catch {
    return iso;
  }
}

function isOverdue(iso: string): boolean {
  return new Date(iso) < new Date();
}
