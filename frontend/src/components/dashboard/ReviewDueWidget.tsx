'use client';

import Link from 'next/link';

export interface ReviewDueItem {
  documentId: string;
  documentCode: string;
  title: string;
  reviewDueDate: string;
}

interface Props {
  count: number;
  items: ReviewDueItem[];
}

export function ReviewDueWidget({ count, items }: Props) {
  return (
    <div className="bg-white rounded-lg border border-gray-200 p-5">
      <div className="flex items-center justify-between mb-4">
        <h3 className="font-semibold text-gray-800">Reviews Due Soon</h3>
        <span className="text-2xl font-bold text-red-600">{count}</span>
      </div>

      {items.length === 0 ? (
        <p className="text-sm text-gray-400">No documents due for review soon.</p>
      ) : (
        <ul className="space-y-3">
          {items.map((item) => (
            <li key={item.documentId} className="border-l-4 border-red-400 pl-3">
              <Link
                href={`/documents/${item.documentId}`}
                className="text-sm font-medium text-blue-600 hover:underline"
              >
                {item.documentCode} — {item.title}
              </Link>
              <p className="text-xs text-gray-500 mt-0.5">
                Due {new Date(item.reviewDueDate).toLocaleDateString()}
              </p>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
