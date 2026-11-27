import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Eye, EyeOff, Feather, ImagePlus, ScrollText, UserPlus } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import antiqueScrollImg from '../../assets/antique-quill-scroll.jpg';
import WriterPenInput, { PeacockQuillSvg, WriterPenTextarea } from '../../components/auth/WriterPenInput';
import { useAuth } from '../../context/AuthContext';

export default function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();

  const [form, setForm] = useState({
    fullName: '',
    username: '',
    email: '',
    password: '',
    confirmPassword: '',
    bio: '',
  });
  const [activeField, setActiveField] = useState('fullName');
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirm, setShowConfirm] = useState(false);
  const [avatarFile, setAvatarFile] = useState(null);
  const [avatarPreview, setAvatarPreview] = useState('');
  const avatarUrlRef = useRef('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');

  useEffect(() => {
    return () => {
      if (avatarUrlRef.current) {
        URL.revokeObjectURL(avatarUrlRef.current);
      }
    };
  }, []);

  const handleFileChange = (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (!['image/jpeg', 'image/png'].includes(file.type)) {
      setError('Portrait must be a JPG or PNG image.');
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      setError('Portrait must be under 5 MB.');
      return;
    }
    if (avatarUrlRef.current) {
      URL.revokeObjectURL(avatarUrlRef.current);
    }
    const url = URL.createObjectURL(file);
    avatarUrlRef.current = url;
    setError('');
    setAvatarFile(file);
    setAvatarPreview(url);
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setSuccessMessage('');

    if (form.password !== form.confirmPassword) {
      setError('Passwords do not match.');
      return;
    }

    const payload = new FormData();
    payload.append('fullName', form.fullName);
    payload.append('username', form.username);
    payload.append('email', form.email);
    payload.append('password', form.password);
    payload.append('confirmPassword', form.confirmPassword);
    if (form.bio.trim()) payload.append('bio', form.bio.trim());
    if (avatarFile) payload.append('profilePicture', avatarFile);

    setSubmitting(true);
    try {
      const res = await register(payload);
      if (res?.data?.accessToken) {
        navigate('/dashboard', { replace: true });
      } else {
        setSuccessMessage(res?.message || 'Royal scroll sealed! Check your email to verify your account.');
      }
    } catch (err) {
      setError(extractApiError(err, 'Registration failed.'));
    } finally {
      setSubmitting(false);
    }
  };

  const charterCue =
    activeField === 'fullName'
      ? 'Inscribing your royal poet title...'
      : activeField === 'username'
        ? 'Claiming your unique pen signature...'
        : activeField === 'email'
          ? 'Addressing messengers to your chamber...'
          : activeField === 'password' || activeField === 'confirmPassword'
            ? 'Setting your secret wax seal phrase...'
            : 'Morpankh quill ready at the charter';

  return (
    <div className="mx-auto w-full max-w-5xl px-3 py-4 sm:px-6 sm:py-10 lg:py-14">
      <div className="grid grid-cols-1 overflow-hidden rounded-2xl border-2 border-[#C8A569] bg-[#F7ECCE] shadow-[0_22px_55px_rgba(42,24,11,0.16)] dark:border-[#5A4223] dark:bg-[#1E1510] sm:rounded-3xl lg:grid-cols-12">
        {/* Left Charter Header Panel with Antique Calligraphy Background */}
        <div className="relative flex min-w-0 flex-col justify-between border-b border-[#C8A569]/60 bg-[#2C180E] p-4 text-[#F7ECCE] dark:border-[#5A4223] sm:p-8 lg:col-span-4 lg:border-b-0 lg:border-r">
          <img
            src={antiqueScrollImg}
            alt="Antique handwritten royal manuscript and fountain pen"
            className="pointer-events-none absolute inset-0 h-full w-full object-cover opacity-40 sepia-[0.2]"
          />
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 bg-gradient-to-b from-[#231209]/90 via-[#2E190E]/75 to-[#1D0F08]/95"
          />

          <div className="relative min-w-0">
            <div className="inline-flex max-w-full items-center gap-2 rounded-full border border-[#D99B38]/45 bg-black/35 px-3 py-1 text-[10px] font-semibold uppercase tracking-[0.14em] text-[#F1CF84] sm:text-[11px] sm:tracking-[0.2em]">
              <ScrollText className="h-3.5 w-3.5 shrink-0" />
              <span className="truncate">Rajdarbar Charter</span>
            </div>
            <h2 className="font-display mt-3 text-2xl font-bold leading-snug text-[#FBF2DC] sm:mt-5 sm:text-3xl lg:text-4xl">
              Inscribe Your Name Among Poets.
            </h2>
            <p className="font-poetry mt-2 hidden text-sm leading-relaxed text-[#E6D4B2] sm:mt-3 sm:block">
              Craft verses in English, हिन्दी, or ગુજરાતી, seal private scrolls under your royal key, and share timeless ink with readers.
            </p>
          </div>

          <div className="relative mt-4 space-y-4 sm:mt-8">
            <div className="rounded-2xl border border-[#D99B38]/35 bg-black/40 p-3 backdrop-blur-sm sm:p-4">
              <div className="flex min-w-0 items-center gap-3">
                <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl border border-[#D99B38]/40 bg-[#26160D] sm:h-12 sm:w-12">
                  <PeacockQuillSvg className="animate-pen-idle h-8 w-8 sm:h-10 sm:w-10" />
                </div>
                <div className="min-w-0 flex-1">
                  <div className="text-[10px] font-semibold uppercase tracking-wider text-[#F1CF84] sm:text-[11px]">
                    Morpankh Kalam
                  </div>
                  <p className="font-poetry line-clamp-2 break-words text-xs text-[#F5E7CA] sm:truncate">{charterCue}</p>
                </div>
              </div>
            </div>

            <div className="hidden items-center gap-2 text-xs italic text-[#D9BE91] lg:flex">
              <Feather className="h-3.5 w-3.5 text-[#D99B38]" /> Every field writes live with your peacock quill.
            </div>
          </div>
        </div>

        {/* Right Ruled Scroll Form */}
        <div className="min-w-0 p-4 sm:p-9 lg:col-span-8">
          <div className="mb-5 flex flex-wrap items-center justify-between gap-2 border-b border-[#C8A569]/45 pb-4 dark:border-[#4B3621] sm:mb-6">
            <div className="min-w-0">
              <h1 className="font-display text-2xl font-bold text-[#2A180B] dark:text-[#F2E4C6] sm:text-3xl">Create Your Writer Account</h1>
              <p className="font-poetry mt-1 text-xs text-[#5E4226] dark:text-[#C4AC86] sm:text-sm">
                Write your details onto the royal ledger below.
              </p>
            </div>
            <span className="hidden rounded-full border border-[#C8A569] bg-[#FBF4DF] px-3 py-1 text-[11px] font-semibold text-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#261B13] dark:text-[#E8C678] sm:inline-block">
              Morpankh Pen Enabled
            </span>
          </div>

          {error && (
            <div className="mb-4 rounded-xl border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-800 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300">
              {error}
            </div>
          )}

          {successMessage && (
            <div className="mb-4 rounded-xl border border-emerald-300 bg-emerald-50 px-4 py-3 text-sm text-emerald-800 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300">
              {successMessage}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-6 pt-2">
            <div className="flex flex-wrap items-center gap-4">
              {avatarPreview ? (
                <img src={avatarPreview} alt="Avatar preview" className="h-16 w-16 shrink-0 rounded-full border-2 border-[#B3822B] object-cover" />
              ) : (
                <div className="flex h-16 w-16 shrink-0 items-center justify-center rounded-full border-2 border-dashed border-[#B3822B] bg-[#FBF4DF] text-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#19120D] dark:text-[#E8C678]">
                  <ImagePlus className="h-6 w-6" />
                </div>
              )}
              <div>
                <label className="inline-block cursor-pointer rounded-full border border-[#B3822B] bg-[#FBF4DF] px-4 py-1.5 text-xs font-semibold text-[#4D3219] hover:bg-[#F3E4BE] dark:border-[#5A4223] dark:bg-[#261B13] dark:text-[#F2E4C6]">
                  Upload Portrait (Optional)
                  <input type="file" accept=".jpg,.jpeg,.png" onChange={handleFileChange} className="hidden" />
                </label>
                <p className="mt-1 text-xs text-[#6D4F30] dark:text-[#B89D74]">JPG or PNG up to 5 MB</p>
              </div>
            </div>

            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 sm:gap-6">
              <WriterPenInput
                id="fullName"
                label="Full Name"
                type="text"
                required
                value={form.fullName}
                onChange={(e) => setForm((prev) => ({ ...prev, fullName: e.target.value }))}
                placeholder="Aarav Mehta"
                isActive={activeField === 'fullName'}
                onFocusField={() => setActiveField('fullName')}
                onBlurField={() => setActiveField((curr) => (curr === 'fullName' ? '' : curr))}
              />

              <WriterPenInput
                id="username"
                label="Pen Username"
                type="text"
                required
                value={form.username}
                onChange={(e) => setForm((prev) => ({ ...prev, username: e.target.value }))}
                placeholder="aarav_writes"
                isActive={activeField === 'username'}
                onFocusField={() => setActiveField('username')}
                onBlurField={() => setActiveField((curr) => (curr === 'username' ? '' : curr))}
              />
            </div>

            <WriterPenInput
              id="email"
              label="Email Address"
              type="email"
              required
              autoComplete="email"
              value={form.email}
              onChange={(e) => setForm((prev) => ({ ...prev, email: e.target.value }))}
              placeholder="aarav@example.com"
              isActive={activeField === 'email'}
              onFocusField={() => setActiveField('email')}
              onBlurField={() => setActiveField((curr) => (curr === 'email' ? '' : curr))}
            />

            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 sm:gap-6">
              <WriterPenInput
                id="regPassword"
                label="Password"
                type={showPassword ? 'text' : 'password'}
                required
                value={form.password}
                onChange={(e) => setForm((prev) => ({ ...prev, password: e.target.value }))}
                placeholder="Min 8 chars, Aa1!"
                isActive={activeField === 'password'}
                isMaskedPassword={!showPassword}
                onFocusField={() => setActiveField('password')}
                onBlurField={() => setActiveField((curr) => (curr === 'password' ? '' : curr))}
                rightAdornment={
                  <button
                    type="button"
                    onMouseDown={(e) => e.preventDefault()}
                    onClick={() => setShowPassword((p) => !p)}
                    aria-label={showPassword ? 'Hide password' : 'Show password'}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-[#6D4F30] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:text-white"
                  >
                    {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                }
              />

              <WriterPenInput
                id="confirmPassword"
                label="Confirm Password"
                type={showConfirm ? 'text' : 'password'}
                required
                value={form.confirmPassword}
                onChange={(e) => setForm((prev) => ({ ...prev, confirmPassword: e.target.value }))}
                placeholder="Repeat password"
                isActive={activeField === 'confirmPassword'}
                isMaskedPassword={!showConfirm}
                onFocusField={() => setActiveField('confirmPassword')}
                onBlurField={() => setActiveField((curr) => (curr === 'confirmPassword' ? '' : curr))}
                rightAdornment={
                  <button
                    type="button"
                    onMouseDown={(e) => e.preventDefault()}
                    onClick={() => setShowConfirm((p) => !p)}
                    aria-label={showConfirm ? 'Hide confirm password' : 'Show confirm password'}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-[#6D4F30] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:text-white"
                  >
                    {showConfirm ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                }
              />
            </div>

            <WriterPenTextarea
              id="bio"
              label="Short Bio (Optional)"
              rows={3}
              maxLength={500}
              value={form.bio}
              onChange={(e) => setForm((prev) => ({ ...prev, bio: e.target.value }))}
              placeholder="Tell readers what inspires your poetry and stories..."
              isActive={activeField === 'bio'}
              onFocusField={() => setActiveField('bio')}
              onBlurField={() => setActiveField((curr) => (curr === 'bio' ? '' : curr))}
            />

            <button
              type="submit"
              disabled={submitting}
              className="inline-flex w-full items-center justify-center gap-2 rounded-full border border-[#B3822B] bg-gradient-to-r from-[#7C1B1B] via-[#8F2424] to-[#6B1515] px-5 py-3 text-sm font-semibold text-[#FCF3DE] shadow-[0_6px_18px_rgba(124,27,27,0.28)] transition-all hover:brightness-110 disabled:opacity-60"
            >
              <UserPlus className="h-4 w-4 text-[#F1CF84]" />
              {submitting ? 'Sealing Royal Account...' : 'Stamp & Create Account'}
            </button>
          </form>

          <p className="mt-6 border-t border-[#C8A569]/45 pt-4 text-center text-sm text-[#5E4226] dark:border-[#4B3621] dark:text-[#C4AC86]">
            Already holding a royal seal?{' '}
            <Link to="/login" className="font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
              Sign In
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
