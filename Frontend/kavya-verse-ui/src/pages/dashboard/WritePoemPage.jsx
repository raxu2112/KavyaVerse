import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import { Eye, Feather, ImagePlus, Save, Send, X } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import WriterPenInput, { WriterPenTextarea } from '../../components/auth/WriterPenInput';
import { PoemDetailSkeleton } from '../../components/common/LoadingSkeleton';
import HandmadeScrollSheet from '../../components/poems/HandmadeScrollSheet';
import { CONTENT_TYPES, getContentTypeLabel, LANGUAGES, VISIBILITY_OPTIONS } from '../../utils/poemConstants';

export default function WritePoemPage() {
  const { id } = useParams();
  const isEditing = Boolean(id);
  const navigate = useNavigate();
  const location = useLocation();
  const isAdminRoute = location.pathname.startsWith('/admin');

  const [categories, setCategories] = useState([]);
  const [form, setForm] = useState({
    title: '',
    shortDescription: '',
    content: '',
    contentType: 1,
    language: 'English',
    categoryId: '',
    visibility: 1,
    allowComments: true,
    tagsInput: '',
  });
  const [coverFile, setCoverFile] = useState(null);
  const [coverPreview, setCoverPreview] = useState('');
  const objectUrlRef = useRef('');
  const [previewMode, setPreviewMode] = useState(false);
  const [loading, setLoading] = useState(isEditing);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    return () => {
      if (objectUrlRef.current) {
        URL.revokeObjectURL(objectUrlRef.current);
      }
    };
  }, []);

  useEffect(() => {
    poemsApi
      .getCategories()
      .then((res) => {
        const list = res.data?.data || [];
        setCategories(list);
        if (list.length > 0 && !isEditing) {
          setForm((prev) => ({ ...prev, categoryId: String(list[0].id) }));
        }
      })
      .catch(() => {});
  }, [isEditing]);

  useEffect(() => {
    if (!isEditing) return;
    setLoading(true);
    poemsApi
      .getPoemById(id)
      .then((res) => {
        const poem = res.data?.data;
        if (!poem) return;
        setForm({
          title: poem.title || '',
          shortDescription: poem.shortDescription || '',
          content: poem.content || '',
          contentType: poem.contentType || 1,
          language: poem.language || 'English',
          categoryId: String(poem.categoryId || ''),
          visibility: poem.visibility || 1,
          allowComments: poem.allowComments ?? true,
          tagsInput: (poem.tags || []).join(', '),
        });
        setCoverPreview(poem.coverImageUrl || '');
      })
      .catch((err) => setError(extractApiError(err, 'Unable to load poem for editing.')))
      .finally(() => setLoading(false));
  }, [id, isEditing]);

  const handleCoverChange = (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (objectUrlRef.current) {
      URL.revokeObjectURL(objectUrlRef.current);
    }
    const url = URL.createObjectURL(file);
    objectUrlRef.current = url;
    setCoverFile(file);
    setCoverPreview(url);
  };

  const handleClearCover = () => {
    if (objectUrlRef.current) {
      URL.revokeObjectURL(objectUrlRef.current);
      objectUrlRef.current = '';
    }
    setCoverFile(null);
    setCoverPreview('');
  };

  const handleSave = async (publishNow) => {
    setError('');
    setSubmitting(true);

    const tags = form.tagsInput
      .split(',')
      .map((t) => t.trim().replace(/^#/, ''))
      .filter(Boolean);

    const payload = {
      title: form.title,
      shortDescription: form.shortDescription,
      content: form.content,
      contentType: Number(form.contentType),
      language: form.language,
      categoryId: Number(form.categoryId),
      visibility: Number(form.visibility),
      allowComments: form.allowComments,
      tags,
    };

    try {
      let savedPoem;
      if (isEditing) {
        const res = await poemsApi.updatePoem(id, payload);
        savedPoem = res.data?.data;
        if (publishNow && savedPoem?.publicationStatus !== 2) {
          const pubRes = await poemsApi.publishPoem(id);
          savedPoem = pubRes.data?.data;
        }
      } else {
        const res = await poemsApi.createPoem({ ...payload, publishImmediately: publishNow });
        savedPoem = res.data?.data;
      }

      if (coverFile && savedPoem?.id) {
        await poemsApi.uploadCoverImage(savedPoem.id, coverFile);
      }

      navigate(isAdminRoute ? '/admin/poems' : '/dashboard/poems');
    } catch (err) {
      setError(extractApiError(err, 'Failed to save your writing.'));
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) return <PoemDetailSkeleton />;

  const words = form.content.trim() ? form.content.trim().split(/\s+/).filter(Boolean).length : 0;
  const estMinutes = Math.max(1, Math.ceil(words / 180));
  const contentTypeLabel = getContentTypeLabel(form.contentType);

  return (
    <div className="space-y-6">
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <h1 className="font-display text-3xl font-bold">
            {isEditing ? 'Edit Manuscript' : 'Compose New Piece'}
          </h1>
          <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Write your {contentTypeLabel.toLowerCase()} directly onto the royal letter scroll with your Morpankh quill in English, हिन्दी, or ગુજરાતી.
          </p>
        </div>

        <button
          type="button"
          onClick={() => setPreviewMode((prev) => !prev)}
          className="inline-flex w-fit items-center gap-2 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-4 py-2 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:bg-[#1E1510]"
        >
          <Eye className="h-4 w-4 text-[#7C1B1B] dark:text-[#E8C678]" />
          {previewMode ? 'Back to Editor' : 'Preview Before Publishing'}
        </button>
      </div>

      {error && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {error}
        </div>
      )}

      {previewMode ? (
        <HandmadeScrollSheet showCrest className="mx-auto w-full max-w-2xl">
          <div className="text-center">
            <div className="mb-3 flex flex-wrap items-center justify-center gap-2 text-xs">
              <span className="inline-flex items-center gap-1 rounded-full border border-[#8C5A16]/40 bg-[#B98426]/15 px-3 py-0.5 font-semibold text-[#6D470C]">
                <Feather className="h-3 w-3" /> {contentTypeLabel}
              </span>
              <span className="rounded-full border border-[#A87528]/45 bg-[#F8E7B9]/75 px-3 py-0.5 font-medium text-[#4D3219]">
                {form.language}
              </span>
            </div>
            <h2 className="font-display break-words text-2xl font-bold text-[#2A1608] sm:text-4xl">
              {form.title || `Untitled ${contentTypeLabel}`}
            </h2>
            {form.shortDescription && (
              <p className="font-poetry mx-auto mt-2 max-w-lg text-xs italic text-[#4D3219] sm:text-sm">
                {form.shortDescription}
              </p>
            )}
            <div className="my-4 flex items-center justify-center gap-3 text-xs tracking-[0.35em] text-[#8C5A16]" aria-hidden="true">
              <span className="h-px w-8 bg-[#A87528]/60" />
              <span>❈</span>
              <span className="h-px w-8 bg-[#A87528]/60" />
            </div>
            {coverPreview && (
              <img src={coverPreview} alt="Cover preview" className="my-5 max-h-72 w-full rounded-2xl object-cover shadow-sm" />
            )}
            <div className="font-poetry mx-auto max-w-[60ch] break-words whitespace-pre-wrap text-base leading-[1.9] text-[#2A1608] sm:text-lg">
              {form.content || 'Start writing to see your live royal scroll preview...'}
            </div>
            <div className="mt-6 flex items-center justify-center gap-2 text-sm text-[#8C5A16]" aria-hidden="true">
              <span>❧</span>
              <span className="text-xs">❈</span>
            </div>
          </div>
        </HandmadeScrollSheet>
      ) : (
        <div className="space-y-5 rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-4 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-8">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div>
              <label className="font-display mb-1.5 block text-sm font-bold tracking-wide text-[#4D3219] dark:text-[#D9C096]" htmlFor="poemContentType">Content Type</label>
              <select
                id="poemContentType"
                value={form.contentType}
                onChange={(e) => setForm((p) => ({ ...p, contentType: Number(e.target.value) }))}
                className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
              >
                {CONTENT_TYPES.map((ct) => (
                  <option key={ct.value} value={ct.value}>{ct.label}</option>
                ))}
              </select>
            </div>

            <div>
              <label className="font-display mb-1.5 block text-sm font-bold tracking-wide text-[#4D3219] dark:text-[#D9C096]" htmlFor="poemLanguage">Language</label>
              <select
                id="poemLanguage"
                value={form.language}
                onChange={(e) => setForm((p) => ({ ...p, language: e.target.value }))}
                className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
              >
                {LANGUAGES.map((lang) => (
                  <option key={lang} value={lang}>{lang}</option>
                ))}
              </select>
            </div>

            <div>
              <label className="font-display mb-1.5 block text-sm font-bold tracking-wide text-[#4D3219] dark:text-[#D9C096]" htmlFor="poemCategory">Category</label>
              <select
                id="poemCategory"
                value={form.categoryId}
                onChange={(e) => setForm((p) => ({ ...p, categoryId: e.target.value }))}
                className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
              >
                {categories.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </select>
            </div>

            <div>
              <label className="font-display mb-1.5 block text-sm font-bold tracking-wide text-[#4D3219] dark:text-[#D9C096]" htmlFor="poemVisibility">Visibility</label>
              <select
                id="poemVisibility"
                value={form.visibility}
                onChange={(e) => setForm((p) => ({ ...p, visibility: Number(e.target.value) }))}
                className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
              >
                {VISIBILITY_OPTIONS.map((v) => (
                  <option key={v.value} value={v.value}>{v.label}</option>
                ))}
              </select>
            </div>
          </div>

          <HandmadeScrollSheet showCrest className="mx-auto w-full max-w-3xl">
            <div className="space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-[#6D470C]">
                <span className="font-royal inline-flex items-center gap-1.5 rounded-full border border-[#8C5A16]/40 bg-[#B98426]/15 px-3 py-0.5 text-[11px] font-semibold uppercase tracking-wider">
                  <Feather className="h-3 w-3" /> Royal Letter • {contentTypeLabel} Desk
                </span>
                <span className="font-medium text-[#4D3219]">
                  {words} {words === 1 ? 'word' : 'words'} • {form.content.length} chars • ~{estMinutes} min read
                </span>
              </div>

              <WriterPenInput
                id="poemTitle"
                label={`${contentTypeLabel} Title`}
                variant="scroll"
                required
                value={form.title}
                onChange={(e) => setForm((p) => ({ ...p, title: e.target.value }))}
                placeholder={`Inscribe a title for your ${contentTypeLabel.toLowerCase()}...`}
                inputClassName="font-display text-center text-2xl font-bold"
              />

              <WriterPenInput
                id="poemDesc"
                label="Epigraph / Subtitle (Optional)"
                variant="scroll"
                maxLength={500}
                value={form.shortDescription}
                onChange={(e) => setForm((p) => ({ ...p, shortDescription: e.target.value }))}
                placeholder="A brief summary, dedication, or opening epigraph..."
                size="sm"
                inputClassName="text-center italic"
              />

              <div className="flex items-center justify-center gap-2 text-xs tracking-[0.35em] text-[#8C5A16]" aria-hidden="true">
                <span className="h-px w-8 bg-[#A87528]/60" />
                <span>❈</span>
                <span className="h-px w-8 bg-[#A87528]/60" />
              </div>

              <WriterPenTextarea
                id="poemContent"
                label={`${contentTypeLabel} Verses & Manuscript`}
                variant="scroll"
                rows={12}
                required
                value={form.content}
                onChange={(e) => setForm((p) => ({ ...p, content: e.target.value }))}
                placeholder="Write your verses or thoughts onto the royal scroll (supports English, हिन्दी, ગુજરાતી)..."
              />

              <div className="flex items-center justify-center gap-2 pt-1 text-sm text-[#8C5A16]" aria-hidden="true">
                <span>❧</span>
                <span className="text-xs">❈</span>
              </div>
            </div>
          </HandmadeScrollSheet>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <WriterPenInput
              id="poemTags"
              label="Tags (comma separated)"
              value={form.tagsInput}
              onChange={(e) => setForm((p) => ({ ...p, tagsInput: e.target.value }))}
              placeholder="monsoon, ishq, life, gujarati"
              size="sm"
            />

            <div>
              <label className="mb-1.5 block text-sm font-medium">Cover Image (Optional JPG/PNG)</label>
              <label className="flex cursor-pointer items-center gap-2 rounded-xl border border-dashed border-[#B3822B] bg-[#FBF4DF] px-4 py-2.5 text-sm text-[#5E4226] hover:border-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#19120D] dark:text-[#C4AC86]">
                <ImagePlus className="h-4 w-4 shrink-0 text-[#7C1B1B]" />
                <span className="truncate">{coverFile ? coverFile.name : 'Choose cover image...'}</span>
                <input type="file" accept=".jpg,.jpeg,.png" onChange={handleCoverChange} className="hidden" />
              </label>
            </div>
          </div>

          {coverPreview && (
            <div className="relative w-fit">
              <img src={coverPreview} alt="Cover preview" className="max-h-56 rounded-2xl object-cover" />
              {coverFile && (
                <button
                  type="button"
                  onClick={handleClearCover}
                  aria-label="Clear selected cover image"
                  className="absolute right-2 top-2 rounded-full bg-black/70 p-1.5 text-white hover:bg-black"
                >
                  <X className="h-3.5 w-3.5" />
                </button>
              )}
            </div>
          )}

          <label className="flex items-center gap-2.5 text-sm">
            <input
              type="checkbox"
              checked={form.allowComments}
              onChange={(e) => setForm((p) => ({ ...p, allowComments: e.target.checked }))}
              className="h-4 w-4 accent-[#7C1B1B]"
            />
            Allow reader comments on this piece
          </label>

          <div className="flex flex-col gap-3 pt-2 sm:flex-row">
            <button
              type="button"
              disabled={submitting}
              onClick={() => handleSave(false)}
              className="inline-flex items-center justify-center gap-2 rounded-full border border-[#C8A569] px-5 py-2.5 text-sm font-semibold hover:bg-[#FBF4DF] disabled:opacity-60 dark:border-[#4B3621] dark:hover:bg-[#2A1E15]"
            >
              <Save className="h-4 w-4" />
              {submitting ? 'Saving...' : 'Save as Draft'}
            </button>
            <button
              type="button"
              disabled={submitting}
              onClick={() => handleSave(true)}
              className="inline-flex items-center justify-center gap-2 rounded-full bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-white shadow-sm hover:bg-[#651313] disabled:opacity-60"
            >
              <Send className="h-4 w-4" />
              {submitting ? 'Publishing...' : 'Save & Publish'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
