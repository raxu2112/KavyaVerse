import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { KeyRound } from 'lucide-react';
import { authApi } from '../../api/authApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const [form, setForm] = useState({
    email: searchParams.get('email') || '',
    token: searchParams.get('token') || '',
    newPassword: '',
    confirmPassword: '',
  });
  const [submitting, setSubmitting] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setMessage('');

    if (form.newPassword !== form.confirmPassword) {
      setError('Passwords do not match.');
      return;
    }

    setSubmitting(true);
    try {
      const res = await authApi.resetPassword(form);
      setMessage(res.data?.message || 'Password reset successfully.');
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="mx-auto w-full max-w-md px-3 py-6 sm:px-4 sm:py-16">
      <div className="rounded-2xl border-2 border-[#C8A569] bg-[#F7ECCE] p-5 shadow-[0_14px_38px_rgba(42,24,11,0.12)] dark:border-[#5A4223] dark:bg-[#1E1510] sm:rounded-3xl sm:p-9">
        <h1 className="font-display text-3xl font-bold">Choose New Passphrase</h1>

        {error && (
          <div className="mt-4 rounded-xl border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-800 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
            {error}
          </div>
        )}
        {message && (
          <div className="mt-4 rounded-xl border border-emerald-300 bg-emerald-50 px-4 py-3 text-sm text-emerald-800 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300">
            {message}
          </div>
        )}

        <form onSubmit={handleSubmit} className="mt-6 space-y-4">
          <WriterPenInput
            id="resetEmail"
            label="Email"
            type="email"
            required
            autoComplete="email"
            value={form.email}
            onChange={(e) => setForm((prev) => ({ ...prev, email: e.target.value }))}
          />
          <WriterPenInput
            id="resetToken"
            label="Reset Token"
            type="text"
            required
            value={form.token}
            onChange={(e) => setForm((prev) => ({ ...prev, token: e.target.value }))}
          />
          <WriterPenInput
            id="newPassword"
            label="New Password"
            type="password"
            required
            isMaskedPassword
            value={form.newPassword}
            onChange={(e) => setForm((prev) => ({ ...prev, newPassword: e.target.value }))}
          />
          <WriterPenInput
            id="confirmNewPassword"
            label="Confirm Password"
            type="password"
            required
            isMaskedPassword
            value={form.confirmPassword}
            onChange={(e) => setForm((prev) => ({ ...prev, confirmPassword: e.target.value }))}
          />

          <button
            type="submit"
            disabled={submitting}
            className="inline-flex w-full items-center justify-center gap-2 rounded-full border border-[#B3822B] bg-gradient-to-r from-[#7C1B1B] to-[#651313] px-5 py-2.5 text-sm font-semibold text-[#FCF3DE] hover:brightness-110 disabled:opacity-60"
          >
            <KeyRound className="h-4 w-4 text-[#F1CF84]" />
            {submitting ? 'Resetting...' : 'Reset Password'}
          </button>
        </form>

        <p className="mt-6 text-center text-sm">
          <Link to="/login" className="font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
            Proceed to Sign In
          </Link>
        </p>
      </div>
    </div>
  );
}
