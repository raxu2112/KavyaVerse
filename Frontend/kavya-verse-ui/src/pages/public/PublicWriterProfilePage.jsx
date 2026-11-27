import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Calendar, Feather, UserCheck, UserPlus } from 'lucide-react';
import { extractApiError } from '../../api/axiosClient';
import { poemsApi } from '../../api/poemsApi';
import { socialApi } from '../../api/socialApi';
import { usersApi } from '../../api/usersApi';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton, PoemDetailSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';
import PoemCard from '../../components/poems/PoemCard';
import { useAuth } from '../../context/AuthContext';

export default function PublicWriterProfilePage() {
  const { username } = useParams();
  const { isAuthenticated, user } = useAuth();

  const [profile, setProfile] = useState(null);
  const [poems, setPoems] = useState([]);
  const [activeTab, setActiveTab] = useState('all');
  const [followBusy, setFollowBusy] = useState(false);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [poemsLoading, setPoemsLoading] = useState(true);

  useEffect(() => {
    setLoading(true);
    setError('');
    usersApi
      .getPublicProfile(username)
      .then((res) => setProfile(res.data?.data ?? null))
      .catch((err) => setError(extractApiError(err, 'Writer not found.')))
      .finally(() => setLoading(false));
  }, [username]);

  useEffect(() => {
    if (!username) return;
    setPoemsLoading(true);
    poemsApi
      .getWriterPublicPoems(username, { page: 1, pageSize: 12, filter: activeTab === 'all' ? undefined : activeTab })
      .then((res) => setPoems(res.data?.data?.items || []))
      .catch(() => setPoems([]))
      .finally(() => setPoemsLoading(false));
  }, [username, activeTab]);

  const handleToggleFollow = async () => {
    if (!profile || followBusy) return;
    setFollowBusy(true);
    try {
      const res = profile.isFollowedByCurrentUser
        ? await socialApi.unfollowUser(profile.id)
        : await socialApi.followUser(profile.id);
      const data = res.data?.data;
      if (data) {
        setProfile((prev) =>
          prev
            ? {
              ...prev,
              isFollowedByCurrentUser: data.isFollowing,
              followersCount: data.followersCount,
            }
            : prev
        );
      }
    } catch (err) {
      setError(extractApiError(err));
    } finally {
      setFollowBusy(false);
    }
  };

  if (loading) return <PoemDetailSkeleton />;

  if (error || !profile) {
    return (
      <div className="mx-auto max-w-lg px-4 py-14 sm:py-16">
        <EmptyState
          title="Writer Not Found"
          description={error || 'This writer profile does not exist.'}
          actionLabel="Browse Authors"
          actionTo="/authors"
        />
      </div>
    );
  }

  const isOwnProfile = user?.id === profile.id;

  return (
    <div className="mx-auto max-w-6xl space-y-8 px-4 py-8 sm:px-6 sm:py-10">
      <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-6 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-10">
        <div className="flex flex-col items-start justify-between gap-6 sm:flex-row sm:items-center">
          <div className="flex flex-col items-start gap-5 sm:flex-row sm:items-center sm:gap-6">
            <UserAvatar src={profile.profilePictureUrl} name={profile.fullName} size="xl" />
            <div className="min-w-0">
              <h1 className="font-display text-3xl font-bold sm:text-4xl">{profile.fullName}</h1>
              <p className="text-sm font-medium text-[#7C1B1B] dark:text-[#E8C678]">@{profile.username}</p>
              {profile.bio && (
                <p className="font-poetry mt-3 max-w-2xl text-base text-[#5E4226] dark:text-[#C4AC86]">{profile.bio}</p>
              )}
              <div className="mt-4 flex flex-wrap items-center gap-x-5 gap-y-2 text-xs text-[#6D4F30] dark:text-[#B89D74]">
                <span className="inline-flex items-center gap-1.5">
                  <Calendar className="h-3.5 w-3.5" />
                  Joined {new Date(profile.joinedAt).toLocaleDateString()}
                </span>
                <span><strong>{profile.totalPublicPoems}</strong> Public Poems</span>
                <span><strong>{profile.followersCount}</strong> Followers</span>
                <span><strong>{profile.followingCount}</strong> Following</span>
              </div>
            </div>
          </div>

          {!isOwnProfile && (
            <div className="shrink-0">
              {isAuthenticated ? (
                <button
                  type="button"
                  disabled={followBusy}
                  onClick={handleToggleFollow}
                  className={`inline-flex items-center gap-2 rounded-full px-5 py-2.5 text-sm font-semibold transition-colors ${profile.isFollowedByCurrentUser
                    ? 'border border-[#C8A569] bg-[#FBF4DF] text-[#2A180B] dark:border-[#4B3621] dark:bg-[#19120D] dark:text-white'
                    : 'bg-[#7C1B1B] text-white hover:bg-[#651313]'
                    }`}
                >
                  {profile.isFollowedByCurrentUser ? (
                    <>
                      <UserCheck className="h-4 w-4 text-emerald-600" /> Following
                    </>
                  ) : (
                    <>
                      <UserPlus className="h-4 w-4" /> Follow
                    </>
                  )}
                </button>
              ) : (
                <Link
                  to="/login"
                  className="inline-flex items-center gap-2 rounded-full border border-[#C8A569] px-5 py-2.5 text-sm font-semibold hover:bg-[#FBF4DF] dark:border-[#4B3621]"
                >
                  <UserPlus className="h-4 w-4" /> Sign in to Follow
                </Link>
              )}
            </div>
          )}
        </div>
      </div>

      <div>
        <div className="mb-6 flex flex-wrap gap-2">
          {[
            { id: 'all', label: 'Published Poems' },
            { id: 'thoughts', label: 'Public Thoughts' },
            { id: 'popular', label: 'Popular Writing' },
          ].map((tab) => (
            <button
              key={tab.id}
              type="button"
              onClick={() => setActiveTab(tab.id)}
              className={`rounded-full px-4 py-2 text-xs font-semibold transition-colors ${activeTab === tab.id
                ? 'bg-[#7C1B1B] text-white'
                : 'border border-[#C8A569] bg-[#F7ECCE] text-[#5E4226] hover:border-[#7C1B1B] dark:border-[#4B3621] dark:bg-[#1E1510] dark:text-[#C4AC86]'
                }`}
            >
              {tab.label}
            </button>
          ))}
        </div>

        {poemsLoading ? (
          <CardGridSkeleton count={3} />
        ) : poems.length === 0 ? (
          <EmptyState
            icon={Feather}
            title="Nothing Published Here Yet"
            description="This writer has no public works in this category."
          />
        ) : (
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
            {poems.map((poem) => (
              <PoemCard key={poem.id} poem={poem} />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
