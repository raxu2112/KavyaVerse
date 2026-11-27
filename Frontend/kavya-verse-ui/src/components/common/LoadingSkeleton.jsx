export function CardGridSkeleton({ count = 6, columnsClass = 'md:grid-cols-2 lg:grid-cols-3' }) {
  return (
    <div className={`grid gap-6 ${columnsClass}`} aria-busy="true" aria-label="Loading content">
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="animate-pulse rounded-3xl border border-[#C8A569]/70 bg-[#F7ECCE] p-6 dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <div className="mb-4 flex gap-2">
            <div className="h-5 w-16 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
            <div className="h-5 w-14 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
          </div>
          <div className="h-7 w-4/5 rounded-lg bg-[#E6D3A8] dark:bg-[#2C1F16]" />
          <div className="mt-3 space-y-2">
            <div className="h-3.5 w-full rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
            <div className="h-3.5 w-11/12 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
            <div className="h-3.5 w-2/3 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          </div>
          <div className="mt-6 flex items-center justify-between border-t border-[#C8A569]/40 pt-3 dark:border-[#3D2B1B]">
            <div className="flex items-center gap-2">
              <div className="h-8 w-8 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
              <div className="h-3.5 w-20 rounded bg-[#E6D3A8] dark:bg-[#2C1F16]" />
            </div>
            <div className="h-3.5 w-24 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          </div>
        </div>
      ))}
    </div>
  );
}

export function ListSkeleton({ count = 4 }) {
  return (
    <div className="space-y-3" aria-busy="true" aria-label="Loading items">
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="animate-pulse rounded-2xl border border-[#C8A569]/70 bg-[#F7ECCE] p-5 dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <div className="flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
            <div className="space-y-2 sm:w-2/3">
              <div className="h-4 w-32 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
              <div className="h-6 w-3/4 rounded-lg bg-[#E6D3A8] dark:bg-[#2C1F16]" />
              <div className="h-3.5 w-1/2 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
            </div>
            <div className="flex gap-2">
              <div className="h-8 w-20 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
              <div className="h-8 w-20 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}

export function StatsGridSkeleton({ count = 8 }) {
  return (
    <div className="grid grid-cols-2 gap-4 lg:grid-cols-4" aria-busy="true" aria-label="Loading statistics">
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="animate-pulse rounded-2xl border border-[#C8A569]/70 bg-[#F7ECCE] p-5 dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <div className="h-3 w-24 rounded bg-[#E6D3A8] dark:bg-[#2C1F16]" />
          <div className="mt-3 h-8 w-16 rounded-lg bg-[#E6D3A8] dark:bg-[#2C1F16]" />
        </div>
      ))}
    </div>
  );
}

export function PoemDetailSkeleton() {
  return (
    <div className="mx-auto max-w-3xl animate-pulse space-y-6 px-4 py-10 sm:px-6 sm:py-14" aria-busy="true">
      <div className="rounded-3xl border border-[#C8A569]/70 bg-[#F7ECCE] p-6 dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-12">
        <div className="mb-5 flex gap-2">
          <div className="h-6 w-20 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
          <div className="h-6 w-16 rounded-full bg-[#E6D3A8] dark:bg-[#2C1F16]" />
        </div>
        <div className="h-11 w-4/5 rounded-xl bg-[#E6D3A8] dark:bg-[#2C1F16]" />
        <div className="mt-4 h-4 w-2/3 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
        <div className="mt-8 space-y-3 border-t border-[#C8A569]/40 pt-8 dark:border-[#3D2B1B]">
          <div className="h-4 w-full rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          <div className="h-4 w-11/12 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          <div className="h-4 w-5/6 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          <div className="h-4 w-full rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
          <div className="h-4 w-3/4 rounded bg-[#EFE0BC] dark:bg-[#251A13]" />
        </div>
      </div>
    </div>
  );
}
