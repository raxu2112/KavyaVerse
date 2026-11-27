import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Activity, BookOpen, Eye, Feather, FileText, Heart, Lock, PenSquare, ShieldAlert } from 'lucide-react';
import { poemsApi } from '../../api/poemsApi';
import { StatsGridSkeleton } from '../../components/common/LoadingSkeleton';
import { useAuth } from '../../context/AuthContext';
import { getPublicationStatusLabel, getVisibilityLabel } from '../../utils/poemConstants';

export default function DashboardOverviewPage() {
  const { user } = useAuth();
  const [dashboard, setDashboard] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    poemsApi
      .getWriterDashboard()
      .then((res) => setDashboard(res.data?.data ?? null))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  const statCards = [
    { label: 'Total Poems', value: dashboard?.totalPoems ?? 0, icon: BookOpen },
    { label: 'Published Poems', value: dashboard?.publishedPoems ?? 0, icon: FileText },
    { label: 'Private Poems', value: dashboard?.privatePoems ?? 0, icon: Lock },
    { label: 'Draft Poems', value: dashboard?.draftPoems ?? 0, icon: PenSquare },
    { label: 'Total Views', value: dashboard?.totalViews ?? 0, icon: Eye },
    { label: 'Total Likes', value: dashboard?.totalLikes ?? 0, icon: Heart },
    { label: 'Pending Access Requests', value: dashboard?.pendingAccessRequests ?? 0, icon: ShieldAlert },
  ];

  return (
    <div className="space-y-6">
      <div className="relative overflow-hidden rounded-3xl border border-[#C8A569] bg-gradient-to-br from-[#F7ECCE] via-[#F7ECCE] to-[#EFE0BC] p-6 shadow-sm dark:border-[#4B3621] dark:from-[#261A13] dark:via-[#1E1510] dark:to-[#19120D] sm:p-7">
        <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div className="min-w-0">
            <div className="mb-1.5 inline-flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-widest text-[#B3822B] dark:text-[#D99B38]">
              <Feather className="h-3.5 w-3.5" /> Writer&apos;s Atelier
            </div>
            <h1 className="font-display truncate text-3xl font-bold">Welcome to your desk, {user?.fullName}</h1>
            <p className="font-poetry mt-1 text-sm text-[#5E4226] dark:text-[#C4AC86]">
              Manage your manuscripts, privacy settings, and reader engagement.
            </p>
          </div>
          <Link
            to="/dashboard/write"
            className="inline-flex shrink-0 items-center justify-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white shadow-sm transition-colors hover:bg-[#651313]"
          >
            <PenSquare className="h-4 w-4" />
            Write New Poem
          </Link>
        </div>
      </div>

      {loading ? (
        <StatsGridSkeleton count={7} />
      ) : (
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
          {statCards.map((card) => {
            const Icon = card.icon;
            return (
              <div
                key={card.label}
                className="rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 shadow-xs dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-5"
              >
                <div className="flex items-center justify-between gap-2 text-[11px] font-semibold uppercase tracking-wider text-[#6D4F30] dark:text-[#B89D74] sm:text-xs">
                  <span className="truncate">{card.label}</span>
                  <Icon className="h-4 w-4 shrink-0 text-[#7C1B1B] dark:text-[#E8C678]" />
                </div>
                <div className="mt-2 font-display text-3xl font-bold sm:text-4xl">{card.value}</div>
              </div>
            );
          })}
        </div>
      )}

      <div className="grid gap-6 lg:grid-cols-2">
        <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-6">
          <div className="mb-4 flex items-center justify-between">
            <h2 className="font-display text-2xl font-bold">Recent Writings</h2>
            <Link to="/dashboard/poems" className="text-xs font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
              Manage all
            </Link>
          </div>
          {loading ? (
            <p className="text-sm text-[#6D4F30]">Loading...</p>
          ) : dashboard?.recentPoems?.length ? (
            <div className="space-y-3">
              {dashboard.recentPoems.map((poem) => (
                <div
                  key={poem.id}
                  className="flex items-center justify-between gap-3 rounded-2xl border border-[#DFCA9F] bg-[#FBF4DF] px-4 py-3 dark:border-[#4B3621] dark:bg-[#19120D]"
                >
                  <div className="min-w-0 flex-1">
                    <Link to={`/poems/${poem.slug}`} className="block truncate font-semibold hover:text-[#7C1B1B]">
                      {poem.title}
                    </Link>
                    <p className="truncate text-xs text-[#6D4F30] dark:text-[#B89D74]">
                      {getPublicationStatusLabel(poem.publicationStatus)} • {getVisibilityLabel(poem.visibility)} • {poem.viewCount} views
                    </p>
                  </div>
                  <Link
                    to={`/dashboard/poems/${poem.id}/edit`}
                    className="shrink-0 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3 py-1 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:bg-[#1E1510]"
                  >
                    Edit
                  </Link>
                </div>
              ))}
            </div>
          ) : (
            <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">You haven&apos;t created any poems yet.</p>
          )}
        </div>

        <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-6">
          <div className="mb-4 flex items-center gap-2">
            <Activity className="h-5 w-5 text-[#7C1B1B] dark:text-[#E8C678]" />
            <h2 className="font-display text-2xl font-bold">Recent Activity</h2>
          </div>
          {loading ? (
            <p className="text-sm text-[#6D4F30]">Loading...</p>
          ) : dashboard?.recentActivity?.length ? (
            <ul className="space-y-3">
              {dashboard.recentActivity.map((act) => (
                <li
                  key={act.id}
                  className="flex items-start justify-between gap-3 border-b border-[#DFCA9F] pb-2.5 text-sm last:border-0 dark:border-[#4B3621]"
                >
                  <div className="min-w-0 flex-1">
                    <div className="break-words font-medium">{act.details || act.action}</div>
                    <div className="text-xs text-[#6D4F30] dark:text-[#B89D74]">{act.action}</div>
                  </div>
                  <span className="shrink-0 text-xs text-[#6D4F30] dark:text-[#B89D74]">
                    {new Date(act.createdAt).toLocaleDateString()}
                  </span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">No recent activity recorded yet.</p>
          )}
        </div>
      </div>
    </div>
  );
}
