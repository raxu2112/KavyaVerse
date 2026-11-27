import { useEffect, useState } from 'react';
import { Download, X } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { uploadsApi } from '../../api/uploadsApi';

export default function FilePreviewModal({ file, unlistedToken = null, onClose }) {
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [textData, setTextData] = useState(null);
  const [blobUrl, setBlobUrl] = useState('');

  useEffect(() => {
    const handleKey = (e) => {
      if (e.key === 'Escape') onClose();
    };
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    window.addEventListener('keydown', handleKey);
    return () => {
      document.body.style.overflow = prevOverflow;
      window.removeEventListener('keydown', handleKey);
    };
  }, [onClose]);

  useEffect(() => {
    if (!file) return;
    let createdUrl = '';
    let active = true;

    setLoading(true);
    setError('');
    setTextData(null);
    setBlobUrl('');

    if (file.previewType === 'text') {
      uploadsApi
        .fetchTextPreview(file.id, unlistedToken)
        .then((res) => {
          if (active) setTextData(res.data?.data ?? null);
        })
        .catch((err) => {
          if (active) setError(extractApiError(err, 'Preview failed.'));
        })
        .finally(() => {
          if (active) setLoading(false);
        });
    } else if (file.previewType === 'pdf' || file.previewType === 'image') {
      uploadsApi
        .fetchBlobPreview(file.id, unlistedToken)
        .then((res) => {
          createdUrl = URL.createObjectURL(res.data);
          if (active) setBlobUrl(createdUrl);
        })
        .catch((err) => {
          if (active) setError(extractApiError(err, 'Preview could not be loaded.'));
        })
        .finally(() => {
          if (active) setLoading(false);
        });
    } else {
      setError('Preview is not supported for this file type.');
      setLoading(false);
    }

    return () => {
      active = false;
      if (createdUrl) {
        URL.revokeObjectURL(createdUrl);
      }
    };
  }, [file, unlistedToken]);

  if (!file) return null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/65 p-3 backdrop-blur-sm sm:p-4"
      role="dialog"
      aria-modal="true"
      aria-label={`Preview ${file.originalFileName}`}
      onClick={onClose}
    >
      <div
        className="flex max-h-[90vh] w-full max-w-4xl flex-col overflow-hidden rounded-3xl border-2 border-[#C8A569] bg-[#F7ECCE] shadow-xl dark:border-[#5A4223] dark:bg-[#1E1510]"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-[#C8A569]/60 px-4 py-3.5 dark:border-[#4B3621] sm:px-6 sm:py-4">
          <div className="min-w-0 flex-1 pr-2">
            <h3 className="truncate font-display text-xl font-bold sm:text-2xl">{file.originalFileName}</h3>
            <p className="text-xs text-[#6E4F30] dark:text-[#C4AC86]">
              {file.fileExtension?.toUpperCase()} • {(file.fileSizeBytes / 1024).toFixed(1)} KB
            </p>
          </div>
          <div className="flex shrink-0 items-center gap-2">
            <button
              type="button"
              onClick={() => uploadsApi.downloadAuthorized(file.id, file.originalFileName, unlistedToken)}
              className="inline-flex items-center gap-1.5 rounded-full border border-[#B3822B] bg-[#7C1B1B] px-3.5 py-1.5 text-xs font-semibold text-[#FCF3DE] hover:brightness-110 sm:px-4"
            >
              <Download className="h-3.5 w-3.5" />
              <span className="hidden sm:inline">Download</span>
            </button>
            <button
              type="button"
              onClick={onClose}
              className="inline-flex h-8 w-8 items-center justify-center rounded-full border border-[#C8A569] hover:bg-[#EFE0BC] dark:border-[#4F3920] dark:hover:bg-[#2A1E15]"
              aria-label="Close preview"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </div>

        <div className="flex-1 overflow-auto p-4 sm:p-6">
          {loading && <p className="py-12 text-center text-sm text-[#6E4F30] dark:text-[#C4AC86]">Unrolling scroll preview...</p>}
          {!loading && error && (
            <div className="rounded-2xl border border-rose-300 bg-rose-50 p-4 text-sm text-rose-800 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
              {error}
            </div>
          )}

          {!loading && !error && file.previewType === 'text' && textData && (
            <div>
              {textData.truncated && (
                <p className="mb-3 rounded-xl bg-amber-100/70 px-3 py-2 text-xs text-amber-900 dark:bg-amber-950/40 dark:text-amber-300">
                  Preview truncated to 100,000 characters. Download the file to view everything.
                </p>
              )}
              <pre className="font-poetry whitespace-pre-wrap break-words rounded-2xl border border-[#C8A569] bg-[#FBF4DF] p-4 text-sm leading-relaxed dark:border-[#4B3621] dark:bg-[#140E0A] sm:p-6 sm:text-base">
                {textData.extractedText || '(Empty document)'}
              </pre>
            </div>
          )}

          {!loading && !error && file.previewType === 'image' && blobUrl && (
            <div className="flex justify-center">
              <img src={blobUrl} alt={file.originalFileName} className="max-h-[70vh] rounded-2xl object-contain" />
            </div>
          )}

          {!loading && !error && file.previewType === 'pdf' && blobUrl && (
            <iframe
              title={file.originalFileName}
              src={blobUrl}
              className="h-[65vh] w-full rounded-2xl border border-[#C8A569] dark:border-[#4B3621] sm:h-[70vh]"
            />
          )}
        </div>
      </div>
    </div>
  );
}
