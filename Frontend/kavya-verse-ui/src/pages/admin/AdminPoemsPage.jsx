import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, Lock, PenSquare, Search, Star, Trash2 } from 'lucide-react';
import { adminApi } from '../../api/adminApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';
import { useDebounce } from '../../hooks/useDebounce';
import { getPublicationStatusLabel, getVisibilityLabel } from '../../utils/poemConstants';

export default function AdminPoemsPage() {
  const [poems, setPoems] = useState([]);
  const [search, setSearch] = useState('');
  const debouncedSearch = useDebounce(search, 300);
  const [visibility, setVisibility] = useState('');
  const [loading, setLoading] = useState(true);
  const [msg, setMsg] = useState({ type: '', text: '' });

  const loadPoems = useCallback(() => {
    setLoading(true);
    adminApi
      .getPoems({
        search: debouncedSearch.trim() || undefined,
        visibility: visibility ? Number(visibility) : undefined,
        page: 1,
        pageSize: 30,
      })
      .then((res) => setPoems(res.data?.data?.items || []))
      .catch((err) => setMsg({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, [debouncedSearch, visibility]);

  useEffect(() => {
    loadPoems();
  }, [loadPoems]);

  const handleToggleFeature = async (poem) => {
    setMsg({ type: '', text: '' });
    try {
      await adminApi.toggleFeaturePoem(poem.id, !poem.isFeatured);
      setMsg({ type: 'success', text: `Updated featured status for "${poem.title}".` });
      loadPoems();
    } catch (err) {
      setMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleRemove = async (poem) => {
    setMsg({ type: '', text: '' });
    try {
      await adminApi.removePoem(poem.id, 'Removed by moderation review');
      setMsg({ type: 'success', text: `Removed "${poem.title}".` });
      loadPoems();
    } catch (err) {
      setMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="font-display text-3xl font-bold">Manage &amp; Moderate Poems</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Feature public works or remove policy-violating content. Private poem contents remain protected.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <WriterPenInput
            id="adminPoemsSearch"
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search title or author..."
            ariaLabel="Search poems"
            size="sm"
            roundedClass="rounded-full"
            className="w-full sm:w-52"
            leftAdornment={<Search className="pointer-events-none absolute left-3 top-1/2 z-10 h-4 w-4 -translate-y-1/2 text-[#6D4F30]" />}
          />
          <select
            aria-label="Filter by visibility"
            value={visibility}
            onChange={(e) => setVisibility(e.target.value)}
            className="rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3 py-2 text-xs dark:border-[#4B3621] dark:bg-[#1E1510]"
          >
            <option value="">All Visibilities</option>
            <option value="1">Public</option>
            <option value="2">Private</option>
            <option value="3">Unlisted</option>
          </select>
          <Link
            to="/admin/write"
            className="inline-flex items-center gap-1.5 rounded-full border border-[#B3822B] bg-[#7C1B1B] px-3.5 py-2 text-xs font-semibold text-[#FCF3DE] hover:brightness-110"
          >
            <PenSquare className="h-3.5 w-3.5 text-[#F1CF84]" /> Write New Kavita
          </Link>
        </div>
      </div>

      {msg.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${
          msg.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
        }`}>
          {msg.text}
        </div>
      )}

      {loading ? (
        <ListSkeleton count={4} />
      ) : poems.length === 0 ? (
        <EmptyState
          icon={BookOpen}
          title="No Poems Found"
          description="No poems match your current search or visibility filter."
        />
      ) : (
        <div className="space-y-3">
          {poems.map((p) => (
            <div
              key={p.id}
              className="flex flex-col justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] lg:flex-row lg:items-center"
            >
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2 text-xs">
                  <span className="rounded-full bg-[#7C1B1B]/10 px-2.5 py-0.5 font-semibold text-[#7C1B1B] dark:text-[#E8C678]">
                    {getVisibilityLabel(p.visibility)}
                  </span>
                  <span className="rounded-full border border-[#C8A569] px-2.5 py-0.5 dark:border-[#4B3621]">
                    {getPublicationStatusLabel(p.publicationStatus)}
                  </span>
                  <span className="text-[#6D4F30] dark:text-[#B89D74]">@{p.authorUsername} • {p.categoryName}</span>
                </div>

                {p.visibility === 1 ? (
                  <Link to={`/poems/${p.slug}`} className="mt-1.5 block break-words font-display text-2xl font-bold hover:text-[#7C1B1B]">
                    {p.title}
                  </Link>
                ) : (
                  <div className="mt-1.5 flex items-center gap-2 break-words font-display text-2xl font-bold">
                    <Lock className="h-4 w-4 shrink-0 text-amber-600" /> <span>{p.title}</span>
                  </div>
                )}

                <p className="mt-1 break-words text-xs italic text-[#5E4226] dark:text-[#C4AC86]">{p.publicExcerpt}</p>
              </div>

              <div className="flex shrink-0 flex-wrap items-center gap-2">
                {p.visibility === 1 && p.publicationStatus === 2 && (
                  <button
                    type="button"
                    onClick={() => handleToggleFeature(p)}
                    className={`inline-flex items-center gap-1 rounded-full px-3.5 py-1.5 text-xs font-semibold ${
                      p.isFeatured
                        ? 'bg-amber-100 text-amber-800 dark:bg-amber-950/50 dark:text-amber-300'
                        : 'border border-[#C8A569] hover:bg-[#FBF4DF] dark:border-[#4B3621]'
                    }`}
                  >
                    <Star className={`h-3.5 w-3.5 ${p.isFeatured ? 'fill-current' : ''}`} />
                    {p.isFeatured ? 'Featured' : 'Feature'}
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => handleRemove(p)}
                  className="inline-flex items-center gap-1 rounded-full border border-rose-200 px-3.5 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 dark:border-rose-900/50 dark:text-rose-400"
                >
                  <Trash2 className="h-3.5 w-3.5" /> Remove
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
