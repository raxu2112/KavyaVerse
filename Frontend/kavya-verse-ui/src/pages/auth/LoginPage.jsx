import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { Eye, EyeOff, Feather, LogIn, Sparkles } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import antiqueScrollImg from '../../assets/antique-quill-scroll.jpg';
import WriterPenInput, { PeacockQuillSvg } from '../../components/auth/WriterPenInput';
import { useAuth } from '../../context/AuthContext';

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const redirectTo = location.state?.from?.pathname || '/dashboard';

  const [form, setForm] = useState({ emailOrUsername: '', password: '' });
  const [showPassword, setShowPassword] = useState(false);
  const [activeField, setActiveField] = useState('emailOrUsername');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setSubmitting(true);

    try {
      const response = await login(form);
      const roles = response?.data?.user?.roles || [];
      if (roles.includes('Admin') && redirectTo === '/dashboard') {
        navigate('/admin', { replace: true });
      } else {
        navigate(redirectTo, { replace: true });
      }
    } catch (err) {
      setError(extractApiError(err, 'Invalid credentials.'));
    } finally {
      setSubmitting(false);
    }
  };

  const deskCue =
    activeField === 'emailOrUsername'
      ? form.emailOrUsername
        ? `Inscribing royal pen name: "${form.emailOrUsername}"`
        : 'Dip Morpankh quill — write your email or username'
      : activeField === 'password'
        ? form.password
          ? 'Sealing private passphrase onto the scroll...'
          : 'Write your secret passphrase on the line below'
        : 'Brass inkwell ready — click any line to write';

  return (
    <div className="mx-auto w-full max-w-5xl px-3 py-4 sm:px-6 sm:py-10 lg:py-16">
      <div className="grid grid-cols-1 overflow-hidden rounded-2xl border-2 border-[#C8A569] bg-[#F7ECCE] shadow-[0_22px_55px_rgba(42,24,11,0.16)] dark:border-[#5A4223] dark:bg-[#1E1510] sm:rounded-3xl lg:grid-cols-12">
        {/* Left: Authentic Maharaja Court Manuscript Cover */}
        <div className="relative flex min-w-0 flex-col justify-between border-b border-[#C8A569]/60 bg-[#2C180E] p-4 text-[#F7ECCE] dark:border-[#5A4223] sm:p-8 lg:col-span-5 lg:border-b-0 lg:border-r">
          <img
            src={antiqueScrollImg}
            alt="Vintage fountain pen and handwritten sepia script on parchment"
            className="pointer-events-none absolute inset-0 h-full w-full object-cover opacity-45"
          />
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 bg-gradient-to-t from-[#1A0D06]/95 via-[#2C180E]/75 to-[#1E1009]/80"
          />

          <div className="relative min-w-0">
            <div className="inline-flex max-w-full items-center gap-2 rounded-full border border-[#D99B38]/45 bg-black/35 px-3 py-1 text-[10px] font-semibold uppercase tracking-[0.14em] text-[#F1CF84] backdrop-blur-sm sm:text-[11px] sm:tracking-[0.2em]">
              <Feather className="h-3.5 w-3.5 shrink-0" />
              <span className="truncate">Rajdarbar Sign-In Scroll</span>
            </div>

            <h2 className="font-display mt-3 text-2xl font-bold leading-snug text-[#FBF2DC] sm:mt-5 sm:text-3xl lg:text-4xl">
              Return to Your Royal Writing Chamber.
            </h2>
            <p className="font-poetry mt-2 hidden text-sm leading-relaxed text-[#E6D4B2] sm:mt-3 sm:block">
              Every draft, shayari, and private chronicle rests beneath your personal seal—protected by walnut ink and per-poem permission.
            </p>
          </div>

          <div className="relative mt-4 space-y-4 sm:mt-8 sm:space-y-5">
            {/* Live Morpankh Inkwell Status */}
            <div className="rounded-2xl border border-[#D99B38]/35 bg-black/45 p-3 backdrop-blur-md sm:p-4">
              <div className="flex min-w-0 items-center gap-3">
                <div className="relative flex h-10 w-10 shrink-0 items-center justify-center rounded-xl border border-[#D99B38]/45 bg-[#24150C] sm:h-12 sm:w-12">
                  {!activeField ? (
                    <PeacockQuillSvg className="animate-pen-idle h-8 w-8 sm:h-10 sm:w-10" />
                  ) : (
                    <Sparkles className="h-4 w-4 text-[#F1CF84]" />
                  )}
                </div>
                <div className="min-w-0 flex-1">
                  <div className="text-[10px] font-semibold uppercase tracking-wider text-[#F1CF84] sm:text-[11px]">
                    {activeField ? 'Morpankh Quill Writing' : 'Morpankh Quill Parked'}
                  </div>
                  <p className="font-poetry line-clamp-2 break-words text-xs text-[#F5E7CA] sm:truncate">
                    {deskCue}
                  </p>
                </div>
              </div>
            </div>

            <blockquote className="hidden border-l-2 border-[#D99B38]/65 pl-3.5 lg:block">
              <p className="font-poetry text-xs italic leading-relaxed text-[#EFE2C6]">
                &ldquo;Where words echo across palace courtyards, even whispered ink becomes immortal.&rdquo;
              </p>
              <footer className="mt-1 text-[11px] font-medium text-[#D9BE91]">
                — KavyaVerse Sabha
              </footer>
            </blockquote>
          </div>
        </div>

        {/* Right: Interactive Ruled Parchment Ledger Form */}
        <div className="relative min-w-0 p-4 sm:p-9 lg:col-span-7 lg:p-11">
          <div className="mb-4 sm:mb-6">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h1 className="font-display text-2xl font-bold text-[#2A180B] dark:text-[#F2E4C6] sm:text-4xl">Welcome Back</h1>
              <span className="hidden rounded-full border border-[#C8A569] bg-[#FBF4DF] px-3 py-1 text-[11px] font-semibold text-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#261B13] dark:text-[#E8C678] sm:inline-block">
                Morpankh Pen Active
              </span>
            </div>
            <p className="font-poetry mt-1 text-xs text-[#5E4226] dark:text-[#C4AC86] sm:text-sm">
              Type below—watch the peacock feather quill write every character across your scroll.
            </p>
          </div>

          {error && (
            <div className="mb-4 rounded-xl border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-800 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300 sm:mb-5">
              {error}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-5 pt-1 sm:space-y-7 sm:pt-2">
            <WriterPenInput
              id="emailOrUsername"
              label="Email or Pen Username"
              type="text"
              required
              autoComplete="username"
              value={form.emailOrUsername}
              onChange={(e) => setForm((prev) => ({ ...prev, emailOrUsername: e.target.value }))}
              placeholder="kavi@kavyaverse.com or username"
              isActive={activeField === 'emailOrUsername'}
              onFocusField={() => setActiveField('emailOrUsername')}
              onBlurField={() => setActiveField((curr) => (curr === 'emailOrUsername' ? '' : curr))}
            />

            <WriterPenInput
              id="password"
              label="Secret Passphrase"
              labelRight={
                <Link to="/forgot-password" className="text-xs font-medium text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                  Forgot passphrase?
                </Link>
              }
              type={showPassword ? 'text' : 'password'}
              required
              autoComplete="current-password"
              value={form.password}
              onChange={(e) => setForm((prev) => ({ ...prev, password: e.target.value }))}
              placeholder="Enter your password"
              isActive={activeField === 'password'}
              isMaskedPassword={!showPassword}
              onFocusField={() => setActiveField('password')}
              onBlurField={() => setActiveField((curr) => (curr === 'password' ? '' : curr))}
              rightAdornment={
                <button
                  type="button"
                  onMouseDown={(e) => e.preventDefault()}
                  onClick={() => setShowPassword((prev) => !prev)}
                  className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full p-1 text-[#6D4F30] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:text-white"
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                >
                  {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              }
            />

            <button
              type="submit"
              disabled={submitting}
              className="inline-flex w-full items-center justify-center gap-2 rounded-full border border-[#B3822B] bg-gradient-to-r from-[#7C1B1B] via-[#8F2424] to-[#651313] px-6 py-3 text-sm font-semibold text-[#FCF3DE] shadow-[0_6px_20px_rgba(124,27,27,0.3)] transition-all hover:brightness-110 disabled:opacity-60"
            >
              <LogIn className="h-4 w-4 text-[#F1CF84]" />
              {submitting ? 'Unsealing Your Chamber...' : 'Sign In to KavyaVerse'}
            </button>
          </form>

          <p className="mt-5 border-t border-[#C8A569]/45 pt-4 text-center text-sm text-[#5E4226] dark:border-[#4B3621] dark:text-[#C4AC86] sm:mt-7 sm:pt-5">
            New to the Sabha?{' '}
            <Link to="/register" className="font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
              Claim a writer&apos;s account
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
