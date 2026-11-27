import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Compass } from 'lucide-react';
import { poemsApi } from '../../api/poemsApi';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton } from '../../components/common/LoadingSkeleton';

export default function CategoriesPage() {
  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    poemsApi
      .getCategories()
      .then((res) => setCategories(res.data?.data || []))
      .catch(() => { })
      .finally(() => setLoading(false));
  }, []);

  return (
    <div className="mx-auto max-w-6xl px-4 py-8 sm:px-6 sm:py-10">
      <div className="mb-8 flex items-center gap-3">
        <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl border border-[#B3822B]/30 bg-[#F7ECCE] text-[#7C1B1B] shadow-xs dark:border-[#5A4223] dark:bg-[#1E1510] dark:text-[#E8C678]">
          <Compass className="h-6 w-6" />
        </div>
        <div>
          <h1 className="font-display text-3xl font-bold sm:text-4xl">Literary Categories</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">Browse poetry, shayari, and reflections curated by theme.</p>
        </div>
      </div>

      {loading ? (
        <CardGridSkeleton count={6} />
      ) : categories.length === 0 ? (
        <EmptyState
          icon={Compass}
          title="No Categories Available"
          description="Literary categories will appear here once added by administrators."
          actionLabel="Explore Library"
          actionTo="/explore"
        />
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {categories.map((cat, index) => (
            <Link
              key={cat.id}
              to={`/explore?category=${encodeURIComponent(cat.slug)}`}
              className="group relative overflow-hidden rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-6 shadow-sm transition-all hover:-translate-y-1 hover:border-[#B3822B]/60 hover:shadow-md dark:border-[#4B3621] dark:bg-[#1E1510]"
            >
              <div className="mb-3 flex items-center justify-between">
                <span className="font-display text-sm italic font-semibold tracking-widest text-[#B3822B] dark:text-[#D99B38]">
                  {String(index + 1).padStart(2, '0')}
                </span>
                <span className="text-xs font-semibold text-[#7C1B1B] opacity-0 transition-opacity group-hover:opacity-100 dark:text-[#E8C678]">
                  Explore →
                </span>
              </div>
              <h2 className="font-display text-2xl font-bold">{cat.name}</h2>
              <p className="font-poetry mt-2 text-sm text-[#5E4226] dark:text-[#C4AC86]">{cat.description}</p>
              <div className="mt-4 border-t border-[#DFCA9F] pt-3 text-xs font-semibold text-[#7C1B1B] dark:border-[#4B3621] dark:text-[#E8C678]">
                {cat.publicPoemCount} published {cat.publicPoemCount === 1 ? 'work' : 'works'}
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
