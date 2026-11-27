import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Bell, CheckCheck, ExternalLink } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { socialApi } from '../../api/socialApi';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';

export default function NotificationsPage() {
  const [notifications, setNotifications] = useState([]);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadNotifications = useCallback(() => {
    setLoading(true);
    socialApi
      .getNotifications({ page: 1, pageSize: 30, unreadOnly })
      .then((res) => setNotifications(res.data?.data?.items || []))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, [unreadOnly]);

  useEffect(() => {
    loadNotifications();
  }, [loadNotifications]);

  const notifyNavbar = () => {
    window.dispatchEvent(new CustomEvent('kavyaverse:notifications-changed'));
  };

  const handleMarkRead = async (id) => {
    try {
      await socialApi.markNotificationRead(id);
      setNotifications((prev) =>
        prev.map((n) => (n.id === id ? { ...n, isRead: true } : n))
      );
      notifyNavbar();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  const handleMarkAll = async () => {
    try {
      await socialApi.markAllNotificationsRead();
      setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
      notifyNavbar();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div className="flex items-center gap-3">
          <Bell className="h-6 w-6 shrink-0 text-[#7C1B1B] dark:text-[#E8C678]" />
          <div>
            <h1 className="font-display text-3xl font-bold">Notifications</h1>
            <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
              Stay informed on access requests, comments, likes, and new followers.
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setUnreadOnly((prev) => !prev)}
            className={`rounded-full px-4 py-1.5 text-xs font-semibold transition-colors ${
              unreadOnly
                ? 'bg-[#7C1B1B] text-white'
                : 'border border-[#C8A569] bg-[#F7ECCE] dark:border-[#4B3621] dark:bg-[#1E1510]'
            }`}
          >
            {unreadOnly ? 'Showing Unread' : 'All Notifications'}
          </button>
          <button
            type="button"
            onClick={handleMarkAll}
            className="inline-flex items-center gap-1.5 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:bg-[#1E1510]"
          >
            <CheckCheck className="h-3.5 w-3.5 text-emerald-600" /> Mark all read
          </button>
        </div>
      </div>

      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}

      {loading ? (
        <ListSkeleton count={4} />
      ) : notifications.length === 0 ? (
        <EmptyState
          icon={Bell}
          title={unreadOnly ? 'All Caught Up' : 'No Notifications Yet'}
          description="Notifications for private access requests, reader reflections, likes, and follows appear here."
        />
      ) : (
        <div className="space-y-3">
          {notifications.map((n) => (
            <div
              key={n.id}
              className={`flex flex-col justify-between gap-3 rounded-2xl border p-4 transition-colors sm:flex-row sm:items-center ${
                n.isRead
                  ? 'border-[#C8A569] bg-[#F7ECCE] dark:border-[#4B3621] dark:bg-[#1E1510]'
                  : 'border-[#7C1B1B]/40 bg-[#7C1B1B]/5 dark:border-[#D99B38]/40 dark:bg-[#D99B38]/10'
              }`}
            >
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  {!n.isRead && <span className="h-2 w-2 shrink-0 rounded-full bg-[#7C1B1B]" />}
                  <h3 className="text-sm font-semibold">{n.title}</h3>
                  <span className="text-xs text-[#6D4F30] dark:text-[#B89D74]">
                    {new Date(n.createdAt).toLocaleString()}
                  </span>
                </div>
                <p className="mt-1 break-words text-sm text-[#5E4226] dark:text-[#C4AC86]">{n.message}</p>
              </div>

              <div className="flex shrink-0 flex-wrap items-center gap-2">
                {n.actionUrl && (
                  <Link
                    to={n.actionUrl}
                    onClick={() => !n.isRead && handleMarkRead(n.id)}
                    className="inline-flex items-center gap-1 rounded-full bg-[#7C1B1B] px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-[#651313]"
                  >
                    Open <ExternalLink className="h-3 w-3" />
                  </Link>
                )}
                {!n.isRead && (
                  <button
                    type="button"
                    onClick={() => handleMarkRead(n.id)}
                    className="rounded-full border border-[#C8A569] px-3 py-1.5 text-xs font-semibold hover:bg-[#F7ECCE] dark:border-[#4B3621]"
                  >
                    Mark read
                  </button>
                )}
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
