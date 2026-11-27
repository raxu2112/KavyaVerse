import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { BookOpen, Check, Copy, Edit3, Eye, Globe, Link2, Lock, PenSquare, Search, Trash2 } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';
import PaginationControls from '../../components/common/PaginationControls';
import { useDebounce } from '../../hooks/useDebounce';
import { getContentTypeLabel, getPublicationStatusLabel, getVisibilityLabel, PUBLICATION_STATUSES, VISIBILITY_OPTIONS } from '../../utils/poemConstants';

export default function MyPoemsPage() {
  const [result, setResult] = useState({ items: [], totalCount: 0, page: 1, totalPages: 1 });
  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 300);
  const [filters, setFilters] = useState({ status: '', visibility: '', page: 1 });
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState({ type: '', text: '' });
  const [copiedId, setCopiedId] = useState(null);
  const [confirmDeleteId, setConfirmDeleteId] = useState(null);

  const loadPoems = useCallback(() => {
    setLoading(true);
    const params = { page: filters.page, pageSize: 10 };
    if (debouncedSearch.trim()) params.search = debouncedSearch.trim();
    if (filters.status) params.status = Number(filters.status);
    if (filters.visibility) params.visibility = Number(filters.visibility);

    poemsApi
      .getMyPoems(params)
      .then((res) => setResult(res.data?.data || { items: [], totalCount: 0, page: 1, totalPages: 1 }))
      .catch((err) => setMessage({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, [filters, debouncedSearch]);

  useEffect(() => {
    loadPoems();
  }, [loadPoems]);

  const handleTogglePublish = async (poem) => {
    setMessage({ type: '', text: '' });
    try {
      if (poem.publicationStatus === 2) {
        await poemsApi.unpublishPoem(poem.id);
        setMessage({ type: 'success', text: `"${poem.title}" moved to Drafts.` });
      } else {
        await poemsApi.publishPoem(poem.id);
        setMessage({ type: 'success', text: `"${poem.title}" published.` });
      }
      loadPoems();
    } catch (err) {
      setMessage({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleVisibilityChange = async (poemId, visibility) => {
    setMessage({ type: '', text: '' });
    try {
      await poemsApi.updateVisibility(poemId, Number(visibility));
      setMessage({ type: 'success', text: 'Visibility updated.' });
      loadPoems();
    } catch (err) {
      setMessage({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleDelete = async (poemId) => {
    try {
      await poemsApi.deletePoem(poemId);
      setConfirmDeleteId(null);
      setMessage({ type: 'success', text: 'Poem deleted.' });
      loadPoems();
    } catch (err) {
      setMessage({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleCopyDirectLink = async (poem) => {
    try {
      const res = await poemsApi.getPoemById(poem.id);
      const detail = res.data?.data;
      const url = detail?.unlistedToken
        ? `${window.location.origin}/poems/${detail.slug}?token=${encodeURIComponent(detail.unlistedToken)}`
        : `${window.location.origin}/poems/${poem.slug}`;
      await navigator.clipboard.writeText(url);
      setCopiedId(poem.id);
      setTimeout(() => setCopiedId(null), 2000);
    } catch (err) {
      setMessage({ type: 'error', text: extractApiError(err) });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="font-display text-3xl font-bold">My Poems &amp; Writings</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Manage drafts, visibility, and published works ({result.totalCount} total).
          </p>
        </div>
        <Link
          to="/dashboard/write"
          className="inline-flex w-fit items-center justify-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-[#651313]"
        >
          <PenSquare className="h-4 w-4" />
          Write New Poem
        </Link>
      </div>

      {message.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${
          message.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
        }`}>
          {message.text}
        </div>
      )}

      <div className="grid grid-cols-1 gap-3 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 dark:border-[#4B3621] dark:bg-[#1E1510] sm:grid-cols-4">
        <WriterPenInput
          id="myPoemsSearch"
          type="text"
          value={searchInput}
          onChange={(e) => {
            setSearchInput(e.target.value);
            setFilters((p) => ({ ...p, page: 1 }));
          }}
          placeholder="Search your poems..."
          ariaLabel="Search your poems"
          size="sm"
          className="sm:col-span-2"
          leftAdornment={<Search className="pointer-events-none absolute left-3 top-1/2 z-10 h-4 w-4 -translate-y-1/2 text-[#6D4F30]" />}
        />
        <select
          aria-label="Filter by status"
          value={filters.status}
          onChange={(e) => setFilters((p) => ({ ...p, status: e.target.value, page: 1 }))}
          className="rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
        >
          <option value="">All Statuses</option>
          {PUBLICATION_STATUSES.map((s) => (
            <option key={s.value} value={s.value}>{s.label}</option>
          ))}
        </select>
        <select
          aria-label="Filter by visibility"
          value={filters.visibility}
          onChange={(e) => setFilters((p) => ({ ...p, visibility: e.target.value, page: 1 }))}
          className="rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
        >
          <option value="">All Visibilities</option>
          {VISIBILITY_OPTIONS.map((v) => (
            <option key={v.value} value={v.value}>{v.label}</option>
          ))}
        </select>
      </div>

      {loading ? (
        <ListSkeleton count={4} />
      ) : result.items.length === 0 ? (
        <EmptyState
          icon={BookOpen}
          title="No Poems Found"
          description="You don't have any poems matching this view yet. Start composing a draft or publish a new piece."
          actionLabel="Write New Poem"
          actionTo="/dashboard/write"
        />
      ) : (
        <>
          <div className="space-y-4">
            {result.items.map((poem) => (
              <div
                key={poem.id}
                className="rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510]"
              >
                <div className="flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2 text-xs">
                      <span className="rounded-full bg-[#7C1B1B]/10 px-2.5 py-0.5 font-semibold text-[#7C1B1B] dark:text-[#E8C678]">
                        {getContentTypeLabel(poem.contentType)}
                      </span>
                      <span className={`rounded-full px-2.5 py-0.5 font-semibold ${
                        poem.publicationStatus === 2
                          ? 'bg-emerald-100 text-emerald-700 dark:bg-emerald-950/50 dark:text-emerald-300'
                          : 'bg-amber-100 text-amber-800 dark:bg-amber-950/50 dark:text-amber-300'
                      }`}>
                        {getPublicationStatusLabel(poem.publicationStatus)}
                      </span>
                      <span className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-2.5 py-0.5 dark:border-[#4B3621]">
                        {poem.visibility === 2 ? <Lock className="h-3 w-3" /> : poem.visibility === 3 ? <Link2 className="h-3 w-3" /> : <Globe className="h-3 w-3" />}
                        {getVisibilityLabel(poem.visibility)}
                      </span>
                      <span className="text-[#6D4F30] dark:text-[#B89D74]">{poem.language} • {poem.viewCount} views</span>
                    </div>

                    <Link to={`/poems/${poem.slug}`} className="mt-2 block break-words font-display text-2xl font-bold hover:text-[#7C1B1B]">
                      {poem.title}
                    </Link>
                    <p className="mt-1 line-clamp-2 text-xs text-[#5E4226] dark:text-[#C4AC86]">{poem.excerpt}</p>
                  </div>

                  <div className="flex flex-wrap items-center gap-2">
                    <select
                      aria-label={`Change visibility for ${poem.title}`}
                      value={poem.visibility}
                      onChange={(e) => handleVisibilityChange(poem.id, e.target.value)}
                      className="rounded-full border border-[#C8A569] bg-[#FBF4DF] px-3 py-1.5 text-xs font-medium dark:border-[#4B3621] dark:bg-[#19120D]"
                    >
                      {VISIBILITY_OPTIONS.map((v) => (
                        <option key={v.value} value={v.value}>{v.label}</option>
                      ))}
                    </select>

                    <button
                      type="button"
                      onClick={() => handleTogglePublish(poem)}
                      className="rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]"
                    >
                      {poem.publicationStatus === 2 ? 'Unpublish' : 'Publish'}
                    </button>

                    {poem.visibility === 3 && (
                      <button
                        type="button"
                        onClick={() => handleCopyDirectLink(poem)}
                        className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                      >
                        {copiedId === poem.id ? <Check className="h-3.5 w-3.5 text-emerald-600" /> : <Copy className="h-3.5 w-3.5" />}
                        {copiedId === poem.id ? 'Copied' : 'Direct Link'}
                      </button>
                    )}

                    <Link
                      to={`/poems/${poem.slug}`}
                      className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                    >
                      <Eye className="h-3.5 w-3.5" /> Read
                    </Link>

                    <Link
                      to={`/dashboard/poems/${poem.id}/edit`}
                      className="inline-flex items-center gap-1 rounded-full bg-[#7C1B1B]/10 px-3.5 py-1.5 text-xs font-semibold text-[#7C1B1B] hover:bg-[#7C1B1B]/20 dark:text-[#E8C678]"
                    >
                      <Edit3 className="h-3.5 w-3.5" /> Edit
                    </Link>

                    {confirmDeleteId === poem.id ? (
                      <div className="flex items-center gap-1">
                        <button
                          type="button"
                          onClick={() => handleDelete(poem.id)}
                          className="rounded-full bg-rose-600 px-3 py-1.5 text-xs font-semibold text-white"
                        >
                          Confirm
                        </button>
                        <button
                          type="button"
                          onClick={() => setConfirmDeleteId(null)}
                          className="rounded-full border border-[#C8A569] px-2.5 py-1.5 text-xs"
                        >
                          Cancel
                        </button>
                      </div>
                    ) : (
                      <button
                        type="button"
                        onClick={() => setConfirmDeleteId(poem.id)}
                        className="inline-flex items-center gap-1 rounded-full border border-rose-200 px-3 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 dark:border-rose-900/50 dark:text-rose-400"
                      >
                        <Trash2 className="h-3.5 w-3.5" /> Delete
                      </button>
                    )}
                  </div>
                </div>
              </div>
            ))}
          </div>

          <PaginationControls
            page={result.page}
            totalPages={result.totalPages}
            onPageChange={(nextPage) => setFilters((p) => ({ ...p, page: nextPage }))}
          />
        </>
      )}
    </div>
  );
}
