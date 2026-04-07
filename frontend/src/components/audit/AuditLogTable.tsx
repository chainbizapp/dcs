'use client';

import { AuditLogEntryDto } from '@/lib/api-client';

interface Props {
  entries: AuditLogEntryDto[];
  loading?: boolean;
}

const ACTION_COLOURS: Record<string, string> = {
  DOCUMENT_CREATED:         'bg-green-100 text-green-700',
  DOCUMENT_METADATA_UPDATED:'bg-blue-100 text-blue-700',
  VERSION_UPLOADED:         'bg-blue-100 text-blue-700',
  DOCUMENT_SUBMITTED:       'bg-yellow-100 text-yellow-700',
  DOCUMENT_APPROVED:        'bg-green-100 text-green-700',
  DOCUMENT_REJECTED:        'bg-red-100 text-red-700',
  DOCUMENT_SENT_BACK:       'bg-orange-100 text-orange-700',
  DOCUMENT_MARKED_EFFECTIVE:'bg-green-100 text-green-700',
  DOCUMENT_MARKED_OBSOLETE: 'bg-purple-100 text-purple-700',
  FILE_DOWNLOADED:          'bg-gray-100 text-gray-600',
  USER_ROLE_ASSIGNED:       'bg-blue-100 text-blue-700',
  USER_ROLE_REMOVED:        'bg-red-100 text-red-700',
  REVIEW_REMINDER_SENT:     'bg-yellow-100 text-yellow-700',
  SYSTEM_SETTING_CHANGED:   'bg-orange-100 text-orange-700',
};

function ActionBadge({ action }: { action: string }) {
  const colour = ACTION_COLOURS[action] ?? 'bg-gray-100 text-gray-500';
  return (
    <span className={`inline-block text-xs font-medium px-1.5 py-0.5 rounded ${colour}`}>
      {action}
    </span>
  );
}

export function AuditLogTable({ entries, loading }: Props) {
  if (loading) {
    return (
      <div className="space-y-2">
        {[1, 2, 3, 4, 5].map(i => (
          <div key={i} className="h-12 bg-gray-100 rounded animate-pulse" />
        ))}
      </div>
    );
  }

  if (entries.length === 0) {
    return (
      <div className="text-center py-12 text-gray-500 text-sm">
        No audit entries found for the selected filters.
      </div>
    );
  }

  return (
    <div className="bg-white border rounded-lg overflow-hidden">
      {/* Column headers */}
      <div className="grid grid-cols-5 gap-3 px-4 py-2 bg-gray-50 text-xs font-medium text-gray-500 uppercase tracking-wide">
        <span>Timestamp</span>
        <span>Action</span>
        <span>Actor</span>
        <span>Resource</span>
        <span>IP</span>
      </div>

      <div className="divide-y">
        {entries.map(entry => (
          <div key={entry.id} className="grid grid-cols-5 gap-3 px-4 py-3 text-sm items-start hover:bg-gray-50">
            <span className="text-gray-500 text-xs font-mono">
              {new Date(entry.createdAt).toLocaleString(undefined, {
                year: 'numeric', month: 'short', day: 'numeric',
                hour: '2-digit', minute: '2-digit', second: '2-digit',
              })}
            </span>
            <ActionBadge action={entry.actionType} />
            <span className="text-gray-700 truncate" title={entry.actor.displayName}>
              {entry.actor.displayName}
            </span>
            <span className="text-gray-700 truncate" title={entry.resourceName ?? entry.resourceId}>
              {entry.resourceName ?? `${entry.resourceType}: ${entry.resourceId.slice(0, 8)}…`}
            </span>
            <span className="text-gray-400 text-xs font-mono">
              {entry.ipAddress ?? '—'}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
