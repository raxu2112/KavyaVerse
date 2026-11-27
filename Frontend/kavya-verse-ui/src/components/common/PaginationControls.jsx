import { ChevronLeft, ChevronRight } from 'lucide-react';

export default function PaginationControls({ page, totalPages, onPageChange }) {
  if (!totalPages || totalPages <= 1) return null;

  return (
    <nav className="mt-8 flex items-center justify-center gap-3" aria-label="Pagination">
      <button
        type="button"
        disabled={page <= 1}
        onClick={() => onPageChange(page - 1)}
        className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-2 text-xs font-semibold text-[#2A180B] transition-colors hover:bg-[#EFE0BC] disabled:cursor-not-allowed disabled:opacity-40 dark:border-[#4F3920] dark:bg-[#1E1510] dark:text-[#F2E4C6] dark:hover:bg-[#2A1E15]"
      >
        <ChevronLeft className="h-3.5 w-3.5" /> Previous
      </button>
      <span className="text-xs font-medium text-[#5E4226] dark:text-[#C4AC86]">
        Page <strong>{page}</strong> of <strong>{totalPages}</strong>
      </span>
      <button
        type="button"
        disabled={page >= totalPages}
        onClick={() => onPageChange(page + 1)}
        className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-2 text-xs font-semibold text-[#2A180B] transition-colors hover:bg-[#EFE0BC] disabled:cursor-not-allowed disabled:opacity-40 dark:border-[#4F3920] dark:bg-[#1E1510] dark:text-[#F2E4C6] dark:hover:bg-[#2A1E15]"
      >
        Next <ChevronRight className="h-3.5 w-3.5" />
      </button>
    </nav>
  );
}
