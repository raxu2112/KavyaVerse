import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CheckCircle2, MailWarning } from 'lucide-react';
import { authApi } from '../../api/authApi';
import { extractApiError } from '../../api/axiosClient';
import WriterPenInput from '../../components/auth/WriterPenInput';

export default function VerifyEmailPage() {
  const [searchParams] = useSearchParams();
  const email = searchParams.get('email') || '';
  const token = searchParams.get('token') || '';

  const [status, setStatus] = useState(email && token ? 'verifying' : 'idle');
  const [message, setMessage] = useState('');
  const [resendEmail, setResendEmail] = useState(email);

  useEffect(() => {
    if (!email || !token) return;
    authApi
      .verifyEmail({ email, token })
      .then((res) => {
        setStatus('success');
        setMessage(res.data?.message || 'Your email has been verified.');
      })
      .catch((err) => {
        setStatus('error');
        setMessage(extractApiError(err, 'Verification failed.'));
      });
  }, [email, token]);

  const handleResend = async (e) => {
    e.preventDefault();
    try {
      const res = await authApi.resendVerification({ email: resendEmail });
      setStatus('sent');
      setMessage(res.data?.message || 'Verification email requested.');
    } catch (err) {
      setStatus('error');
      setMessage(extractApiError(err));
    }
  };

  return (
    <div className="mx-auto w-full max-w-md px-3 py-6 sm:px-4 sm:py-16">
      <div className="rounded-2xl border-2 border-[#C8A569] bg-[#F7ECCE] p-5 shadow-[0_14px_38px_rgba(42,24,11,0.12)] dark:border-[#5A4223] dark:bg-[#1E1510] sm:rounded-3xl sm:p-9">
        {status === 'verifying' && <p className="text-center text-sm">Verifying your royal seal address...</p>}

        {status === 'success' && (
          <div className="text-center">
            <CheckCircle2 className="mx-auto h-12 w-12 text-emerald-700 dark:text-emerald-400" />
            <h1 className="font-display mt-3 text-3xl font-bold">Email Verified</h1>
            <p className="mt-2 text-sm text-[#5E4226] dark:text-[#C4AC86]">{message}</p>
            <Link to="/login" className="mt-6 inline-block rounded-full border border-[#B3822B] bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-[#FCF3DE]">
              Sign In
            </Link>
          </div>
        )}

        {(status === 'error' || status === 'idle' || status === 'sent') && (
          <div>
            <div className="flex items-center gap-2">
              <MailWarning className="h-6 w-6 text-[#7C1B1B] dark:text-[#E8C678]" />
              <h1 className="font-display text-2xl font-bold">Email Verification</h1>
            </div>
            {message && <p className="mt-3 text-sm text-[#5E4226] dark:text-[#C4AC86]">{message}</p>}

            <form onSubmit={handleResend} className="mt-5 space-y-3">
              <WriterPenInput
                id="resendEmail"
                type="email"
                required
                value={resendEmail}
                onChange={(e) => setResendEmail(e.target.value)}
                placeholder="Enter your email to resend verification"
                size="sm"
              />
              <button type="submit" className="w-full rounded-full border border-[#B3822B] bg-[#7C1B1B] py-2.5 text-sm font-semibold text-[#FCF3DE]">
                Resend Verification Link
              </button>
            </form>
          </div>
        )}
      </div>
    </div>
  );
}
