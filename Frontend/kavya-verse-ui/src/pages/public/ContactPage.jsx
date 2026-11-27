import { useState } from 'react';
import { Send } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import WriterPenInput, { WriterPenTextarea } from '../../components/auth/WriterPenInput';

export default function ContactPage() {
  const [form, setForm] = useState({ name: '', email: '', subject: '', message: '' });
  const [submitting, setSubmitting] = useState(false);
  const [status, setStatus] = useState({ type: '', text: '' });

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    setStatus({ type: '', text: '' });
    try {
      const res = await poemsApi.submitContact(form);
      setStatus({ type: 'success', text: res.data?.message || 'Message received!' });
      setForm({ name: '', email: '', subject: '', message: '' });
    } catch (err) {
      setStatus({ type: 'error', text: extractApiError(err) });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="mx-auto max-w-2xl px-4 py-12 sm:px-6">
      <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-8 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-10">
        <h1 className="font-display text-4xl font-bold">Contact Us</h1>
        <p className="mt-2 text-sm text-[#5E4226] dark:text-[#C4AC86]">
          Questions, feedback, or partnership ideas? Send us a message directly.
        </p>

        {status.text && (
          <div className={`mt-4 rounded-xl border px-4 py-3 text-sm ${
            status.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
              : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
          }`}>
            {status.text}
          </div>
        )}

        <form onSubmit={handleSubmit} className="mt-6 space-y-4">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <WriterPenInput
              id="contactName"
              label="Name"
              type="text"
              required
              value={form.name}
              onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))}
              size="sm"
            />
            <WriterPenInput
              id="contactEmail"
              label="Email"
              type="email"
              required
              value={form.email}
              onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))}
              size="sm"
            />
          </div>
          <WriterPenInput
            id="contactSubject"
            label="Subject"
            type="text"
            required
            value={form.subject}
            onChange={(e) => setForm((p) => ({ ...p, subject: e.target.value }))}
            size="sm"
          />
          <WriterPenTextarea
            id="contactMessage"
            label="Message"
            rows={5}
            required
            minLength={10}
            value={form.message}
            onChange={(e) => setForm((p) => ({ ...p, message: e.target.value }))}
          />
          <button type="submit" disabled={submitting}
            className="inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-60">
            <Send className="h-4 w-4" />
            {submitting ? 'Sending...' : 'Send Message'}
          </button>
        </form>
      </div>
    </div>
  );
}
