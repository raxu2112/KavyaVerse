import { useEffect, useState } from 'react';
import { Activity, ShieldCheck } from 'lucide-react';
import { adminApi } from '../../api/adminApi';
import { extractApiError } from '../../api/axiosClient';
import { StatsGridSkeleton } from '../../components/common/LoadingSkeleton';

export default function AdminDashboardPage() {
  const [stats, setStats] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    adminApi
      .getDashboardStats()
      .then((res) => setStats(res.data?.data ?? null))
      .catch((err) => setError(extractApiError(err, 'Failed to load admin metrics.')))
      .finally(() => setLoading(false));
  }, []);

  const cards = stats
    ? [
        { label: 'Total Users', value: stats.totalUsers },
        { label: 'Total Writers', value: stats.totalWriters },
        { label: 'Total Poems', value: stats.totalPoems },
        { label: 'Published Poems', value: stats.publishedPoems },
        { label: 'Private Poems', value: stats.privatePoems },
        { label: 'Pending Reports', value: stats.pendingReports },
        { label: 'Total Comments', value: stats.totalComments },
        { label: 'Total Views', value: stats.totalViews },
      ]
    : [];

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[#7C1B1B] text-white">
          <ShieldCheck className="h-5 w-5" />
        </div>
        <div>
          <h1 className="font-display text-3xl font-bold">Admin Control Center</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Platform health metrics, moderation overview, and audit activity.
          </p>
        </div>
      </div>

      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}

      {loading ? (
        <StatsGridSkeleton count={8} />
      ) : (
        <>
          <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
            {cards.map((item) => (
              <div
                key={item.label}
                className="rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-5"
              >
                <div className="truncate text-[11px] font-semibold uppercase tracking-wider text-[#6D4F30] dark:text-[#B89D74] sm:text-xs">
                  {item.label}
                </div>
                <div className="mt-2 text-2xl font-bold sm:text-3xl">{item.value}</div>
              </div>
            ))}
          </div>

          <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-6">
            <div className="mb-4 flex items-center gap-2">
              <Activity className="h-5 w-5 text-[#7C1B1B] dark:text-[#E8C678]" />
              <h2 className="font-display text-2xl font-bold">Recent Platform Audit Logs</h2>
            </div>
            {stats?.recentActivity?.length ? (
              <div className="space-y-2.5">
                {stats.recentActivity.map((log) => (
                  <div
                    key={log.id}
                    className="flex flex-col justify-between gap-2 border-b border-[#DFCA9F] pb-2.5 text-xs last:border-0 dark:border-[#4B3621] sm:flex-row sm:items-center"
                  >
                    <div className="min-w-0 flex-1 break-words">
                      <span className="font-semibold text-[#7C1B1B] dark:text-[#E8C678]">{log.action}</span>{' '}
                      <span className="text-[#5E4226] dark:text-[#C4AC86]">
                        • {log.details || `${log.entityType} #${log.entityId}`}
                      </span>
                      {log.username && <span className="text-[#6D4F30]"> (by @{log.username})</span>}
                    </div>
                    <span className="shrink-0 text-[#6D4F30] dark:text-[#B89D74]">
                      {new Date(log.createdAt).toLocaleString()}
                    </span>
                  </div>
                ))}
              </div>
            ) : (
              <p className="text-sm text-[#6D4F30]">No activity logs recorded yet.</p>
            )}
          </div>
        </>
      )}
    </div>
  );
}
