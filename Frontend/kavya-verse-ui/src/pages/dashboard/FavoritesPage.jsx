import { useCallback, useEffect, useState } from 'react';
import { Bookmark, Trash2 } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { socialApi } from '../../api/socialApi';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton } from '../../components/common/LoadingSkeleton';
import PoemCard from '../../components/poems/PoemCard';

export default function FavoritesPage() {
  const [result, setResult] = useState({ items: [], totalCount: 0 });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadFavorites = useCallback(() => {
    setLoading(true);
    socialApi
      .getMyBookmarks({ page: 1, pageSize: 24 })
      .then((res) => setResult(res.data?.data || { items: [], totalCount: 0 }))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadFavorites();
  }, [loadFavorites]);

  const handleRemove = async (poemId) => {
    try {
      await socialApi.removeBookmark(poemId);
      setResult((prev) => ({
        ...prev,
        items: prev.items.filter((p) => p.id !== poemId),
        totalCount: Math.max(0, prev.totalCount - 1),
      }));
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <Bookmark className="h-6 w-6 shrink-0 text-[#7C1B1B] dark:text-[#E8C678]" />
        <div>
          <h1 className="font-display text-3xl font-bold">Saved Favorites</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Poems, shayari, and thoughts you bookmarked for later reading.
          </p>
        </div>
      </div>

      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}

      {loading ? (
        <CardGridSkeleton count={4} columnsClass="md:grid-cols-2" />
      ) : result.items.length === 0 ? (
        <EmptyState
          icon={Bookmark}
          title="No Saved Favorites Yet"
          description="Bookmark any poem, shayari, or quote you love so it's always easy to revisit."
          actionLabel="Explore Library"
          actionTo="/explore"
        />
      ) : (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          {result.items.map((poem) => (
            <div key={poem.id} className="space-y-2">
              <PoemCard poem={poem} />
              <div className="flex justify-end">
                <button
                  type="button"
                  onClick={() => handleRemove(poem.id)}
                  className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3 py-1 text-xs font-semibold text-[#5E4226] hover:text-rose-600 dark:border-[#4B3621] dark:bg-[#1E1510] dark:text-[#C4AC86]"
                >
                  <Trash2 className="h-3.5 w-3.5" /> Remove Bookmark
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
