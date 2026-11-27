import { useCallback, useEffect, useState } from 'react';
import { Compass, Plus, Tag, Trash2 } from 'lucide-react';
import { adminApi } from '../../api/adminApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';
import EmptyState from '../../components/common/EmptyState';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';

export function AdminCategoriesPage() {
  const [categories, setCategories] = useState([]);
  const [form, setForm] = useState({ name: '', description: '', displayOrder: 10, isActive: true });
  const [loading, setLoading] = useState(true);
  const [msg, setMsg] = useState({ type: '', text: '' });

  const load = useCallback(() => {
    setLoading(true);
    adminApi
      .getCategories()
      .then((res) => setCategories(res.data?.data || []))
      .catch((err) => setMsg({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => { load(); }, [load]);

  const handleCreate = async (e) => {
    e.preventDefault();
    setMsg({ type: '', text: '' });
    try {
      await adminApi.createCategory({ ...form, displayOrder: Number(form.displayOrder) });
      setForm({ name: '', description: '', displayOrder: 10, isActive: true });
      setMsg({ type: 'success', text: 'Category created.' });
      load();
    } catch (err) {
      setMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  const handleDelete = async (id) => {
    try {
      await adminApi.deleteCategory(id);
      setMsg({ type: 'success', text: 'Category removed or deactivated.' });
      load();
    } catch (err) {
      setMsg({ type: 'error', text: extractApiError(err) });
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="font-display text-3xl font-bold">Manage Categories</h1>

      {msg.text && (
        <div className={`rounded-2xl border px-4 py-3 text-sm ${
          msg.type === 'success'
            ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
            : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
        }`}>
          {msg.text}
        </div>
      )}

      <form onSubmit={handleCreate} className="grid grid-cols-1 gap-3 rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 dark:border-[#4B3621] dark:bg-[#1E1510] sm:grid-cols-4">
        <WriterPenInput
          id="categoryName"
          type="text"
          required
          placeholder="Category name"
          value={form.name}
          onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))}
          size="sm"
        />
        <WriterPenInput
          id="categoryDescription"
          type="text"
          placeholder="Description"
          value={form.description}
          onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))}
          size="sm"
          className="sm:col-span-2"
        />
        <button type="submit" className="inline-flex items-center justify-center gap-1.5 rounded-full bg-[#7C1B1B] px-4 py-2 text-xs font-semibold text-white hover:bg-[#651313]">
          <Plus className="h-4 w-4" /> Add Category
        </button>
      </form>

      {loading ? (
        <ListSkeleton count={4} />
      ) : categories.length === 0 ? (
        <EmptyState icon={Compass} title="No Categories Yet" description="Create a literary category above." />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {categories.map((cat) => (
            <div key={cat.id} className="flex items-center justify-between gap-3 rounded-2xl border border-[#C8A569] bg-[#F7ECCE] p-4 dark:border-[#4B3621] dark:bg-[#1E1510]">
              <div className="min-w-0 flex-1">
                <div className="truncate font-semibold">
                  {cat.name} {!cat.isActive && <span className="text-xs text-rose-500">(Inactive)</span>}
                </div>
                <div className="truncate text-xs text-[#6D4F30] dark:text-[#B89D74]">{cat.poemCount} poems • /{cat.slug}</div>
              </div>
              <button
                type="button"
                onClick={() => handleDelete(cat.id)}
                aria-label={`Delete category ${cat.name}`}
                className="shrink-0 rounded-full border border-rose-200 p-2 text-rose-600 hover:bg-rose-50 dark:border-rose-900/50"
              >
                <Trash2 className="h-3.5 w-3.5" />
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function AdminTagsPage() {
  const [tags, setTags] = useState([]);
  const [newTag, setNewTag] = useState('');
  const [loading, setLoading] = useState(true);
  const [msg, setMsg] = useState('');

  const load = useCallback(() => {
    setLoading(true);
    adminApi
      .getTags()
      .then((res) => setTags(res.data?.data || []))
      .catch((err) => setMsg(extractApiError(err)))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => { load(); }, [load]);

  const handleAdd = async (e) => {
    e.preventDefault();
    setMsg('');
    try {
      await adminApi.createTag(newTag);
      setNewTag('');
      load();
    } catch (err) {
      setMsg(extractApiError(err));
    }
  };

  const handleDelete = async (id) => {
    try {
      await adminApi.deleteTag(id);
      load();
    } catch (err) {
      setMsg(extractApiError(err));
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="font-display text-3xl font-bold">Manage Tags</h1>
      {msg && (
        <div className="rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
          {msg}
        </div>
      )}

      <form onSubmit={handleAdd} className="flex flex-col gap-3 sm:flex-row">
        <WriterPenInput
          id="newTagInput"
          type="text"
          required
          value={newTag}
          onChange={(e) => setNewTag(e.target.value)}
          placeholder="New tag name..."
          size="sm"
          roundedClass="rounded-full"
          className="w-full sm:w-64"
        />
        <button type="submit" className="inline-flex w-fit items-center gap-1.5 rounded-full bg-[#7C1B1B] px-5 py-2 text-xs font-semibold text-white hover:bg-[#651313]">
          <Plus className="h-4 w-4" /> Create Tag
        </button>
      </form>

      {loading ? (
        <ListSkeleton count={2} />
      ) : tags.length === 0 ? (
        <EmptyState icon={Tag} title="No Tags Yet" description="Create your first discovery tag above." />
      ) : (
        <div className="flex flex-wrap gap-2">
          {tags.map((t) => (
            <div key={t.id} className="inline-flex items-center gap-2 rounded-full border border-[#C8A569] bg-[#F7ECCE] px-3.5 py-1.5 text-xs dark:border-[#4B3621] dark:bg-[#1E1510]">
              <span>#{t.name} ({t.poemCount})</span>
              <button
                type="button"
                onClick={() => handleDelete(t.id)}
                aria-label={`Delete tag ${t.name}`}
                className="text-rose-600 hover:underline"
              >
                <Trash2 className="h-3.5 w-3.5" />
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
