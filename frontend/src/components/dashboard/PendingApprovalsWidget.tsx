'use client';

import Link from 'next/link';

export interface PendingApprovalItem {
  documentId: string;
  documentCode: string;
  title: string;
  versionLabel: string;
  submittedAt: string;
  submittedBy: { id: string; displayName: string };
}

interface Props {
  count: number;
  items: PendingApprovalItem[];
}

export function PendingApprovalsWidget({ count, items }: Props) {
  return (
    <div className="bg-white rounded-lg border border-gray-200 p-5">
      <div className="flex items-center justify-between mb-4">
        <h3 className="font-semibold text-gray-800">Pending Approvals</h3>
        <span className="text-2xl font-bold text-yellow-600">{count}</span>
      </div>

      {items.length === 0 ? (
        <p className="text-sm text-gray-400">No pending approvals.</p>
      ) : (
        <ul className="space-y-3">
          {items.map((item) => (
            <li key={item.documentId} className="border-l-4 border-yellow-400 pl-3">
              <Link
                href={`/documents/${item.documentId}`}
                className="text-sm font-medium text-blue-600 hover:underline"
              >
                {item.documentCode} — {item.title}
              </Link>
              <p className="text-xs text-gray-500 mt-0.5">
                v{item.versionLabel} · Submitted by {item.submittedBy.displayName} ·{' '}
                {new Date(item.submittedAt).toLocaleDateString()}
              </p>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
