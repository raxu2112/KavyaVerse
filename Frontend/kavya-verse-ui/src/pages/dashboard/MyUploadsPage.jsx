import { useCallback, useEffect, useState } from 'react';
import { Download, Eye, FileText, FileUp, Link2, Trash2, UploadCloud } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import { uploadsApi } from '../../api/uploadsApi';
import EmptyState from '../../components/common/EmptyState';
import FilePreviewModal from '../../components/common/FilePreviewModal';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';

const ALLOWED_EXTENSIONS = ['.pdf', '.docx', '.txt', '.jpg', '.jpeg', '.png'];

export default function MyUploadsPage() {
  const [uploads, setUploads] = useState({ items: [], totalCount: 0 });
  const [myPoems, setMyPoems] = useState([]);
  const [selectedFile, setSelectedFile] = useState(null);
  const [selectedPoemId, setSelectedPoemId] = useState('');
  const [uploadProgress, setUploadProgress] = useState(0);
  const [uploading, setUploading] = useState(false);
  const [loading, setLoading] = useState(true);
  const [status, setStatus] = useState({ type: '', text: '' });
  const [previewFile, setPreviewFile] = useState(null);
  const [confirmDeleteId, setConfirmDeleteId] = useState(null);

  const loadData = useCallback(() => {
    setLoading(true);
    Promise.all([
      uploadsApi.getMyUploads({ page: 1, pageSize: 30 }),
      poemsApi.getMyPoems({ page: 1, pageSize: 50 }),
    ])
      .then(([upRes, poemRes]) => {
        setUploads(upRes.data?.data || { items: [], totalCount: 0 });
        setMyPoems(poemRes.data?.data?.items || []);
      })
      .catch((err) => setStatus({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleFilePick = (e) => {
    const file = e.target.files?.[0];
    if (!file) return;

    const ext = '.' + file.name.split('.').pop()?.toLowerCase();
    if (!ALLOWED_EXTENSIONS.includes(ext)) {
      setStatus({ type: 'error', text: 'Unsupported file extension. Allowed: PDF, DOCX, TXT, JPG, PNG.' });
      return;
    }

    if (file.size > 10 * 1024 * 1024) {
      setStatus({ type: 'error', text: 'File exceeds the 10 MB limit.' });
      return;
    }

    setStatus({ type: '', text: '' });
    setSelectedFile(file);
  };

  const handleUpload = async (e) => {
    e.preventDefault();
    if (!selectedFile) {
      setStatus({ type: 'error', text: 'Please select a file first.' });
      return;
    }

    setUploading(true);
    setUploadProgress(0);
    setStatus({ type: '', text: '' });

    try {
      await uploadsApi.uploadFile(selectedFile, selectedPoemId || null, setUploadProgress);
      setSelectedFile(null);
      setSelectedPoemId('');
      setUploadProgress(100);
      setStatus({ type: 'success', text: 'Document uploaded and verified securely.' });
      loadData();
    } catch (err) {
      setStatus({ type: 'error', text: extractApiError(err, 'Upload failed.') });
    } finally {
      setUploading(false);
    }
  };

  const handleAttachChange = async (fileId, poemId) => {
    setStatus({ type: '', text: '' });
    try {
      await uploadsApi.attachToPoem(fileId, poemId || null);
      setStatus({ type: 'success', text: 'Poem association updated.' });
      loadData();
    } catch (err) {
      setStatus({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleDelete = async (fileId) => {
    try {
      await uploadsApi.deleteUpload(fileId);
      setConfirmDeleteId(null);
      setStatus({ type: 'success', text: 'File deleted.' });
      loadData();
    } catch (err) {
      setStatus({ type: 'error', text: extractApiError(err) });
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="font-display text-3xl font-bold">My Uploaded Documents</h1>
        <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
          Upload PDF, DOCX, TXT, JPG, or PNG manuscripts and attach them to your poems.
        </p>
      </div>

      {status.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${
          status.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
        }`}>
          {status.text}
        </div>
      )}

      <form
        onSubmit={handleUpload}
        className="space-y-4 rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-6"
      >
        <div className="grid gap-4 md:grid-cols-2">
          <label className="flex cursor-pointer flex-col items-center justify-center rounded-2xl border-2 border-dashed border-[#B3822B] bg-[#FBF4DF] p-6 text-center transition-colors hover:border-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#19120D]">
            <UploadCloud className="h-8 w-8 text-[#7C1B1B]" />
            <span className="mt-2 break-all text-sm font-semibold">
              {selectedFile ? selectedFile.name : 'Choose a document or image'}
            </span>
            <span className="mt-1 text-xs text-[#6D4F30] dark:text-[#B89D74]">
              PDF, DOCX, TXT, JPG, PNG • Max 10 MB
            </span>
            <input type="file" accept=".pdf,.docx,.txt,.jpg,.jpeg,.png" onChange={handleFilePick} className="hidden" />
          </label>

          <div className="flex flex-col justify-between space-y-4">
            <div>
              <label className="mb-1.5 block text-sm font-medium" htmlFor="attachPoemSelect">Associate with a Poem (Optional)</label>
              <select
                id="attachPoemSelect"
                value={selectedPoemId}
                onChange={(e) => setSelectedPoemId(e.target.value)}
                className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
              >
                <option value="">Keep unattached (private to me)</option>
                {myPoems.map((p) => (
                  <option key={p.id} value={p.id}>{p.title}</option>
                ))}
              </select>
              <p className="mt-1.5 text-xs text-[#6D4F30] dark:text-[#B89D74]">
                Files attached to a poem automatically inherit that poem&apos;s privacy &amp; access grants.
              </p>
            </div>

            {uploading && (
              <div>
                <div className="mb-1 flex justify-between text-xs font-medium">
                  <span>Uploading...</span>
                  <span>{uploadProgress}%</span>
                </div>
                <div className="h-2 overflow-hidden rounded-full bg-[#DFCA9F] dark:bg-[#4B3621]">
                  <div
                    className="h-full bg-[#7C1B1B] transition-all"
                    style={{ width: `${uploadProgress}%` }}
                  />
                </div>
              </div>
            )}

            <button
              type="submit"
              disabled={uploading || !selectedFile}
              className="inline-flex items-center justify-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-50"
            >
              <FileUp className="h-4 w-4" />
              {uploading ? `Uploading (${uploadProgress}%)` : 'Upload Securely'}
            </button>
          </div>
        </div>
      </form>

      {loading ? (
        <ListSkeleton count={3} />
      ) : uploads.items.length === 0 ? (
        <EmptyState
          icon={FileText}
          title="No Uploaded Documents Yet"
          description="Upload PDFs, Word manuscripts, plain text poems, or scanned handwritten verse above."
        />
      ) : (
        <div className="space-y-3">
          {uploads.items.map((file) => (
            <div
              key={file.id}
              className="flex flex-col justify-between gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] lg:flex-row lg:items-center"
            >
              <div className="flex min-w-0 items-start gap-3">
                <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-[#7C1B1B]/10 text-[#7C1B1B] dark:text-[#E8C678]">
                  <FileText className="h-5 w-5" />
                </div>
                <div className="min-w-0">
                  <div className="truncate font-semibold">{file.originalFileName}</div>
                  <div className="mt-0.5 text-xs text-[#6D4F30] dark:text-[#B89D74]">
                    {file.fileExtension.toUpperCase()} • {(file.fileSizeBytes / 1024).toFixed(1)} KB •{' '}
                    {new Date(file.CreatedAt || file.createdAt).toLocaleDateString()}
                  </div>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <div className="inline-flex w-full items-center gap-1.5 sm:w-auto">
                  <Link2 className="h-3.5 w-3.5 shrink-0 text-[#6D4F30]" />
                  <select
                    aria-label={`Associate poem for ${file.originalFileName}`}
                    value={file.poemId || ''}
                    onChange={(e) => handleAttachChange(file.id, e.target.value)}
                    className="w-full rounded-full border border-[#C8A569] bg-[#FBF4DF] px-3 py-1.5 text-xs dark:border-[#4B3621] dark:bg-[#19120D] sm:max-w-[200px]"
                  >
                    <option value="">Unattached</option>
                    {myPoems.map((p) => (
                      <option key={p.id} value={p.id}>{p.title}</option>
                    ))}
                  </select>
                </div>

                {file.supportsPreview && (
                  <button
                    type="button"
                    onClick={() => setPreviewFile(file)}
                    className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                  >
                    <Eye className="h-3.5 w-3.5" /> Preview
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => uploadsApi.downloadAuthorized(file.id, file.originalFileName)}
                  className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] px-3 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                >
                  <Download className="h-3.5 w-3.5" /> Download
                </button>

                {confirmDeleteId === file.id ? (
                  <div className="flex items-center gap-1">
                    <button
                      type="button"
                      onClick={() => handleDelete(file.id)}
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
                    onClick={() => setConfirmDeleteId(file.id)}
                    className="inline-flex items-center gap-1 rounded-full border border-rose-200 px-3 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 dark:border-rose-900/50 dark:text-rose-400"
                  >
                    <Trash2 className="h-3.5 w-3.5" /> Delete
                  </button>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      {previewFile && <FilePreviewModal file={previewFile} onClose={() => setPreviewFile(null)} />}
    </div>
  );
}
