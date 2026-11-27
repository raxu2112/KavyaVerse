import { useCallback, useEffect, useState } from 'react';
import { Ban, CheckCircle, Search, ShieldOff, Users } from 'lucide-react';
import { adminApi } from '../../api/adminApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';
import { useDebounce } from '../../hooks/useDebounce';

export default function AdminUsersPage({ writersOnly = false }) {
  const [users, setUsers] = useState([]);
  const [search, setSearch] = useState('');
  const debouncedSearch = useDebounce(search, 300);
  const [loading, setLoading] = useState(true);
  const [statusMsg, setStatusMsg] = useState({ type: '', text: '' });

  const loadUsers = useCallback(() => {
    setLoading(true);
    adminApi
      .getUsers({ search: debouncedSearch.trim() || undefined, writersOnly, page: 1, pageSize: 40 })
      .then((res) => setUsers(res.data?.data?.items || []))
      .catch((err) => setStatusMsg({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, [debouncedSearch, writersOnly]);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const handleStatusChange = async (user, nextActive, nextSuspended) => {
    setStatusMsg({ type: '', text: '' });
    try {
      await adminApi.updateUserStatus(user.id, {
        isActive: nextActive,
        isSuspended: nextSuspended,
        suspensionReason: nextSuspended ? 'Suspended by administrator.' : null,
      });
      setStatusMsg({ type: 'success', text: `Updated status for @${user.username}.` });
      loadUsers();
    } catch (err) {
      setStatusMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="font-display text-3xl font-bold">
            {writersOnly ? 'Manage Writers' : 'Manage Users'}
          </h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Activate, deactivate, or suspend accounts and review user roles.
          </p>
        </div>

        <WriterPenInput
          id="adminUsersSearch"
          type="text"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder="Search name, username, email..."
          ariaLabel="Search users"
          size="sm"
          roundedClass="rounded-full"
          className="w-full sm:w-72"
          leftAdornment={<Search className="pointer-events-none absolute left-3 top-1/2 z-10 h-4 w-4 -translate-y-1/2 text-[#6D4F30]" />}
        />
      </div>

      {statusMsg.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${
          statusMsg.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
        }`}>
          {statusMsg.text}
        </div>
      )}

      {loading ? (
        <ListSkeleton count={4} />
      ) : users.length === 0 ? (
        <EmptyState
          icon={Users}
          title={writersOnly ? 'No Writers Found' : 'No Users Found'}
          description="Try adjusting your search query."
        />
      ) : (
        <div className="space-y-3">
          {users.map((u) => (
            <div
              key={u.id}
              className="flex flex-col justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] lg:flex-row lg:items-center"
            >
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="font-semibold">{u.fullName}</span>
                  <span className="text-xs text-[#7C1B1B] dark:text-[#E8C678]">@{u.username}</span>
                  {u.roles?.map((r) => (
                    <span key={r} className="rounded-full bg-[#FBF4DF] px-2.5 py-0.5 text-[11px] font-semibold dark:bg-[#19120D]">
                      {r}
                    </span>
                  ))}
                  {!u.isActive && (
                    <span className="rounded-full bg-slate-200 px-2.5 py-0.5 text-[11px] font-semibold text-slate-700 dark:bg-slate-800 dark:text-slate-300">
                      Deactivated
                    </span>
                  )}
                  {u.isSuspended && (
                    <span className="rounded-full bg-rose-100 px-2.5 py-0.5 text-[11px] font-semibold text-rose-700 dark:bg-rose-950/50 dark:text-rose-300">
                      Suspended
                    </span>
                  )}
                </div>
                <div className="mt-1 break-all text-xs text-[#6D4F30] dark:text-[#B89D74]">
                  {u.email} • {u.poemCount} poems ({u.publishedPoemCount} published)
                </div>
              </div>

              <div className="flex shrink-0 flex-wrap gap-2">
                {u.isSuspended ? (
                  <button
                    type="button"
                    onClick={() => handleStatusChange(u, true, false)}
                    className="inline-flex items-center gap-1 rounded-full bg-emerald-600 px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700"
                  >
                    <CheckCircle className="h-3.5 w-3.5" /> Lift Suspension
                  </button>
                ) : (
                  <button
                    type="button"
                    onClick={() => handleStatusChange(u, u.isActive, true)}
                    className="inline-flex items-center gap-1 rounded-full border border-amber-300 px-3.5 py-1.5 text-xs font-semibold text-amber-800 hover:bg-amber-50 dark:border-amber-800 dark:text-amber-300"
                  >
                    <Ban className="h-3.5 w-3.5" /> Suspend
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => handleStatusChange(u, !u.isActive, u.isSuspended)}
                  className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                >
                  <ShieldOff className="h-3.5 w-3.5" />
                  {u.isActive ? 'Deactivate' : 'Activate'}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
