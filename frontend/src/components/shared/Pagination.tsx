'use client';

interface Props {
  page: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
  onPageChange: (page: number) => void;
  className?: string;
}

export function Pagination({
  page,
  totalPages,
  hasNextPage,
  hasPreviousPage,
  onPageChange,
  className = '',
}: Props) {
  if (totalPages <= 1) return null;

  const pages = buildPageRange(page, totalPages);

  return (
    <nav className={`flex items-center justify-center gap-1 ${className}`} aria-label="Pagination">
      <PageButton
        onClick={() => onPageChange(page - 1)}
        disabled={!hasPreviousPage}
        label="Previous"
      >
        ←
      </PageButton>

      {pages.map((p, i) =>
        p === null ? (
          <span key={`gap-${i}`} className="px-2 py-1 text-gray-400">…</span>
        ) : (
          <PageButton
            key={p}
            onClick={() => onPageChange(p)}
            active={p === page}
            label={`Page ${p}`}
          >
            {p}
          </PageButton>
        )
      )}

      <PageButton
        onClick={() => onPageChange(page + 1)}
        disabled={!hasNextPage}
        label="Next"
      >
        →
      </PageButton>
    </nav>
  );
}

// ─── Sub-components ───────────────────────────────────────────────────────────

function PageButton({
  children,
  onClick,
  disabled = false,
  active = false,
  label,
}: {
  children: React.ReactNode;
  onClick: () => void;
  disabled?: boolean;
  active?: boolean;
  label: string;
}) {
  return (
    <button
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      aria-current={active ? 'page' : undefined}
      className={`
        min-w-[2rem] px-2 py-1 text-sm rounded border transition-colors
        ${active
          ? 'bg-blue-600 text-white border-blue-600'
          : disabled
            ? 'text-gray-300 border-gray-200 cursor-not-allowed'
            : 'text-gray-700 border-gray-300 hover:bg-gray-50 cursor-pointer'}
      `}
    >
      {children}
    </button>
  );
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

function buildPageRange(current: number, total: number): (number | null)[] {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);

  const result: (number | null)[] = [1];

  if (current > 3) result.push(null);

  const start = Math.max(2, current - 1);
  const end   = Math.min(total - 1, current + 1);
  for (let p = start; p <= end; p++) result.push(p);

  if (current < total - 2) result.push(null);
  result.push(total);

  return result;
}
