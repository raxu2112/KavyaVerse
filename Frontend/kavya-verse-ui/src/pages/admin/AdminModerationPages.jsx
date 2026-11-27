import { useCallback, useEffect, useState } from 'react';
import { Check, FileText, Flag, KeyRound, MessageSquare, Save, Trash2, X } from 'lucide-react';
import { adminApi } from '../../api/adminApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';

export function AdminCommentsPage() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    adminApi
      .getComments({ page: 1, pageSize: 30 })
      .then((r) => setItems(r.data?.data?.items || []))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, []);

  const handleDelete = async (id) => {
    try {
      await adminApi.deleteComment(id);
      setItems((prev) => prev.filter((c) => c.id !== id));
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="font-display text-3xl font-bold">Moderate Public Comments</h1>
      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}
      {loading ? (
        <ListSkeleton count={3} />
      ) : items.length === 0 ? (
        <EmptyState icon={MessageSquare} title="No Public Comments" description="Reader comments on public poems will appear here for moderation." />
      ) : (
        <div className="space-y-3">
          {items.map((c) => (
            <div key={c.id} className="flex items-start justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 dark:border-[#4B3621] dark:bg-[#1E1510]">
              <div className="min-w-0 flex-1">
                <div className="break-words text-xs text-[#6D4F30] dark:text-[#B89D74]">
                  @{c.commentAuthorUsername} on <strong>{c.poemTitle}</strong>
                </div>
                <p className="mt-1 break-words text-sm">{c.content}</p>
              </div>
              <button
                type="button"
                onClick={() => handleDelete(c.id)}
                aria-label="Delete comment"
                className="shrink-0 rounded-full border border-rose-200 p-2 text-rose-600 hover:bg-rose-50 dark:border-rose-900/50"
              >
                <Trash2 className="h-4 w-4" />
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function AdminReportsPage() {
  const [reports, setReports] = useState([]);
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    setLoading(true);
    adminApi
      .getReports({ status: statusFilter ? Number(statusFilter) : undefined, page: 1, pageSize: 30 })
      .then((res) => setReports(res.data?.data?.items || []))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, [statusFilter]);

  useEffect(() => { load(); }, [load]);

  const handleResolve = async (id, status) => {
    try {
      await adminApi.resolveReport(id, { status, resolutionNote: status === 3 ? 'Resolved by moderator.' : 'Dismissed.' });
      load();
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-3 sm:flex-row sm:items-center">
        <h1 className="font-display text-3xl font-bold">Manage Reports</h1>
        <select
          aria-label="Filter reports by status"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value)}
          className="w-fit rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3 py-2 text-xs dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <option value="">All Statuses</option>
          <option value="1">Pending</option>
          <option value="3">Resolved</option>
          <option value="4">Dismissed</option>
        </select>
      </div>
      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}
      {loading ? (
        <ListSkeleton count={3} />
      ) : reports.length === 0 ? (
        <EmptyState icon={Flag} title="No Reports Found" description="Community moderation reports matching this filter will appear here." />
      ) : (
        <div className="space-y-3">
          {reports.map((r) => (
            <div key={r.id} className="flex flex-col justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 dark:border-[#4B3621] dark:bg-[#1E1510] sm:flex-row sm:items-center">
              <div className="min-w-0 flex-1">
                <div className="break-words text-xs font-semibold text-[#7C1B1B] dark:text-[#E8C678]">
                  Reported by @{r.reporterUsername} • {r.targetPoemTitle || r.targetUsername || `Item #${r.id}`}
                </div>
                <div className="mt-1 break-words font-semibold">{r.reason}</div>
                {r.details && <p className="mt-1 break-words text-xs text-[#5E4226] dark:text-[#C4AC86]">{r.details}</p>}
              </div>
              {r.status === 1 && (
                <div className="flex shrink-0 flex-wrap gap-2">
                  <button type="button" onClick={() => handleResolve(r.id, 3)} className="inline-flex items-center gap-1 rounded-full bg-emerald-600 px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700">
                    <Check className="h-3.5 w-3.5" /> Resolve
                  </button>
                  <button type="button" onClick={() => handleResolve(r.id, 4)} className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-semibold dark:border-[#4B3621]">
                    <X className="h-3.5 w-3.5" /> Dismiss
                  </button>
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function AdminUploadsAuditPage() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    adminApi
      .getUploadsAudit({ page: 1, pageSize: 30 })
      .then((r) => setItems(r.data?.data?.items || []))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, []);

  const handleRemove = async (id) => {
    try {
      await adminApi.removeUpload(id);
      setItems((prev) => prev.filter((x) => x.id !== id));
    } catch (err) {
      setError(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="font-display text-3xl font-bold">Uploaded Files Audit</h1>
      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}
      {loading ? (
        <ListSkeleton count={3} />
      ) : items.length === 0 ? (
        <EmptyState icon={FileText} title="No Uploaded Files Recorded" description="Uploaded document metadata appears here for platform auditing." />
      ) : (
        <div className="space-y-3">
          {items.map((f) => (
            <div key={f.id} className="flex flex-col justify-between gap-3 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 dark:border-[#4B3621] dark:bg-[#1E1510] sm:flex-row sm:items-center">
              <div className="min-w-0 flex-1">
                <div className="truncate font-semibold">{f.originalFileName}</div>
                <div className="break-words text-xs text-[#6D4F30] dark:text-[#B89D74]">
                  Uploader: @{f.uploaderUsername} • {(f.fileSizeBytes / 1024).toFixed(1)} KB • Poem: {f.poemTitle || 'Unattached'}
                </div>
              </div>
              <button type="button" onClick={() => handleRemove(f.id)} className="w-fit shrink-0 rounded-full border border-rose-200 px-3 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 dark:border-rose-900/50">
                Remove
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function AdminAccessAuditPage() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    adminApi
      .getAccessRequestsAudit({ page: 1, pageSize: 30 })
      .then((r) => setItems(r.data?.data?.items || []))
      .catch((err) => setError(extractApiError(err)))
      .finally(() => setLoading(false));
  }, []);

  const labels = { 1: 'Pending', 2: 'Approved', 3: 'Rejected', 4: 'Revoked' };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="font-display text-3xl font-bold">Access Requests Audit Log</h1>
        <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">Audit metadata only—private poem contents remain hidden.</p>
      </div>
      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}
      {loading ? (
        <ListSkeleton count={3} />
      ) : items.length === 0 ? (
        <EmptyState icon={KeyRound} title="No Access Request Records Yet" description="Metadata events for private access requests appear here." />
      ) : (
        <div className="space-y-2.5">
          {items.map((a) => (
            <div key={a.id} className="flex flex-wrap items-center justify-between gap-2 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 text-xs dark:border-[#4B3621] dark:bg-[#1E1510]">
              <div className="min-w-0 flex-1 break-words">
                <strong>{a.poemTitle}</strong> • Owner @{a.ownerUsername} • Requester @{a.requesterUsername}
              </div>
              <span className="shrink-0 rounded-full bg-[#FBF4DF] px-3 py-1 font-semibold dark:bg-[#19120D]">
                {labels[a.status] || a.status}
              </span>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function AdminSettingsPage() {
  const [form, setForm] = useState(null);
  const [msg, setMsg] = useState({ type: '', text: '' });

  useEffect(() => {
    adminApi
      .getWebsiteSettings()
      .then((r) => setForm(r.data?.data || null))
      .catch((err) => setMsg({ type: 'error', text: extractApiError(err) }));
  }, []);

  const handleSave = async (e) => {
    e.preventDefault();
    setMsg({ type: '', text: '' });
    try {
      const res = await adminApi.updateWebsiteSettings({ ...form, maxUploadSizeMb: Number(form.maxUploadSizeMb) });
      setForm(res.data?.data);
      setMsg({ type: 'success', text: 'Website settings updated.' });
    } catch (err) {
      setMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  if (!form && !msg.text) return <ListSkeleton count={2} />;
  if (!form) {
    return (
      <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
        {msg.text}
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <h1 className="font-display text-3xl font-bold">Website Settings</h1>
      {msg.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${msg.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
          }`}>
          {msg.text}
        </div>
      )}
      <form onSubmit={handleSave} className="space-y-4 rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-6">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <WriterPenInput
            id="siteName"
            label="Site Name"
            type="text"
            required
            value={form.siteName}
            onChange={(e) => setForm((p) => ({ ...p, siteName: e.target.value }))}
            size="sm"
          />
          <WriterPenInput
            id="contactEmail"
            label="Contact Email"
            type="email"
            required
            value={form.contactEmail}
            onChange={(e) => setForm((p) => ({ ...p, contactEmail: e.target.value }))}
            size="sm"
          />
        </div>
        <WriterPenInput
          id="heroTagline"
          label="Hero Tagline"
          type="text"
          required
          value={form.tagline}
          onChange={(e) => setForm((p) => ({ ...p, tagline: e.target.value }))}
          size="sm"
        />
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <WriterPenInput
            id="maxUploadMb"
            label="Max Upload Size (MB)"
            type="number"
            min={1}
            max={50}
            value={form.maxUploadSizeMb}
            onChange={(e) => setForm((p) => ({ ...p, maxUploadSizeMb: e.target.value }))}
            size="sm"
          />
        </div>
        <div className="flex flex-wrap gap-6 text-sm">
          <label className="flex items-center gap-2">
            <input type="checkbox" checked={form.allowRegistrations} onChange={(e) => setForm((p) => ({ ...p, allowRegistrations: e.target.checked }))} />
            Allow New Registrations
          </label>
          <label className="flex items-center gap-2">
            <input type="checkbox" checked={form.requireEmailVerification} onChange={(e) => setForm((p) => ({ ...p, requireEmailVerification: e.target.checked }))} />
            Require Email Verification
          </label>
          <label className="flex items-center gap-2">
            <input type="checkbox" checked={form.maintenanceMode} onChange={(e) => setForm((p) => ({ ...p, maintenanceMode: e.target.checked }))} />
            Maintenance Mode
          </label>
        </div>
        <button type="submit" className="inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2 text-xs font-semibold text-white hover:bg-[#651313]">
          <Save className="h-4 w-4" /> Save Website Settings
        </button>
      </form>
    </div>
  );
}
