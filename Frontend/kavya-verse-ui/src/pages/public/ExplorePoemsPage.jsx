import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { BookOpen, Filter, RotateCcw, Search, X } from 'lucide-react';
import { poemsApi } from '../../api/poemsApi';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton } from '../../components/common/LoadingSkeleton';
import PaginationControls from '../../components/common/PaginationControls';
import PoemCard from '../../components/poems/PoemCard';
import { useDebounce } from '../../hooks/useDebounce';
import { CONTENT_TYPES, LANGUAGES } from '../../utils/poemConstants';

export default function ExplorePoemsPage({
  defaultContentType = '',
  pageTitle = 'Explore Writings',
  pageSubtitle = 'Discover poems, shayari, quotes, and stories shared publicly by our writers.',
}) {
  const [searchParams, setSearchParams] = useSearchParams();

  const [categories, setCategories] = useState([]);
  const [tags, setTags] = useState([]);
  const [result, setResult] = useState({ items: [], page: 1, totalPages: 1, totalCount: 0 });
  const [loading, setLoading] = useState(true);

  const [searchInput, setSearchInput] = useState(searchParams.get('search') || '');
  const debouncedSearch = useDebounce(searchInput, 300);

  const [filters, setFilters] = useState({
    categorySlug: searchParams.get('category') || '',
    contentType: searchParams.get('contentType') || defaultContentType,
    language: searchParams.get('language') || '',
    tag: searchParams.get('tag') || '',
    sortBy: searchParams.get('sortBy') || 'newest',
    page: Math.max(1, Number(searchParams.get('page') || 1)),
  });

  useEffect(() => {
    setSearchInput(searchParams.get('search') || '');
    setFilters((prev) => ({
      ...prev,
      contentType: defaultContentType || searchParams.get('contentType') || '',
      categorySlug: searchParams.get('category') || '',
      language: searchParams.get('language') || '',
      tag: searchParams.get('tag') || '',
      sortBy: searchParams.get('sortBy') || prev.sortBy,
      page: Math.max(1, Number(searchParams.get('page') || 1)),
    }));
  }, [defaultContentType, searchParams]);

  useEffect(() => {
    Promise.all([poemsApi.getCategories(), poemsApi.getPopularTags(20)])
      .then(([catRes, tagRes]) => {
        setCategories(catRes.data?.data || []);
        setTags(tagRes.data?.data || []);
      })
      .catch(() => {});
  }, []);

  useEffect(() => {
    setLoading(true);
    const params = {
      page: filters.page,
      pageSize: 9,
      sortBy: filters.sortBy,
    };
    if (debouncedSearch.trim()) params.search = debouncedSearch.trim();
    if (filters.categorySlug) params.categorySlug = filters.categorySlug;
    if (filters.contentType) params.contentType = Number(filters.contentType);
    if (filters.language) params.language = filters.language;
    if (filters.tag) params.tag = filters.tag;

    poemsApi
      .getPublicPoems(params)
      .then((res) => setResult(res.data?.data || { items: [], page: 1, totalPages: 1, totalCount: 0 }))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, [filters, debouncedSearch]);

  const syncUrlParams = (nextFilters, nextSearch) => {
    const nextParams = new URLSearchParams();
    if (nextSearch.trim()) nextParams.set('search', nextSearch.trim());
    if (nextFilters.categorySlug) nextParams.set('category', nextFilters.categorySlug);
    if (nextFilters.contentType && !defaultContentType) nextParams.set('contentType', String(nextFilters.contentType));
    if (nextFilters.language) nextParams.set('language', nextFilters.language);
    if (nextFilters.tag) nextParams.set('tag', nextFilters.tag);
    if (nextFilters.sortBy && nextFilters.sortBy !== 'newest') nextParams.set('sortBy', nextFilters.sortBy);
    if (nextFilters.page > 1) nextParams.set('page', String(nextFilters.page));
    setSearchParams(nextParams, { replace: true });
  };

  const updateFilter = (key, value) => {
    const next = { ...filters, [key]: value, page: 1 };
    setFilters(next);
    syncUrlParams(next, searchInput);
  };

  const handleSearchChange = (value) => {
    setSearchInput(value);
    const next = { ...filters, page: 1 };
    setFilters(next);
    syncUrlParams(next, value);
  };

  const handlePageChange = (nextPage) => {
    const next = { ...filters, page: nextPage };
    setFilters(next);
    syncUrlParams(next, searchInput);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };

  const handleResetFilters = () => {
    setSearchInput('');
    const next = {
      categorySlug: '',
      contentType: defaultContentType || '',
      language: '',
      tag: '',
      sortBy: 'newest',
      page: 1,
    };
    setFilters(next);
    setSearchParams(new URLSearchParams(), { replace: true });
  };

  const hasActiveFilters = Boolean(
    searchInput.trim() ||
      filters.categorySlug ||
      (!defaultContentType && filters.contentType) ||
      filters.language ||
      filters.tag ||
      filters.sortBy !== 'newest'
  );

  return (
    <div className="mx-auto max-w-7xl px-4 py-8 sm:px-6 sm:py-10">
      <div className="mb-6 flex flex-col justify-between gap-3 sm:mb-8 sm:flex-row sm:items-end">
        <div>
          <h1 className="font-display text-3xl font-bold sm:text-4xl">{pageTitle}</h1>
          <p className="mt-1.5 text-sm text-[#5E4226] dark:text-[#C4AC86]">{pageSubtitle}</p>
        </div>
        {hasActiveFilters && (
          <button
            type="button"
            onClick={handleResetFilters}
            className="inline-flex w-fit items-center gap-1.5 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-1.5 text-xs font-semibold text-[#5E4226] transition-colors hover:border-[#7C1B1B] hover:text-[#7C1B1B] dark:border-[#4B3621] dark:bg-[#1E1510] dark:text-[#C4AC86]"
          >
            <RotateCcw className="h-3.5 w-3.5" /> Reset Filters
          </button>
        )}
      </div>

      {/* Filter Bar */}
      <div className="mb-8 rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-4 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-5">
        <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-5">
          <WriterPenInput
            id="exploreSearch"
            type="text"
            value={searchInput}
            onChange={(e) => handleSearchChange(e.target.value)}
            placeholder="Search by title, author, or keywords..."
            ariaLabel="Search writings"
            size="sm"
            className="lg:col-span-2"
            leftAdornment={<Search className="pointer-events-none absolute left-3 top-1/2 z-10 h-4 w-4 -translate-y-1/2 text-[#6D4F30]" />}
            rightAdornment={
              searchInput ? (
                <button
                  type="button"
                  onClick={() => handleSearchChange('')}
                  aria-label="Clear search"
                  className="absolute right-2.5 top-1/2 z-30 -translate-y-1/2 rounded-full p-1 text-[#6D4F30] hover:text-[#2A180B] dark:hover:text-white"
                >
                  <X className="h-3.5 w-3.5" />
                </button>
              ) : null
            }
          />

          <select
            aria-label="Filter by category"
            value={filters.categorySlug}
            onChange={(e) => updateFilter('categorySlug', e.target.value)}
            className="rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
          >
            <option value="">All Categories</option>
            {categories.map((c) => (
              <option key={c.id} value={c.slug}>{c.name}</option>
            ))}
          </select>

          <select
            aria-label="Filter by language"
            value={filters.language}
            onChange={(e) => updateFilter('language', e.target.value)}
            className="rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
          >
            <option value="">All Languages</option>
            {LANGUAGES.map((lang) => (
              <option key={lang} value={lang}>{lang}</option>
            ))}
          </select>

          <select
            aria-label="Sort results"
            value={filters.sortBy}
            onChange={(e) => updateFilter('sortBy', e.target.value)}
            className="rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
          >
            <option value="newest">Newest First</option>
            <option value="popular">Most Viewed</option>
            <option value="trending">Trending</option>
            <option value="mostLiked">Most Liked</option>
          </select>
        </div>

        <div className="mt-4 flex flex-wrap items-center gap-2">
          {!defaultContentType && (
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="inline-flex items-center gap-1 text-xs font-semibold text-[#6D4F30]">
                <Filter className="h-3.5 w-3.5" /> Type:
              </span>
              <button
                type="button"
                onClick={() => updateFilter('contentType', '')}
                className={`rounded-full px-3 py-1 text-xs font-medium transition-colors ${
                  !filters.contentType
                    ? 'bg-[#7C1B1B] text-white'
                    : 'bg-[#FBF4DF] text-[#5E4226] hover:text-[#7C1B1B] dark:bg-[#19120D] dark:text-[#C4AC86]'
                }`}
              >
                All
              </button>
              {CONTENT_TYPES.map((ct) => (
                <button
                  key={ct.value}
                  type="button"
                  onClick={() => updateFilter('contentType', String(ct.value))}
                  className={`rounded-full px-3 py-1 text-xs font-medium transition-colors ${
                    String(filters.contentType) === String(ct.value)
                      ? 'bg-[#7C1B1B] text-white'
                      : 'bg-[#FBF4DF] text-[#5E4226] hover:text-[#7C1B1B] dark:bg-[#19120D] dark:text-[#C4AC86]'
                  }`}
                >
                  {ct.label}
                </button>
              ))}
            </div>
          )}

          {tags.length > 0 && (
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="text-xs font-semibold text-[#6D4F30]">Tags:</span>
              {filters.tag && (
                <button
                  type="button"
                  onClick={() => updateFilter('tag', '')}
                  className="rounded-full bg-rose-100 px-2.5 py-0.5 text-xs font-semibold text-rose-700 dark:bg-rose-950/40 dark:text-rose-300"
                >
                  Clear #{filters.tag} ×
                </button>
              )}
              {tags.slice(0, 10).map((t) => (
                <button
                  key={t.id}
                  type="button"
                  onClick={() => updateFilter('tag', filters.tag === t.slug ? '' : t.slug)}
                  className={`rounded-full px-2.5 py-0.5 text-xs transition-colors ${
                    filters.tag === t.slug || filters.tag === t.name
                      ? 'bg-[#7C1B1B] text-white'
                      : 'bg-[#FBF4DF] text-[#6D4F30] hover:text-[#7C1B1B] dark:bg-[#19120D] dark:text-[#B89D74]'
                  }`}
                >
                  #{t.name}
                </button>
              ))}
            </div>
          )}
        </div>
      </div>

      {/* Results */}
      {loading ? (
        <CardGridSkeleton count={6} />
      ) : result.items.length === 0 ? (
        <EmptyState
          icon={BookOpen}
          title="No Matching Works Found"
          description="Try broadening your keywords or resetting your category, language, or tag filters."
          actionLabel={hasActiveFilters ? 'Reset Filters' : 'Explore Home'}
          onAction={hasActiveFilters ? handleResetFilters : undefined}
          actionTo={hasActiveFilters ? undefined : '/'}
        />
      ) : (
        <>
          <div className="mb-4 flex flex-wrap items-center justify-between gap-2 text-xs text-[#6D4F30] dark:text-[#B89D74]">
            <span>Showing {result.items.length} of {result.totalCount} published works</span>
            {String(filters.contentType) === '2' && (
              <span className="font-royal text-[11px] font-semibold uppercase tracking-widest text-[#7C1B1B] dark:text-[#E8C678]">
                ❈ Mehfil-e-Shayari • Shayar Folios ❈
              </span>
            )}
          </div>
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
            {result.items.map((poem) => (
              <PoemCard key={poem.id} poem={poem} />
            ))}
          </div>

          <PaginationControls
            page={result.page}
            totalPages={result.totalPages}
            onPageChange={handlePageChange}
          />
        </>
      )}
    </div>
  );
}
