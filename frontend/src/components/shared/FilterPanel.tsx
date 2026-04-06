'use client';

export interface DocumentFilters {
  q: string;
  state: string;
  confidentialityLevel: string;
  sortBy: string;
  sortDir: string;
}

interface Props {
  filters: DocumentFilters;
  onChange: (filters: Partial<DocumentFilters>) => void;
  onReset: () => void;
}

const STATES = ['', 'draft', 'inreview', 'approved', 'effective', 'rejected', 'obsolete', 'archived'];
const CONFIDENTIALITY = ['', 'public', 'internal', 'confidential', 'restricted'];
const SORT_BY = [
  { value: 'updatedAt',    label: 'Last Updated' },
  { value: 'createdAt',    label: 'Created Date' },
  { value: 'title',        label: 'Title' },
  { value: 'documentCode', label: 'Document Code' },
  { value: 'reviewDueDate', label: 'Review Due' },
];

export function FilterPanel({ filters, onChange, onReset }: Props) {
  return (
    <div className="bg-white border rounded-lg p-4 space-y-3">
      <div className="flex items-center justify-between">
        <h3 className="text-sm font-medium text-gray-700">Filters</h3>
        <button
          onClick={onReset}
          className="text-xs text-blue-600 hover:text-blue-800"
        >
          Reset
        </button>
      </div>

      <div>
        <label className="block text-xs font-medium text-gray-500 mb-1">State</label>
        <select
          value={filters.state}
          onChange={e => onChange({ state: e.target.value })}
          className="w-full text-sm border border-gray-300 rounded px-2 py-1.5 focus:outline-none focus:ring-2 focus:ring-blue-500"
        >
          {STATES.map(s => (
            <option key={s} value={s}>{s || 'All states'}</option>
          ))}
        </select>
      </div>

      <div>
        <label className="block text-xs font-medium text-gray-500 mb-1">Confidentiality</label>
        <select
          value={filters.confidentialityLevel}
          onChange={e => onChange({ confidentialityLevel: e.target.value })}
          className="w-full text-sm border border-gray-300 rounded px-2 py-1.5 focus:outline-none focus:ring-2 focus:ring-blue-500"
        >
          {CONFIDENTIALITY.map(l => (
            <option key={l} value={l}>{l || 'All levels'}</option>
          ))}
        </select>
      </div>

      <div>
        <label className="block text-xs font-medium text-gray-500 mb-1">Sort By</label>
        <div className="flex gap-1">
          <select
            value={filters.sortBy}
            onChange={e => onChange({ sortBy: e.target.value })}
            className="flex-1 text-sm border border-gray-300 rounded px-2 py-1.5 focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            {SORT_BY.map(s => (
              <option key={s.value} value={s.value}>{s.label}</option>
            ))}
          </select>
          <button
            onClick={() => onChange({ sortDir: filters.sortDir === 'asc' ? 'desc' : 'asc' })}
            title={`Sort ${filters.sortDir === 'asc' ? 'Descending' : 'Ascending'}`}
            className="px-2 py-1.5 border border-gray-300 rounded text-sm hover:bg-gray-50"
          >
            {filters.sortDir === 'asc' ? '↑' : '↓'}
          </button>
        </div>
      </div>
    </div>
  );
}
