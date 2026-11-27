import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Ban, Check, Inbox, Lock, Send, X } from 'lucide-react';
import { accessRequestsApi } from '../../api/accessRequestsApi';
import { extractApiError } from '../../api/axiosClient';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';

const STATUS_META = {
  1: { label: 'Pending', badge: 'bg-amber-100 text-amber-800 dark:bg-amber-950/50 dark:text-amber-300' },
  2: { label: 'Approved', badge: 'bg-emerald-100 text-emerald-700 dark:bg-emerald-950/50 dark:text-emerald-300' },
  3: { label: 'Rejected', badge: 'bg-rose-100 text-rose-700 dark:bg-rose-950/50 dark:text-rose-300' },
  4: { label: 'Revoked', badge: 'bg-slate-200 text-slate-700 dark:bg-slate-800 dark:text-slate-300' },
};

export default function AccessRequestsPage() {
  const [activeTab, setActiveTab] = useState('received');
  const [statusFilter, setStatusFilter] = useState('');
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [feedback, setFeedback] = useState({ type: '', text: '' });
  const [busyId, setBusyId] = useState(null);

  const loadRequests = useCallback(() => {
    setLoading(true);
    const params = {
      page: 1,
      pageSize: 30,
      status: statusFilter ? Number(statusFilter) : undefined,
    };

    const call = activeTab === 'received' ? accessRequestsApi.getReceived(params) : accessRequestsApi.getSent(params);
    call
      .then((res) => setItems(res.data?.data?.items || []))
      .catch((err) => setFeedback({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, [activeTab, statusFilter]);

  useEffect(() => {
    loadRequests();
  }, [loadRequests]);

  const handleAction = async (actionFn, id, successText) => {
    setBusyId(id);
    setFeedback({ type: '', text: '' });
    try {
      await actionFn(id);
      setFeedback({ type: 'success', text: successText });
      loadRequests();
    } catch (err) {
      setFeedback({ type: 'error', text: extractApiError(err) });
    } finally {
      setBusyId(null);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="font-display text-3xl font-bold">Private Access Requests</h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Approve, decline, or revoke per-poem access for your private writings and track your outgoing requests.
          </p>
        </div>

        <select
          aria-label="Filter access requests by status"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          className="w-fit rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-2 text-xs font-semibold dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <option value="">All Statuses</option>
          <option value="1">Pending</option>
          <option value="2">Approved</option>
          <option value="3">Rejected</option>
          <option value="4">Revoked</option>
        </select>
      </div>

      <div className="flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => setActiveTab('received')}
          className={`inline-flex items-center gap-2 rounded-full px-4 py-2 text-xs font-semibold transition-colors ${
            activeTab === 'received'
              ? 'bg-[#7C1B1B] text-white'
              : 'border border-[#C8A569] bg-[#F7ECCE] text-[#5E4226] dark:border-[#4B3621] dark:bg-[#1E1510] dark:text-[#C4AC86]'
          }`}
        >
          <Inbox className="h-3.5 w-3.5" />
          Requests Received
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('sent')}
          className={`inline-flex items-center gap-2 rounded-full px-4 py-2 text-xs font-semibold transition-colors ${
            activeTab === 'sent'
              ? 'bg-[#7C1B1B] text-white'
              : 'border border-[#C8A569] bg-[#F7ECCE] text-[#5E4226] dark:border-[#4B3621] dark:bg-[#1E1510] dark:text-[#C4AC86]'
          }`}
        >
          <Send className="h-3.5 w-3.5" />
          Requests Sent
        </button>
      </div>

      {feedback.text && (
        <div
          className={`rounded-2xl border px-4 py-3 text-sm ${
            feedback.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
              : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
          }`}
        >
          {feedback.text}
        </div>
      )}

      {loading ? (
        <ListSkeleton count={3} />
      ) : items.length === 0 ? (
        <EmptyState
          icon={Lock}
          title={activeTab === 'received' ? 'No Incoming Access Requests' : 'No Outgoing Requests'}
          description={
            activeTab === 'received'
              ? 'Readers who request permission to read your private poems will appear here.'
              : 'When you ask authors for access to private writings, your requests appear here.'
          }
        />
      ) : (
        <div className="space-y-4">
          {items.map((item) => {
            const meta = STATUS_META[item.status] || STATUS_META[1];
            return (
              <div
                key={item.id}
                className="flex flex-col justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] lg:flex-row lg:items-center"
              >
                <div className="flex min-w-0 items-start gap-4">
                  <UserAvatar
                    src={activeTab === 'received' ? item.requesterAvatarUrl : undefined}
                    name={activeTab === 'received' ? item.requesterName : item.authorName}
                    size="md"
                  />
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${meta.badge}`}>
                        {meta.label}
                      </span>
                      <span className="text-xs text-[#6D4F30] dark:text-[#B89D74]">
                        {new Date(item.createdAt).toLocaleString()}
                      </span>
                    </div>

                    <h3 className="mt-1.5 break-words font-display text-xl font-bold">
                      <Link to={`/poems/${item.poemSlug}`} className="hover:text-[#7C1B1B]">
                        {item.poemTitle}
                      </Link>
                    </h3>

                    <p className="text-xs text-[#5E4226] dark:text-[#C4AC86]">
                      {activeTab === 'received' ? (
                        <>
                          Requested by{' '}
                          <Link to={`/writers/${item.requesterUsername}`} className="font-semibold hover:underline">
                            {item.requesterName} (@{item.requesterUsername})
                          </Link>
                        </>
                      ) : (
                        <>
                          Author:{' '}
                          <Link to={`/writers/${item.authorUsername}`} className="font-semibold hover:underline">
                            {item.authorName} (@{item.authorUsername})
                          </Link>
                        </>
                      )}
                    </p>

                    {item.message && (
                      <p className="mt-2 break-words rounded-xl bg-[#FBF4DF] px-3 py-2 text-xs italic text-[#5E4226] dark:bg-[#19120D] dark:text-[#C4AC86]">
                        &ldquo;{item.message}&rdquo;
                      </p>
                    )}
                  </div>
                </div>

                <div className="flex shrink-0 flex-wrap items-center gap-2">
                  {activeTab === 'received' ? (
                    <>
                      {item.status === 1 && (
                        <>
                          <button
                            type="button"
                            disabled={busyId === item.id}
                            onClick={() => handleAction(accessRequestsApi.approve, item.id, `Approved access for @${item.requesterUsername}.`)}
                            className="inline-flex items-center gap-1.5 rounded-full bg-emerald-600 px-4 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                          >
                            <Check className="h-3.5 w-3.5" /> Approve
                          </button>
                          <button
                            type="button"
                            disabled={busyId === item.id}
                            onClick={() => handleAction(accessRequestsApi.reject, item.id, `Rejected request from @${item.requesterUsername}.`)}
                            className="inline-flex items-center gap-1.5 rounded-full border border-rose-200 px-4 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 disabled:opacity-50 dark:border-rose-900/50 dark:text-rose-400"
                          >
                            <X className="h-3.5 w-3.5" /> Reject
                          </button>
                        </>
                      )}
                      {item.status === 2 && item.hasActiveGrant && (
                        <button
                          type="button"
                          disabled={busyId === item.id}
                          onClick={() => handleAction(accessRequestsApi.revoke, item.id, `Revoked access for @${item.requesterUsername}.`)}
                          className="inline-flex items-center gap-1.5 rounded-full border border-rose-200 px-4 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 disabled:opacity-50 dark:border-rose-900/50 dark:text-rose-400"
                        >
                          <Ban className="h-3.5 w-3.5" /> Revoke Access
                        </button>
                      )}
                    </>
                  ) : (
                    item.status === 2 && (
                      <Link
                        to={`/poems/${item.poemSlug}`}
                        className="rounded-full bg-[#7C1B1B] px-4 py-1.5 text-xs font-semibold text-white hover:bg-[#651313]"
                      >
                        Read Poem
                      </Link>
                    )
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
