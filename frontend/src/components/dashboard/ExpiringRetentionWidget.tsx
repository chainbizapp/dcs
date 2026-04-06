'use client';

import Link from 'next/link';

export interface ExpiringRetentionItem {
  documentId: string;
  documentCode: string;
  title: string;
  retentionExpiresAt: string;
}

interface Props {
  count: number;
  items: ExpiringRetentionItem[];
}

export function ExpiringRetentionWidget({ count, items }: Props) {
  return (
    <div className="bg-white rounded-lg border border-gray-200 p-5">
      <div className="flex items-center justify-between mb-4">
        <h3 className="font-semibold text-gray-800">Expiring Retention</h3>
        <span className="text-2xl font-bold text-orange-600">{count}</span>
      </div>

      {items.length === 0 ? (
        <p className="text-sm text-gray-400">No documents with expiring retention.</p>
      ) : (
        <ul className="space-y-3">
          {items.map((item) => (
            <li key={item.documentId} className="border-l-4 border-orange-400 pl-3">
              <Link
                href={`/documents/${item.documentId}`}
                className="text-sm font-medium text-blue-600 hover:underline"
              >
                {item.documentCode} — {item.title}
              </Link>
              <p className="text-xs text-gray-500 mt-0.5">
                Expires {new Date(item.retentionExpiresAt).toLocaleDateString()}
              </p>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
