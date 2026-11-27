import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import {
  ArrowLeft,
  Bookmark,
  Calendar,
  Check,
  Clock,
  Download,
  Edit3,
  Eye,
  FileText,
  Flag,
  Heart,
  Lock,
  MessageCircle,
  Send,
  Share2,
  Trash2,
  Type,
  UserCheck,
  UserPlus,
} from 'lucide-react';
import { accessRequestsApi } from '../../api/accessRequestsApi';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import { socialApi } from '../../api/socialApi';
import { uploadsApi } from '../../api/uploadsApi';
import WriterPenInput, { WriterPenTextarea } from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import FilePreviewModal from '../../components/common/FilePreviewModal';
import { PoemDetailSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';
import HandmadeScrollSheet from '../../components/poems/HandmadeScrollSheet';
import { useAuth } from '../../context/AuthContext';
import { getContentTypeLabel, getVisibilityLabel } from '../../utils/poemConstants';

const FONT_SIZE_CLASSES = {
  sm: 'text-base leading-[1.9]',
  md: 'text-lg leading-[1.95]',
  lg: 'text-xl leading-[2]',
};

export default function PoemDetailsPage() {
  const { idOrSlug } = useParams();
  const [searchParams] = useSearchParams();
  const token = searchParams.get('token');
  const { isAuthenticated } = useAuth();
  const navigate = useNavigate();

  const [poem, setPoem] = useState(null);
  const [lockedMeta, setLockedMeta] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [copied, setCopied] = useState(false);
  const [previewFile, setPreviewFile] = useState(null);
  const [readerScale, setReaderScale] = useState('md');
  const [scrollViewOverride, setScrollViewOverride] = useState(null);

  const [requestMsg, setRequestMsg] = useState('');
  const [requestSubmitting, setRequestSubmitting] = useState(false);
  const [requestNotice, setRequestNotice] = useState({ type: '', text: '' });

  const [comments, setComments] = useState([]);
  const [commentText, setCommentText] = useState('');
  const [editingCommentId, setEditingCommentId] = useState(null);
  const [editingText, setEditingText] = useState('');
  const [socialMessage, setSocialMessage] = useState('');

  const [reportOpen, setReportOpen] = useState(false);
  const [reportForm, setReportForm] = useState({ reason: '', details: '' });
  const [reportFeedback, setReportFeedback] = useState('');

  const loadComments = useCallback(
    (poemId) => {
      socialApi
        .getComments(poemId, { page: 1, pageSize: 30 }, token)
        .then((res) => setComments(res.data?.data?.items || []))
        .catch(() => setComments([]));
    },
    [token]
  );

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError('');
    setLockedMeta(null);
    setPoem(null);
    setScrollViewOverride(null);

    const isNumeric = /^\d+$/.test(idOrSlug || '');
    const request = isNumeric
      ? poemsApi.getPoemById(idOrSlug, token)
      : poemsApi.getPoemBySlug(idOrSlug, token);

    request
      .then((res) => {
        if (cancelled) return;
        const loaded = res.data?.data ?? null;
        setPoem(loaded);
        if (loaded?.id) {
          loadComments(loaded.id);
        }
      })
      .catch((err) => {
        if (cancelled) return;
        const lockedPayload = err?.response?.data?.data;
        if (err?.response?.status === 403 && lockedPayload?.isLocked) {
          setLockedMeta(lockedPayload);
        } else {
          setError(extractApiError(err, 'Poem could not be loaded.'));
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [idOrSlug, token, loadComments]);

  const requireLoginOr = (fn) => {
    if (!isAuthenticated) {
      navigate('/login');
      return;
    }
    fn();
  };

  const handleToggleLike = () =>
    requireLoginOr(async () => {
      if (!poem) return;
      try {
        const res = poem.isLikedByCurrentUser
          ? await socialApi.unlikePoem(poem.id)
          : await socialApi.likePoem(poem.id);
        const data = res.data?.data;
        if (data) {
          setPoem((prev) => (prev ? { ...prev, isLikedByCurrentUser: data.isLiked, likeCount: data.likeCount } : prev));
        }
      } catch (err) {
        setSocialMessage(extractApiError(err));
      }
    });

  const handleToggleBookmark = () =>
    requireLoginOr(async () => {
      if (!poem) return;
      try {
        const res = poem.isBookmarkedByCurrentUser
          ? await socialApi.removeBookmark(poem.id)
          : await socialApi.bookmarkPoem(poem.id);
        const data = res.data?.data;
        if (data) {
          setPoem((prev) => (prev ? { ...prev, isBookmarkedByCurrentUser: data.isBookmarked } : prev));
        }
      } catch (err) {
        setSocialMessage(extractApiError(err));
      }
    });

  const handleToggleFollow = () =>
    requireLoginOr(async () => {
      if (!poem?.author?.id) return;
      try {
        const res = poem.isFollowingAuthor
          ? await socialApi.unfollowUser(poem.author.id)
          : await socialApi.followUser(poem.author.id);
        const data = res.data?.data;
        if (data) {
          setPoem((prev) => (prev ? { ...prev, isFollowingAuthor: data.isFollowing } : prev));
        }
      } catch (err) {
        setSocialMessage(extractApiError(err));
      }
    });

  const handleAddComment = async (e) => {
    e.preventDefault();
    if (!poem) return;
    setSocialMessage('');
    try {
      const res = await socialApi.addComment(poem.id, { content: commentText });
      const created = res.data?.data;
      if (created) {
        setComments((prev) => [created, ...prev]);
        setPoem((prev) => (prev ? { ...prev, commentCount: prev.commentCount + 1 } : prev));
      }
      setCommentText('');
    } catch (err) {
      setSocialMessage(extractApiError(err));
    }
  };

  const handleSaveCommentEdit = async (commentId) => {
    if (!poem) return;
    try {
      const res = await socialApi.updateComment(poem.id, commentId, editingText);
      const updated = res.data?.data;
      setComments((prev) => prev.map((c) => (c.id === commentId ? updated : c)));
      setEditingCommentId(null);
      setEditingText('');
    } catch (err) {
      setSocialMessage(extractApiError(err));
    }
  };

  const handleDeleteComment = async (commentId) => {
    if (!poem) return;
    try {
      await socialApi.deleteComment(poem.id, commentId);
      setComments((prev) => prev.filter((c) => c.id !== commentId));
      setPoem((prev) => (prev ? { ...prev, commentCount: Math.max(0, prev.commentCount - 1) } : prev));
    } catch (err) {
      setSocialMessage(extractApiError(err));
    }
  };

  const handleSubmitReport = async (e) => {
    e.preventDefault();
    if (!poem) return;
    setReportFeedback('');
    try {
      const res = await socialApi.submitReport({
        targetType: 1,
        targetPoemId: poem.id,
        reason: reportForm.reason,
        details: reportForm.details,
      });
      setReportFeedback(res.data?.message || 'Report submitted.');
      setReportForm({ reason: '', details: '' });
      setTimeout(() => {
        setReportOpen(false);
        setReportFeedback('');
      }, 1400);
    } catch (err) {
      setReportFeedback(extractApiError(err));
    }
  };

  const handleCopyShareLink = async () => {
    const shareUrl =
      poem?.unlistedToken
        ? `${window.location.origin}/poems/${poem.slug}?token=${encodeURIComponent(poem.unlistedToken)}`
        : window.location.href;

    await navigator.clipboard.writeText(shareUrl);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const handleRequestAccess = async (e) => {
    e.preventDefault();
    if (!lockedMeta?.poemId) return;
    setRequestSubmitting(true);
    setRequestNotice({ type: '', text: '' });

    try {
      await accessRequestsApi.createRequest(lockedMeta.poemId, requestMsg);
      setLockedMeta((prev) => (prev ? { ...prev, currentUserRequestStatus: 1 } : prev));
      setRequestNotice({ type: 'success', text: 'Access request sent! You will be notified once the author responds.' });
      setRequestMsg('');
    } catch (err) {
      setRequestNotice({ type: 'error', text: extractApiError(err, 'Could not submit access request.') });
    } finally {
      setRequestSubmitting(false);
    }
  };

  if (loading) {
    return <PoemDetailSkeleton />;
  }

  if (lockedMeta) {
    const reqStatus = lockedMeta.currentUserRequestStatus;
    return (
      <div className="mx-auto max-w-xl px-4 py-12 sm:py-16">
        <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-7 text-center shadow-[0_14px_40px_rgba(32,24,52,0.06)] dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-10">
          <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl border border-[#B3822B]/30 bg-[#7C1B1B]/10 text-[#7C1B1B] dark:bg-[#D99B38]/15 dark:text-[#E8C678]">
            <Lock className="h-7 w-7" />
          </div>
          <p className="mt-4 text-xs font-semibold uppercase tracking-widest text-[#B3822B] dark:text-[#D99B38]">
            Sealed Private Manuscript
          </p>
          <h1 className="font-display mt-2 text-3xl font-bold">{lockedMeta.title}</h1>
          <p className="mt-1 text-sm text-[#5E4226] dark:text-[#C4AC86]">
            By <Link to={`/writers/${lockedMeta.authorUsername}`} className="font-semibold hover:underline">{lockedMeta.authorName}</Link>
          </p>
          <p className="font-poetry mt-4 text-sm text-[#6D4F30] dark:text-[#B89D74]">
            This writing is kept inside the author&apos;s private folio. Request permission below to unlock and read this work.
          </p>

          {requestNotice.text && (
            <div className={`mt-4 rounded-xl border px-4 py-3 text-left text-xs ${requestNotice.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
              : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
              }`}>
              {requestNotice.text}
            </div>
          )}

          <div className="mt-6">
            {!isAuthenticated ? (
              <Link to="/login" className="inline-block rounded-full bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-white">
                Sign In to Request Access
              </Link>
            ) : reqStatus === 1 ? (
              <div className="inline-block rounded-full bg-amber-100 px-5 py-2 text-xs font-semibold text-amber-800 dark:bg-amber-950/50 dark:text-amber-300">
                Access Request Pending Approval
              </div>
            ) : (
              <form onSubmit={handleRequestAccess} className="space-y-3 text-left">
                {reqStatus === 3 && (
                  <p className="text-center text-xs text-rose-600 dark:text-rose-400">
                    Your earlier request was declined. You may send a new request with a note.
                  </p>
                )}
                {reqStatus === 4 && (
                  <p className="text-center text-xs text-[#6D4F30] dark:text-[#B89D74]">
                    Previously granted access was revoked by the author.
                  </p>
                )}
                <WriterPenTextarea
                  id="accessRequestMsg"
                  rows={3}
                  maxLength={500}
                  value={requestMsg}
                  onChange={(e) => setRequestMsg(e.target.value)}
                  placeholder="Optional note to the author explaining why you'd like to read this piece..."
                  roundedClass="rounded-2xl"
                />
                <button
                  type="submit"
                  disabled={requestSubmitting}
                  className="inline-flex w-full items-center justify-center gap-2 rounded-full bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-60"
                >
                  <Send className="h-4 w-4" />
                  {requestSubmitting ? 'Sending Request...' : 'Request Access'}
                </button>
              </form>
            )}
          </div>
        </div>
      </div>
    );
  }

  if (error || !poem) {
    return (
      <div className="mx-auto max-w-lg px-4 py-14 sm:py-16">
        <EmptyState
          icon={Lock}
          title="Content Unavailable"
          description={error || 'This writing could not be found or is no longer accessible.'}
          actionLabel="Explore Library"
          actionTo="/explore"
        />
      </div>
    );
  }

  const wordCount = (poem.content || '').trim().split(/\s+/).filter(Boolean).length;
  const isShayari = poem.contentType === 2;
  const showScrollPage = scrollViewOverride ?? true;

  const headerBadgesAndActions = (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div className="flex flex-wrap items-center gap-2 text-xs">
        <span className="rounded-full border border-[#7C1B1B]/20 bg-[#7C1B1B]/10 px-3 py-1 font-semibold text-[#7C1B1B] dark:bg-[#D99B38]/15 dark:text-[#E8C678]">
          {getContentTypeLabel(poem.contentType)}
        </span>
        <span className="rounded-full border border-[#C8A569] bg-[#FBF4DF] px-3 py-1 dark:border-[#4B3621] dark:bg-[#19120D]">
          {poem.language}
        </span>
        <Link
          to={`/explore?category=${encodeURIComponent(poem.categorySlug)}`}
          className="rounded-full border border-[#C8A569] px-3 py-1 hover:border-[#7C1B1B] dark:border-[#4B3621]"
        >
          {poem.categoryName}
        </Link>
        {poem.visibility !== 1 && (
          <span className="rounded-full bg-amber-100 px-3 py-1 font-semibold text-amber-800 dark:bg-amber-950/50 dark:text-amber-300">
            {getVisibilityLabel(poem.visibility)}
          </span>
        )}
      </div>

      <div className="flex flex-wrap items-center gap-2">
        {poem.isAuthor && (
          <Link
            to={`/dashboard/poems/${poem.id}/edit`}
            className="inline-flex items-center gap-1.5 rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]"
          >
            <Edit3 className="h-3.5 w-3.5" /> Edit
          </Link>
        )}
        <button
          type="button"
          onClick={handleCopyShareLink}
          className="inline-flex items-center gap-1.5 rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]"
        >
          {copied ? <Check className="h-3.5 w-3.5 text-emerald-700" /> : <Share2 className="h-3.5 w-3.5" />}
          {copied ? 'Link Copied' : 'Share'}
        </button>
      </div>
    </div>
  );

  const authorMetricsRow = (
    <div className="flex flex-col justify-between gap-4 border-y border-[#DFCA9F] py-4 dark:border-[#4B3621] sm:flex-row sm:items-center">
      <div className="flex flex-wrap items-center gap-3">
        <Link to={`/writers/${poem.author?.username}`} className="flex items-center gap-3">
          <UserAvatar src={poem.author?.profilePictureUrl} name={poem.author?.fullName} size="md" />
          <div className="min-w-0">
            <div className="truncate text-sm font-semibold">{poem.author?.fullName}</div>
            <div className="truncate text-xs text-[#6D4F30] dark:text-[#B89D74]">
              @{poem.author?.username}
            </div>
          </div>
        </Link>

        {!poem.isAuthor && (
          <button
            type="button"
            onClick={handleToggleFollow}
            className={`inline-flex items-center gap-1 rounded-full px-3 py-1 text-xs font-semibold transition-colors ${poem.isFollowingAuthor
              ? 'border border-[#C8A569] bg-[#FBF4DF] dark:border-[#4B3621] dark:bg-[#19120D]'
              : 'bg-[#7C1B1B]/10 text-[#7C1B1B] hover:bg-[#7C1B1B]/20 dark:text-[#E8C678]'
              }`}
          >
            {poem.isFollowingAuthor ? <UserCheck className="h-3.5 w-3.5" /> : <UserPlus className="h-3.5 w-3.5" />}
            {poem.isFollowingAuthor ? 'Following' : 'Follow'}
          </button>
        )}
      </div>

      <div className="flex flex-wrap items-center gap-x-4 gap-y-1.5 text-xs text-[#6D4F30] dark:text-[#B89D74]">
        <span className="inline-flex items-center gap-1">
          <Calendar className="h-3.5 w-3.5" />
          {new Date(poem.publishedAt || poem.createdAt).toLocaleDateString()}
        </span>
        <span className="inline-flex items-center gap-1">
          <Clock className="h-3.5 w-3.5" /> {poem.readingTimeMinutes} min • {wordCount} words
        </span>
        <span className="inline-flex items-center gap-1">
          <Eye className="h-3.5 w-3.5" /> {poem.viewCount} views
        </span>
      </div>
    </div>
  );

  const socialAndAttachmentsSection = (
    <>
      {/* Social Action Bar */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={handleToggleLike}
            className={`inline-flex items-center gap-1.5 rounded-full border px-4 py-2 text-xs font-semibold transition-colors ${poem.isLikedByCurrentUser
              ? 'border-rose-300 bg-rose-50 text-rose-600'
              : 'border-[#C8A569] hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]'
              }`}
          >
            <Heart className={`h-4 w-4 ${poem.isLikedByCurrentUser ? 'fill-current' : ''}`} />
            <span>{poem.likeCount}</span>
          </button>

          <button
            type="button"
            onClick={handleToggleBookmark}
            className={`inline-flex items-center gap-1.5 rounded-full border px-4 py-2 text-xs font-semibold transition-colors ${poem.isBookmarkedByCurrentUser
              ? 'border-[#7C1B1B] bg-[#7C1B1B]/15 text-[#7C1B1B] dark:text-[#E8C678]'
              : 'border-[#C8A569] hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]'
              }`}
          >
            <Bookmark className={`h-4 w-4 ${poem.isBookmarkedByCurrentUser ? 'fill-current' : ''}`} />
            <span>{poem.isBookmarkedByCurrentUser ? 'Saved' : 'Save'}</span>
          </button>

          <span className="inline-flex items-center gap-1.5 px-2 text-xs text-[#6D4F30] dark:text-[#B89D74]">
            <MessageCircle className="h-4 w-4" /> {poem.commentCount} comments
          </span>
        </div>

        {!poem.isAuthor && isAuthenticated && (
          <button
            type="button"
            onClick={() => setReportOpen((prev) => !prev)}
            className="inline-flex items-center gap-1.5 rounded-full border border-[#C8A569] px-3.5 py-1.5 text-xs font-medium text-[#6D4F30] hover:text-rose-700 dark:border-[#4B3621] dark:text-[#B89D74]"
          >
            <Flag className="h-3.5 w-3.5" /> Report
          </button>
        )}
      </div>

      {reportOpen && (
        <form onSubmit={handleSubmitReport} className="mt-4 space-y-3 rounded-2xl border border-[#DFCA9F] bg-[#FBF4DF] p-4 text-[#2A180B] dark:border-[#4B3621] dark:bg-[#19120D] dark:text-[#F2E4C6]">
          <div className="text-xs font-semibold">Report Inappropriate Content</div>
          <WriterPenInput
            id="reportReason"
            type="text"
            required
            placeholder="Reason (e.g., Harassment, Plagiarism, Spam)"
            value={reportForm.reason}
            onChange={(e) => setReportForm((p) => ({ ...p, reason: e.target.value }))}
            size="sm"
          />
          <WriterPenTextarea
            id="reportDetails"
            rows={2}
            placeholder="Optional additional details..."
            value={reportForm.details}
            onChange={(e) => setReportForm((p) => ({ ...p, details: e.target.value }))}
          />
          {reportFeedback && <p className="text-xs text-[#7C1B1B] dark:text-[#E8C678]">{reportFeedback}</p>}
          <button type="submit" className="rounded-full bg-rose-600 px-4 py-1.5 text-xs font-semibold text-white">
            Submit Report
          </button>
        </form>
      )}

      {poem.attachedFiles?.length > 0 && (
        <div className="mt-6 border-t border-[#DFCA9F] pt-6 dark:border-[#4B3621]">
          <h2 className="font-display text-2xl font-bold">Attached Manuscripts &amp; Files</h2>
          <div className="mt-4 space-y-3">
            {poem.attachedFiles.map((file) => (
              <div
                key={file.id}
                className="flex flex-col justify-between gap-3 rounded-2xl border border-[#DFCA9F] bg-[#FBF4DF]/90 px-4 py-3 text-[#2A180B] dark:border-[#4B3621] dark:bg-[#19120D] dark:text-[#F2E4C6] sm:flex-row sm:items-center"
              >
                <div className="flex min-w-0 items-center gap-3">
                  <FileText className="h-5 w-5 shrink-0 text-[#7C1B1B] dark:text-[#D99B38]" />
                  <div className="min-w-0">
                    <div className="truncate text-sm font-semibold">{file.originalFileName}</div>
                    <div className="text-xs text-[#6D4F30] dark:text-[#B89D74]">
                      {file.fileExtension?.toUpperCase()} • {(file.fileSizeBytes / 1024).toFixed(1)} KB
                    </div>
                  </div>
                </div>
                <div className="flex shrink-0 flex-wrap items-center gap-2">
                  {file.supportsPreview && (
                    <button
                      type="button"
                      onClick={() => setPreviewFile(file)}
                      className="inline-flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3 py-1.5 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:bg-[#1E1510]"
                    >
                      <Eye className="h-3.5 w-3.5" /> Preview
                    </button>
                  )}
                  <button
                    type="button"
                    onClick={() => uploadsApi.downloadAuthorized(file.id, file.originalFileName, token)}
                    className="inline-flex items-center gap-1 rounded-full bg-[#7C1B1B] px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-[#651313]"
                  >
                    <Download className="h-3.5 w-3.5" /> Download
                  </button>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {poem.tags?.length > 0 && (
        <div className="mt-6 flex flex-wrap gap-2 border-t border-[#DFCA9F] pt-5 dark:border-[#4B3621]">
          {poem.tags.map((tag) => (
            <Link
              key={tag}
              to={`/explore?tag=${encodeURIComponent(tag)}`}
              className="rounded-full bg-[#FBF4DF] px-3 py-1 text-xs font-medium text-[#5E4226] hover:text-[#7C1B1B] dark:bg-[#19120D] dark:text-[#C4AC86]"
            >
              #{tag}
            </Link>
          ))}
        </div>
      )}
    </>
  );

  return (
    <article className={`mx-auto space-y-8 px-4 py-8 sm:px-6 sm:py-12 ${isShayari ? 'max-w-2xl' : 'max-w-3xl'}`}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to={isShayari ? '/shayari' : '/explore'}
          className="inline-flex items-center gap-1.5 text-xs font-semibold text-[#5E4226] transition-colors hover:text-[#7C1B1B] dark:text-[#C4AC86] dark:hover:text-[#E8C678]"
        >
          <ArrowLeft className="h-3.5 w-3.5" /> {isShayari ? 'Back to Shayari Mehfil' : 'Back to Explore'}
        </Link>

        <div className="flex flex-wrap items-center gap-2">
          <div className="flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] p-1 shadow-xs dark:border-[#4B3621] dark:bg-[#1E1510]">
            <button
              type="button"
              onClick={() => setScrollViewOverride(true)}
              className={`rounded-full px-3 py-0.5 text-xs font-semibold transition-colors ${showScrollPage
                ? 'bg-[#7C1B1B] text-white'
                : 'text-[#5E4226] hover:bg-[#FBF4DF] dark:text-[#C4AC86] dark:hover:bg-[#2A1E15]'
                }`}
            >
              Scroll Page
            </button>
            <button
              type="button"
              onClick={() => setScrollViewOverride(false)}
              className={`rounded-full px-3 py-0.5 text-xs font-semibold transition-colors ${!showScrollPage
                ? 'bg-[#7C1B1B] text-white'
                : 'text-[#5E4226] hover:bg-[#FBF4DF] dark:text-[#C4AC86] dark:hover:bg-[#2A1E15]'
                }`}
            >
              Classic Broadsheet
            </button>
          </div>

          <div className="flex items-center gap-1 rounded-full border border-[#C8A569] bg-[#F7ECCE] p-1 shadow-xs dark:border-[#4B3621] dark:bg-[#1E1510]">
            <span className="inline-flex items-center gap-1 pl-2 pr-1 text-[11px] font-medium text-[#6D4F30] dark:text-[#B89D74]">
              <Type className="h-3 w-3" /> Size
            </span>
            {[
              { id: 'sm', label: 'A-' },
              { id: 'md', label: 'A' },
              { id: 'lg', label: 'A+' },
            ].map((opt) => (
              <button
                key={opt.id}
                type="button"
                onClick={() => setReaderScale(opt.id)}
                className={`rounded-full px-2.5 py-0.5 text-xs font-semibold transition-colors ${readerScale === opt.id
                  ? 'bg-[#7C1B1B] text-white'
                  : 'text-[#5E4226] hover:bg-[#FBF4DF] dark:text-[#C4AC86] dark:hover:bg-[#2A1E15]'
                  }`}
                aria-label={`Set reading text size ${opt.label}`}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {showScrollPage ? (
        <div className="space-y-6">
          {/* Header Badges & Author Bar */}
          <div className="space-y-4 rounded-3xl border border-[#C8A569] bg-[#F7ECCE]/92 p-5 shadow-xs dark:border-[#4B3621] dark:bg-[#1E1510]/92 sm:p-6">
            {headerBadgesAndActions}
            {authorMetricsRow}
          </div>

          {poem.coverImageUrl && (
            <div className="overflow-hidden rounded-3xl border border-[#C8A569] dark:border-[#4B3621]">
              <img src={poem.coverImageUrl} alt={poem.title} className="max-h-96 w-full object-cover" />
            </div>
          )}

          {/* Handmade Unrolled Wooden-Dowel Scroll Sheet */}
          <HandmadeScrollSheet showCrest seed={((poem?.id || 1) % 19) + 1} className="mx-auto w-full max-w-2xl">
            <div className="text-center">
              <h1 className="font-display break-words text-2xl font-bold leading-tight text-[#2A1608] sm:text-3xl lg:text-4xl">
                {poem.title}
              </h1>
              {poem.shortDescription && (
                <p className="font-poetry mx-auto mt-2.5 max-w-lg text-xs italic text-[#4D3219] sm:text-sm">
                  {poem.shortDescription}
                </p>
              )}
              <div className="my-4 flex items-center justify-center gap-3 text-xs tracking-[0.35em] text-[#8C5A16]" aria-hidden="true">
                <span className="h-px w-8 bg-[#A87528]/60" />
                <span>❈</span>
                <span className="h-px w-8 bg-[#A87528]/60" />
              </div>

              <div className={`font-poetry mx-auto max-w-[60ch] break-words whitespace-pre-wrap text-[#2A1608] ${FONT_SIZE_CLASSES[readerScale]}`}>
                {poem.content}
              </div>

              <div className="mt-7 border-t border-dashed border-[#A87528]/55 pt-3">
                <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-[#4D3219]">
                  <span className="inline-flex items-center gap-1.5 text-sm text-[#8C5A16]" aria-hidden="true">
                    <span>❧</span>
                    {isShayari && <span className="text-xs">❈</span>}
                  </span>
                  <span className="font-poetry italic">— {poem.author?.fullName}</span>
                </div>
              </div>
            </div>
          </HandmadeScrollSheet>

          {/* Engagement, Report, Attachments & Tags */}
          <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE]/92 p-5 shadow-xs dark:border-[#4B3621] dark:bg-[#1E1510]/92 sm:p-6">
            {socialAndAttachmentsSection}
          </div>
        </div>
      ) : (
        /* Royal Literary Broadsheet */
        <div className="overflow-hidden rounded-3xl border border-[#C8A569] bg-[#F7ECCE] shadow-[0_14px_40px_rgba(32,24,52,0.06)] dark:border-[#4B3621] dark:bg-[#1E1510]">
          <div className="h-1 w-full bg-gradient-to-r from-[#7C1B1B] via-[#B3822B] to-[#7C1B1B] opacity-75" />
          <div className="p-5 sm:p-10 lg:p-14">
            <div className="mb-5">{headerBadgesAndActions}</div>

            <h1 className="font-display break-words text-3xl font-bold leading-[1.15] sm:text-4xl lg:text-5xl">
              {poem.title}
            </h1>

            {poem.shortDescription && (
              <p className="font-poetry mt-4 border-l-2 border-[#B3822B]/55 pl-4 text-base italic text-[#5E4226] dark:border-[#D99B38]/45 dark:text-[#C4AC86]">
                {poem.shortDescription}
              </p>
            )}

            <div className="mt-6">{authorMetricsRow}</div>

            {poem.coverImageUrl && (
              <div className="my-7 overflow-hidden rounded-2xl border border-[#DFCA9F] dark:border-[#4B3621]">
                <img src={poem.coverImageUrl} alt={poem.title} className="max-h-96 w-full object-cover" />
              </div>
            )}

            <div className="my-7 flex items-center justify-center gap-4 text-xs tracking-[0.4em] text-[#B3822B]/75 dark:text-[#D99B38]/65" aria-hidden="true">
              <span className="h-px w-12 bg-[#C8A569]" />
              <span>✦ ✦ ✦</span>
              <span className="h-px w-12 bg-[#C8A569]" />
            </div>

            <div className={`font-poetry mx-auto max-w-[65ch] break-words whitespace-pre-wrap text-[#2A180B] dark:text-[#F2E4C6] ${FONT_SIZE_CLASSES[readerScale]}`}>
              {poem.content}
            </div>

            <div className="mt-10 text-center text-sm text-[#B3822B] dark:text-[#D99B38]" aria-hidden="true">
              ❧
            </div>

            <div className="mt-8 border-t border-[#DFCA9F] pt-6 dark:border-[#4B3621]">
              {socialAndAttachmentsSection}
            </div>
          </div>
        </div>
      )}

      {/* Comments Section */}
      <section className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-8">
        <h2 className="font-display text-2xl font-bold">Reader Reflections ({poem.commentCount})</h2>

        {socialMessage && (
          <div className="mt-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-2.5 text-xs text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
            {socialMessage}
          </div>
        )}

        {!poem.allowComments ? (
          <p className="mt-3 text-sm text-[#6D4F30] dark:text-[#B89D74]">
            Comments have been disabled by the author for this piece.
          </p>
        ) : isAuthenticated ? (
          <form onSubmit={handleAddComment} className="mt-4 space-y-3">
            <WriterPenTextarea
              id="commentInput"
              rows={3}
              required
              minLength={2}
              maxLength={2000}
              value={commentText}
              onChange={(e) => setCommentText(e.target.value)}
              placeholder="Share a thoughtful reflection..."
              roundedClass="rounded-2xl"
            />
            <button
              type="submit"
              className="inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2 text-xs font-semibold text-white hover:bg-[#651313]"
            >
              <Send className="h-3.5 w-3.5" /> Post Comment
            </button>
          </form>
        ) : (
          <p className="mt-3 text-sm text-[#5E4226] dark:text-[#C4AC86]">
            <Link to="/login" className="font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
              Sign in
            </Link>{' '}
            to like, save, or leave a comment.
          </p>
        )}

        <div className="mt-6 space-y-4">
          {comments.map((comment) => (
            <div
              key={comment.id}
              className="rounded-2xl border border-[#DFCA9F] bg-[#FBF4DF] p-4 dark:border-[#4B3621] dark:bg-[#19120D]"
            >
              <div className="flex items-start justify-between gap-3">
                <Link to={`/writers/${comment.authorUsername}`} className="flex min-w-0 items-center gap-2.5">
                  <UserAvatar src={comment.authorAvatarUrl} name={comment.authorName} size="sm" />
                  <div className="min-w-0">
                    <div className="truncate text-xs font-semibold">{comment.authorName}</div>
                    <div className="text-[11px] text-[#6D4F30] dark:text-[#B89D74]">
                      {new Date(comment.createdAt).toLocaleString()} {comment.isEdited && '(edited)'}
                    </div>
                  </div>
                </Link>

                <div className="flex shrink-0 items-center gap-2">
                  {comment.canEdit && (
                    <button
                      type="button"
                      onClick={() => {
                        setEditingCommentId(comment.id);
                        setEditingText(comment.content);
                      }}
                      className="text-xs text-[#6D4F30] hover:text-[#7C1B1B]"
                    >
                      Edit
                    </button>
                  )}
                  {comment.canDelete && (
                    <button
                      type="button"
                      onClick={() => handleDeleteComment(comment.id)}
                      className="text-xs text-rose-600 hover:underline"
                      aria-label="Delete comment"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
              </div>

              {editingCommentId === comment.id ? (
                <div className="mt-3 space-y-2">
                  <WriterPenTextarea
                    id={`edit-comment-${comment.id}`}
                    rows={2}
                    value={editingText}
                    onChange={(e) => setEditingText(e.target.value)}
                  />
                  <div className="flex gap-2">
                    <button
                      type="button"
                      onClick={() => handleSaveCommentEdit(comment.id)}
                      className="rounded-full bg-[#7C1B1B] px-3 py-1 text-xs font-semibold text-white"
                    >
                      Save
                    </button>
                    <button
                      type="button"
                      onClick={() => setEditingCommentId(null)}
                      className="rounded-full border border-[#C8A569] px-3 py-1 text-xs"
                    >
                      Cancel
                    </button>
                  </div>
                </div>
              ) : (
                <p className="mt-2.5 break-words whitespace-pre-wrap text-sm leading-relaxed text-[#2A180B] dark:text-[#F2E4C6]">
                  {comment.content}
                </p>
              )}
            </div>
          ))}
        </div>
      </section>

      {previewFile && (
        <FilePreviewModal file={previewFile} unlistedToken={token} onClose={() => setPreviewFile(null)} />
      )}
    </article>
  );
}
