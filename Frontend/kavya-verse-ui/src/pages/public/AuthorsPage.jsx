import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Feather, Search, Users } from 'lucide-react';
import { poemsApi } from '../../api/poemsApi';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';
import { useDebounce } from '../../hooks/useDebounce';

export default function AuthorsPage() {
  const [search, setSearch] = useState('');
  const debouncedSearch = useDebounce(search, 300);
  const [result, setResult] = useState({ items: [], totalCount: 0 });
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setLoading(true);
    poemsApi
      .getWriters({ search: debouncedSearch.trim() || undefined, page: 1, pageSize: 24 })
      .then((res) => setResult(res.data?.data || { items: [], totalCount: 0 }))
      .catch(() => { })
      .finally(() => setLoading(false));
  }, [debouncedSearch]);

  return (
    <div className="mx-auto max-w-6xl px-4 py-8 sm:px-6 sm:py-10">
      <div className="mb-8 flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div className="flex items-center gap-3">
          <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl border border-[#B3822B]/30 bg-[#F7ECCE] text-[#7C1B1B] shadow-xs dark:border-[#5A4223] dark:bg-[#1E1510] dark:text-[#E8C678]">
            <Users className="h-6 w-6" />
          </div>
          <div>
            <h1 className="font-display text-3xl font-bold sm:text-4xl">Our Writers &amp; Poets</h1>
            <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">Discover literary voices sharing public works across KavyaVerse.</p>
          </div>
        </div>

        <WriterPenInput
          id="authorsSearch"
          type="text"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder="Search authors..."
          ariaLabel="Search authors"
          size="sm"
          roundedClass="rounded-full"
          className="w-full sm:w-72"
          leftAdornment={<Search className="pointer-events-none absolute left-3 top-1/2 z-10 h-4 w-4 -translate-y-1/2 text-[#6D4F30]" />}
        />
      </div>

      {loading ? (
        <CardGridSkeleton count={6} />
      ) : result.items.length === 0 ? (
        <EmptyState
          icon={Users}
          title="No Writers Found"
          description={search ? 'No writers matched that search term.' : 'No writers with public works found yet.'}
          actionLabel={search ? 'Clear Search' : undefined}
          onAction={search ? () => setSearch('') : undefined}
        />
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {result.items.map((writer) => (
            <Link
              key={writer.id}
              to={`/writers/${writer.username}`}
              className="group flex flex-col justify-between rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-6 shadow-sm transition-all hover:-translate-y-1 hover:border-[#B3822B]/60 hover:shadow-md dark:border-[#4B3621] dark:bg-[#1E1510]"
            >
              <div>
                <div className="flex items-start justify-between gap-2">
                  <div className="flex min-w-0 items-center gap-4">
                    <UserAvatar src={writer.profilePictureUrl} name={writer.fullName} size="lg" />
                    <div className="min-w-0">
                      <h2 className="truncate font-display text-2xl font-bold group-hover:text-[#7C1B1B] dark:group-hover:text-[#E8C678]">
                        {writer.fullName}
                      </h2>
                      <p className="truncate text-xs font-medium text-[#7C1B1B] dark:text-[#E8C678]">@{writer.username}</p>
                    </div>
                  </div>
                  <Feather className="h-4 w-4 shrink-0 text-[#B3822B]/60 dark:text-[#D99B38]/60" />
                </div>
                {writer.bio && (
                  <p className="font-poetry mt-4 line-clamp-2 border-l-2 border-[#B3822B]/40 pl-3 text-sm text-[#5E4226] dark:border-[#D99B38]/35 dark:text-[#C4AC86]">
                    {writer.bio}
                  </p>
                )}
              </div>
              <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-1 border-t border-[#DFCA9F] pt-3 text-xs text-[#6D4F30] dark:border-[#4B3621] dark:text-[#B89D74]">
                <span><strong>{writer.publicPoemCount}</strong> public poems</span>
                <span><strong>{writer.followersCount}</strong> followers</span>
                <span><strong>{writer.totalViews}</strong> views</span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
