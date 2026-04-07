'use client';

export function StateBadge({ state }: { state?: string | null }) {
  if (!state) return null;
  const s = state.toLowerCase();
  const colour =
    s === 'draft'     ? 'bg-gray-100 text-gray-700' :
    s === 'inreview'  ? 'bg-yellow-100 text-yellow-800' :
    s === 'approved'  ? 'bg-blue-100 text-blue-800' :
    s === 'effective' ? 'bg-green-100 text-green-800' :
    s === 'rejected'  ? 'bg-red-100 text-red-800' :
    s === 'obsolete'  ? 'bg-purple-100 text-purple-800' :
    'bg-gray-100 text-gray-600';

  return (
    <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${colour}`}>
      {state}
    </span>
  );
}
