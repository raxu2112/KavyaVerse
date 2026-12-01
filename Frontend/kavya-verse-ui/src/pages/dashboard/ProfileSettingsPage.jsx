import { useEffect, useRef, useState } from 'react';
import { ImagePlus, KeyRound, Save, Trash2 } from 'lucide-react';
import { authApi } from '../../api/authApi';
import { extractApiError, setAccessToken } from '../../api/axiosClient';
import { usersApi } from '../../api/usersApi';
import WriterPenInput, { WriterPenTextarea } from '../../components/auth/WriterPenInput';
import { ListSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';
import { useAuth } from '../../context/AuthContext';
import { useTheme } from '../../context/ThemeContext';

const MAX_RAW_AVATAR_BYTES = 15 * 1024 * 1024;
const MAX_UPLOAD_AVATAR_BYTES = 4 * 1024 * 1024;
const AVATAR_MAX_DIMENSION = 512;

function loadImageElement(objectUrl) {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => resolve(img);
    img.onerror = () => reject(new Error('Could not read the selected image file.'));
    img.src = objectUrl;
  });
}

async function prepareAvatarFile(file) {
  const isImageType =
    file.type.startsWith('image/') || /\.(jpe?g|png|webp)$/i.test(file.name || '');
  if (!isImageType) {
    throw new Error('Please choose a JPG, PNG, or WebP image.');
  }
  if (file.size > MAX_RAW_AVATAR_BYTES) {
    throw new Error('Image is too large. Please select an image under 15 MB.');
  }

  const tempUrl = URL.createObjectURL(file);
  try {
    const img = await loadImageElement(tempUrl);
    const scale = Math.min(1, AVATAR_MAX_DIMENSION / Math.max(img.width || 1, img.height || 1));
    const width = Math.max(1, Math.round((img.width || AVATAR_MAX_DIMENSION) * scale));
    const height = Math.max(1, Math.round((img.height || AVATAR_MAX_DIMENSION) * scale));

    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const ctx = canvas.getContext('2d');
    if (!ctx) {
      return file;
    }

    ctx.drawImage(img, 0, 0, width, height);

    const outputMime = file.type === 'image/png' ? 'image/png' : 'image/jpeg';
    const outputExt = outputMime === 'image/png' ? '.png' : '.jpg';
    const blob = await new Promise((resolve) =>
      canvas.toBlob(resolve, outputMime, outputMime === 'image/jpeg' ? 0.88 : undefined)
    );

    if (!blob) {
      return file;
    }

    if (blob.size > MAX_UPLOAD_AVATAR_BYTES && outputMime === 'image/png') {
      const jpegBlob = await new Promise((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.85));
      if (jpegBlob && jpegBlob.size <= MAX_UPLOAD_AVATAR_BYTES) {
        const baseName = (file.name || 'avatar').replace(/\.[^.]+$/, '');
        return new File([jpegBlob], `${baseName}.jpg`, { type: 'image/jpeg' });
      }
    }

    if (blob.size > MAX_UPLOAD_AVATAR_BYTES) {
      throw new Error('Processed image is still too large. Please choose a smaller photo.');
    }

    const baseName = (file.name || 'avatar').replace(/\.[^.]+$/, '');
    return new File([blob], `${baseName}${outputExt}`, { type: outputMime });
  } finally {
    URL.revokeObjectURL(tempUrl);
  }
}

export default function ProfileSettingsPage() {
  const { setUser, refreshCurrentUser } = useAuth();
  const { applyThemePreference } = useTheme();

  const [loading, setLoading] = useState(true);
  const [profileForm, setProfileForm] = useState({ fullName: '', bio: '', removeAvatar: false });
  const [currentAvatar, setCurrentAvatar] = useState('');
  const [newAvatarFile, setNewAvatarFile] = useState(null);
  const [newAvatarPreview, setNewAvatarPreview] = useState('');
  const avatarObjectUrlRef = useRef('');

  const [settingsForm, setSettingsForm] = useState({
    preferredTheme: 'Light',
    preferredLanguage: 'English',
    defaultPoemVisibility: 1,
    emailNotificationsEnabled: true,
    notifyOnAccessRequest: true,
    notifyOnComment: true,
    notifyOnFollow: true,
    notifyOnLike: true,
    showReadingTime: true,
  });

  const [passwordForm, setPasswordForm] = useState({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  });

  const [statusMessage, setStatusMessage] = useState({ type: '', text: '' });
  const [savingProfile, setSavingProfile] = useState(false);
  const [savingSettings, setSavingSettings] = useState(false);
  const [savingPassword, setSavingPassword] = useState(false);

  useEffect(() => {
    return () => {
      if (avatarObjectUrlRef.current) {
        URL.revokeObjectURL(avatarObjectUrlRef.current);
      }
    };
  }, []);

  useEffect(() => {
    usersApi
      .getOwnProfile()
      .then((res) => {
        const data = res.data?.data;
        if (!data) return;
        setProfileForm({ fullName: data.fullName || '', bio: data.bio || '', removeAvatar: false });
        setCurrentAvatar(data.profilePictureUrl || '');
        if (data.settings) {
          setSettingsForm(data.settings);
        }
      })
      .catch((err) => setStatusMessage({ type: 'error', text: extractApiError(err) }))
      .finally(() => setLoading(false));
  }, []);

  const handleAvatarChange = async (e) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;

    setStatusMessage({ type: '', text: '' });
    try {
      const preparedFile = await prepareAvatarFile(file);
      if (avatarObjectUrlRef.current) {
        URL.revokeObjectURL(avatarObjectUrlRef.current);
      }
      const url = URL.createObjectURL(preparedFile);
      avatarObjectUrlRef.current = url;
      setNewAvatarFile(preparedFile);
      setNewAvatarPreview(url);
      setProfileForm((prev) => ({ ...prev, removeAvatar: false }));
    } catch (err) {
      setStatusMessage({ type: 'error', text: err.message || 'Could not process the selected image.' });
    }
  };

  const handleProfileSave = async (e) => {
    e.preventDefault();
    setSavingProfile(true);
    setStatusMessage({ type: '', text: '' });

    const payload = new FormData();
    payload.append('fullName', profileForm.fullName);
    payload.append('bio', profileForm.bio || '');
    payload.append('removeAvatar', String(profileForm.removeAvatar));
    if (newAvatarFile) {
      payload.append('profilePicture', newAvatarFile);
    }

    try {
      const res = await usersApi.updateOwnProfile(payload);
      const updated = res.data?.data;
      setCurrentAvatar(updated?.profilePictureUrl || '');
      if (avatarObjectUrlRef.current) {
        URL.revokeObjectURL(avatarObjectUrlRef.current);
        avatarObjectUrlRef.current = '';
      }
      setNewAvatarFile(null);
      setNewAvatarPreview('');
      await refreshCurrentUser();
      setStatusMessage({ type: 'success', text: 'Profile updated successfully.' });
    } catch (err) {
      setStatusMessage({ type: 'error', text: extractApiError(err) });
    } finally {
      setSavingProfile(false);
    }
  };

  const handleSettingsSave = async (e) => {
    e.preventDefault();
    setSavingSettings(true);
    setStatusMessage({ type: '', text: '' });

    try {
      const res = await usersApi.updateSettings({
        ...settingsForm,
        defaultPoemVisibility: Number(settingsForm.defaultPoemVisibility),
      });
      const updated = res.data?.data;
      if (updated?.preferredTheme) {
        applyThemePreference(updated.preferredTheme);
      }
      setStatusMessage({ type: 'success', text: 'Preferences saved.' });
    } catch (err) {
      setStatusMessage({ type: 'error', text: extractApiError(err) });
    } finally {
      setSavingSettings(false);
    }
  };

  const handlePasswordChange = async (e) => {
    e.preventDefault();
    setStatusMessage({ type: '', text: '' });
    if (passwordForm.newPassword !== passwordForm.confirmPassword) {
      setStatusMessage({ type: 'error', text: 'New passwords do not match.' });
      return;
    }

    setSavingPassword(true);
    try {
      const res = await authApi.changePassword(passwordForm);
      const data = res.data?.data;
      if (data?.accessToken) {
        setAccessToken(data.accessToken);
        setUser(data.user);
      }
      setPasswordForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
      setStatusMessage({ type: 'success', text: 'Password updated and session refreshed.' });
    } catch (err) {
      setStatusMessage({ type: 'error', text: extractApiError(err) });
    } finally {
      setSavingPassword(false);
    }
  };

  if (loading) {
    return <ListSkeleton count={3} />;
  }

  const toggleOptions = [
    { key: 'showReadingTime', label: 'Show estimated reading time on my poems' },
    { key: 'emailNotificationsEnabled', label: 'Enable email notifications' },
    { key: 'notifyOnAccessRequest', label: 'Notify on private poem access requests' },
    { key: 'notifyOnComment', label: 'Notify when readers comment' },
    { key: 'notifyOnFollow', label: 'Notify on new followers' },
    { key: 'notifyOnLike', label: 'Notify when readers like my writing' },
  ];

  return (
    <div className="space-y-6">
      <div>
        <h1 className="font-display text-3xl font-bold">Profile &amp; Security Settings</h1>
        <p className="text-sm text-[#5E4226] dark:text-[#C4AC86]">
          Manage your public writer identity, reading preferences, and password.
        </p>
      </div>

      {statusMessage.text && (
        <div
          className={`rounded-2xl border px-4 py-3 text-sm ${
            statusMessage.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-700 dark:border-emerald-900/60 dark:bg-emerald-950/40 dark:text-emerald-300'
              : 'border-rose-200 bg-rose-50 text-rose-700 dark:border-rose-900/60 dark:bg-rose-950/40 dark:text-rose-300'
          }`}
        >
          {statusMessage.text}
        </div>
      )}

      <form onSubmit={handleProfileSave} className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-8">
        <h2 className="font-display text-2xl font-bold">Writer Profile</h2>
        <div className="mt-5 flex flex-wrap items-center gap-4">
          <UserAvatar
            src={profileForm.removeAvatar ? '' : newAvatarPreview || currentAvatar}
            name={profileForm.fullName}
            size="xl"
          />
          <div className="flex flex-wrap gap-2">
            <label className="inline-flex cursor-pointer items-center gap-2 rounded-full border border-[#C8A569] px-4 py-2 text-xs font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621] dark:hover:bg-[#2A1E15]">
              <ImagePlus className="h-4 w-4" />
              Change Photo
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp,.jpg,.jpeg,.png,.webp"
                onChange={handleAvatarChange}
                className="hidden"
              />
            </label>
            {(currentAvatar || newAvatarPreview) && (
              <button
                type="button"
                onClick={() => {
                  if (avatarObjectUrlRef.current) {
                    URL.revokeObjectURL(avatarObjectUrlRef.current);
                    avatarObjectUrlRef.current = '';
                  }
                  setNewAvatarFile(null);
                  setNewAvatarPreview('');
                  setProfileForm((prev) => ({ ...prev, removeAvatar: true }));
                }}
                className="inline-flex items-center gap-1.5 rounded-full border border-rose-200 px-3.5 py-2 text-xs font-semibold text-rose-600 hover:bg-rose-50 dark:border-rose-900/50 dark:text-rose-400"
              >
                <Trash2 className="h-3.5 w-3.5" /> Remove
              </button>
            )}
          </div>
        </div>

        <div className="mt-6 space-y-4">
          <WriterPenInput
            id="profileFullName"
            label="Full Name"
            type="text"
            required
            value={profileForm.fullName}
            onChange={(e) => setProfileForm((prev) => ({ ...prev, fullName: e.target.value }))}
            size="sm"
          />
          <WriterPenTextarea
            id="profileBio"
            label="Short Bio"
            rows={3}
            maxLength={500}
            value={profileForm.bio}
            onChange={(e) => setProfileForm((prev) => ({ ...prev, bio: e.target.value }))}
          />
          <button
            type="submit"
            disabled={savingProfile}
            className="inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-60"
          >
            <Save className="h-4 w-4" />
            {savingProfile ? 'Saving...' : 'Save Profile'}
          </button>
        </div>
      </form>

      <form onSubmit={handleSettingsSave} className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-8">
        <h2 className="font-display text-2xl font-bold">Preferences &amp; Notifications</h2>
        <div className="mt-5 grid gap-4 sm:grid-cols-3">
          <div>
            <label className="mb-1.5 block text-sm font-medium" htmlFor="prefTheme">Theme</label>
            <select
              id="prefTheme"
              value={settingsForm.preferredTheme}
              onChange={(e) => setSettingsForm((prev) => ({ ...prev, preferredTheme: e.target.value }))}
              className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
            >
              <option value="Light">Light</option>
              <option value="Dark">Dark</option>
              <option value="System">System</option>
            </select>
          </div>
          <div>
            <label className="mb-1.5 block text-sm font-medium" htmlFor="prefLang">Primary Language</label>
            <select
              id="prefLang"
              value={settingsForm.preferredLanguage}
              onChange={(e) => setSettingsForm((prev) => ({ ...prev, preferredLanguage: e.target.value }))}
              className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
            >
              <option value="English">English</option>
              <option value="Hindi">Hindi (हिन्दी)</option>
              <option value="Gujarati">Gujarati (ગુજરાતી)</option>
            </select>
          </div>
          <div>
            <label className="mb-1.5 block text-sm font-medium" htmlFor="prefVis">Default Poem Visibility</label>
            <select
              id="prefVis"
              value={settingsForm.defaultPoemVisibility}
              onChange={(e) => setSettingsForm((prev) => ({ ...prev, defaultPoemVisibility: Number(e.target.value) }))}
              className="w-full rounded-xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 text-sm dark:border-[#4B3621] dark:bg-[#19120D]"
            >
              <option value={1}>Public</option>
              <option value={2}>Private</option>
              <option value={3}>Unlisted</option>
            </select>
          </div>
        </div>

        <div className="mt-5 grid gap-3 sm:grid-cols-2">
          {toggleOptions.map((opt) => (
            <label
              key={opt.key}
              className="flex cursor-pointer items-center gap-2.5 rounded-xl border border-[#DFCA9F] bg-[#FBF4DF] px-3.5 py-2.5 text-xs font-medium dark:border-[#4B3621] dark:bg-[#19120D]"
            >
              <input
                type="checkbox"
                checked={Boolean(settingsForm[opt.key])}
                onChange={(e) => setSettingsForm((prev) => ({ ...prev, [opt.key]: e.target.checked }))}
                className="h-4 w-4 accent-[#7C1B1B]"
              />
              <span>{opt.label}</span>
            </label>
          ))}
        </div>

        <button
          type="submit"
          disabled={savingSettings}
          className="mt-5 inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-60"
        >
          <Save className="h-4 w-4" />
          {savingSettings ? 'Saving...' : 'Save Preferences'}
        </button>
      </form>

      <form onSubmit={handlePasswordChange} className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-5 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-8">
        <h2 className="font-display text-2xl font-bold">Change Password</h2>
        <div className="mt-5 grid grid-cols-1 gap-4 sm:grid-cols-3">
          <WriterPenInput
            id="curPwd"
            label="Current Password"
            type="password"
            required
            isMaskedPassword
            value={passwordForm.currentPassword}
            onChange={(e) => setPasswordForm((prev) => ({ ...prev, currentPassword: e.target.value }))}
            size="sm"
          />
          <WriterPenInput
            id="newPwd"
            label="New Password"
            type="password"
            required
            isMaskedPassword
            value={passwordForm.newPassword}
            onChange={(e) => setPasswordForm((prev) => ({ ...prev, newPassword: e.target.value }))}
            size="sm"
          />
          <WriterPenInput
            id="confirmPwd"
            label="Confirm New Password"
            type="password"
            required
            isMaskedPassword
            value={passwordForm.confirmPassword}
            onChange={(e) => setPasswordForm((prev) => ({ ...prev, confirmPassword: e.target.value }))}
            size="sm"
          />
        </div>
        <button
          type="submit"
          disabled={savingPassword}
          className="mt-5 inline-flex items-center gap-2 rounded-full bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-white hover:bg-[#651313] disabled:opacity-60"
        >
          <KeyRound className="h-4 w-4" />
          {savingPassword ? 'Updating...' : 'Update Password'}
        </button>
      </form>
    </div>
  );
}
