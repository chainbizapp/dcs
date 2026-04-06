'use client';

import Link from 'next/link';

export interface RecentDocumentItem {
  documentId: string;
  documentCode: string;
  title: string;
  state: string;
  updatedAt: string;
}

const stateColors: Record<string, string> = {
  Draft:      'bg-gray-100 text-gray-700',
  InReview:   'bg-blue-100 text-blue-700',
  Approved:   'bg-green-100 text-green-700',
  Effective:  'bg-emerald-100 text-emerald-700',
  Rejected:   'bg-red-100 text-red-700',
  Obsolete:   'bg-yellow-100 text-yellow-700',
  Archived:   'bg-purple-100 text-purple-700',
};

interface Props {
  count: number;
  items: RecentDocumentItem[];
}

export function RecentDocumentsWidget({ count, items }: Props) {
  return (
    <div className="bg-white rounded-lg border border-gray-200 p-5">
      <div className="flex items-center justify-between mb-4">
        <h3 className="font-semibold text-gray-800">Recently Updated</h3>
        <span className="text-2xl font-bold text-blue-600">{count}</span>
      </div>

      {items.length === 0 ? (
        <p className="text-sm text-gray-400">No recently updated documents.</p>
      ) : (
        <ul className="space-y-3">
          {items.map((item) => (
            <li key={item.documentId} className="flex items-start justify-between gap-2">
              <div className="min-w-0">
                <Link
                  href={`/documents/${item.documentId}`}
                  className="text-sm font-medium text-blue-600 hover:underline truncate block"
                >
                  {item.documentCode} — {item.title}
                </Link>
                <p className="text-xs text-gray-500 mt-0.5">
                  {new Date(item.updatedAt).toLocaleDateString()}
                </p>
              </div>
              <span className={`shrink-0 text-xs px-2 py-0.5 rounded-full font-medium ${stateColors[item.state] ?? 'bg-gray-100 text-gray-600'}`}>
                {item.state}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
