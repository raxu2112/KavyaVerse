import { useEffect, useState } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom';
import { Bell, Feather, LayoutDashboard, LogOut, Menu, Moon, PenSquare, Shield, Sun, X } from 'lucide-react';
import { socialApi } from '../../api/socialApi';
import { useAuth } from '../../context/AuthContext';
import { useTheme } from '../../context/ThemeContext';
import UserAvatar from '../common/UserAvatar';

export default function Navbar() {
  const { user, isAuthenticated, isAdmin, logout } = useAuth();
  const { darkMode, toggleTheme } = useTheme();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [unreadCount, setUnreadCount] = useState(0);
  const navigate = useNavigate();
  const location = useLocation();

  useEffect(() => {
    setMobileOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    if (!mobileOpen) return;
    const onKeyDown = (e) => {
      if (e.key === 'Escape') setMobileOpen(false);
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [mobileOpen]);

  useEffect(() => {
    if (!isAuthenticated) {
      setUnreadCount(0);
      return;
    }

    let active = true;
    const fetchCount = () => {
      socialApi
        .getUnreadNotificationCount()
        .then((res) => {
          if (active) setUnreadCount(res.data?.data?.unreadCount || 0);
        })
        .catch(() => { });
    };

    fetchCount();
    const timer = setInterval(fetchCount, 30000);
    window.addEventListener('kavyaverse:notifications-changed', fetchCount);
    return () => {
      active = false;
      clearInterval(timer);
      window.removeEventListener('kavyaverse:notifications-changed', fetchCount);
    };
  }, [isAuthenticated]);

  const handleLogout = async () => {
    await logout();
    setMobileOpen(false);
    navigate('/');
  };

  const navLinkClass = ({ isActive }) =>
    `relative text-sm font-medium transition-colors whitespace-nowrap py-1 ${isActive
      ? 'text-[#7C1B1B] font-semibold dark:text-[#E8C678] after:absolute after:inset-x-0 after:-bottom-0.5 after:h-0.5 after:rounded-full after:bg-[#7C1B1B] dark:after:bg-[#E8C678]'
      : 'text-[#5E4226] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:text-[#FBF2DC]'
    }`;

  return (
    <header className="sticky top-0 z-40 border-b-2 border-[#C8A569]/75 bg-[#F4E6C5]/92 backdrop-blur-md dark:border-[#4F3920] dark:bg-[#17100B]/92">
      <div className="mx-auto flex max-w-7xl items-center justify-between gap-2 px-3 py-2.5 sm:px-6 sm:py-3">
        <Link to="/" className="group flex min-w-0 shrink-0 items-center gap-2.5 sm:gap-3">
          <div className="relative flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border-2 border-[#D4AF6A] bg-gradient-to-br from-[#7C1B1B] to-[#4E1010] text-[#FBF0D4] shadow-sm transition-transform group-hover:scale-105 sm:h-10 sm:w-10">
            <Feather className="h-4 w-4 sm:h-5 sm:w-5" />
          </div>
          <div className="min-w-0 leading-none">
            <span className="font-royal block truncate text-lg font-bold tracking-wider text-[#2A180B] dark:text-[#F4E4C1] sm:text-2xl">
              KavyaVerse
            </span>
            <span className="hidden text-[9px] font-semibold uppercase tracking-[0.26em] text-[#7C1B1B] dark:text-[#D99B38] sm:block">
              Rajdarbar Literary Sabha
            </span>
          </div>
        </Link>

        <nav className="hidden items-center gap-5 lg:flex" aria-label="Primary navigation">
          {/*<NavLink to="/explore" className={navLinkClass}>Explore Poems</NavLink>*/}
          <NavLink to="/shayari" className={navLinkClass}>Shayari</NavLink>
          <NavLink to="/thoughts" className={navLinkClass}>Thoughts &amp; Quotes</NavLink>
          {/*<NavLink to="/categories" className={navLinkClass}>Categories</NavLink>*/}
          <NavLink to="/authors" className={navLinkClass}>Authors</NavLink>
          {isAuthenticated && (
            <NavLink to="/dashboard" className={navLinkClass}>Dashboard</NavLink>
          )}
          {isAdmin && (
            <NavLink to="/admin" className={navLinkClass}>Admin</NavLink>
          )}
        </nav>

        <div className="hidden items-center gap-2.5 lg:flex">
          <button
            type="button"
            onClick={toggleTheme}
            className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-[#C8A569] bg-[#FAF0D7] text-[#5E4226] transition-colors hover:bg-[#EFE0BC] dark:border-[#4F3920] dark:bg-[#221811] dark:text-[#E8C678] dark:hover:bg-[#2D2017]"
            aria-label="Toggle theme"
          >
            {darkMode ? <Sun className="h-4 w-4 text-amber-300" /> : <Moon className="h-4 w-4 text-[#7C1B1B]" />}
          </button>

          {!isAuthenticated ? (
            <>
              <Link
                to="/login"
                className="rounded-full px-4 py-2 text-sm font-medium text-[#2A180B] transition-colors hover:bg-[#E7D4AF] dark:text-[#F2E4C6] dark:hover:bg-[#2A1E15]"
              >
                Sign In
              </Link>
              <Link
                to="/register"
                className="rounded-full border border-[#B3822B] bg-gradient-to-r from-[#7C1B1B] to-[#651313] px-4 py-2 text-sm font-semibold text-[#FCF3DE] shadow-sm transition-all hover:brightness-110"
              >
                Start Writing
              </Link>
            </>
          ) : (
            <div className="flex items-center gap-2.5">
              <Link
                to="/dashboard/notifications"
                className="relative inline-flex h-9 w-9 items-center justify-center rounded-full border border-[#C8A569] bg-[#FAF0D7] text-[#5E4226] transition-colors hover:bg-[#EFE0BC] dark:border-[#4F3920] dark:bg-[#221811] dark:text-[#E8C678]"
                aria-label="Notifications"
              >
                <Bell className="h-4 w-4" />
                {unreadCount > 0 && (
                  <span className="absolute -right-1 -top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-[#7C1B1B] px-1 text-[10px] font-bold text-[#FCF3DE]">
                    {unreadCount > 9 ? '9+' : unreadCount}
                  </span>
                )}
              </Link>
              <Link
                to="/dashboard/write"
                className="inline-flex items-center gap-1.5 rounded-full border border-[#B3822B] bg-gradient-to-r from-[#7C1B1B] to-[#651313] px-4 py-2 text-sm font-semibold text-[#FCF3DE] shadow-sm hover:brightness-110"
              >
                <PenSquare className="h-4 w-4 text-[#F1CF84]" />
                Write
              </Link>
              <Link
                to="/dashboard"
                className="flex items-center gap-2 rounded-full border border-[#C8A569] bg-[#FAF0D7] py-1 pl-1 pr-3 text-sm font-medium transition-colors hover:bg-[#EFE0BC] dark:border-[#4F3920] dark:bg-[#221811] dark:hover:bg-[#2D2017]"
              >
                <UserAvatar src={user?.profilePictureUrl} name={user?.fullName} size="sm" />
                <span className="max-w-[110px] truncate">{user?.username}</span>
              </Link>
              <button
                type="button"
                onClick={handleLogout}
                className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-[#C8A569] bg-[#FAF0D7] text-[#5E4226] transition-colors hover:bg-rose-100 hover:text-rose-700 dark:border-[#4F3920] dark:bg-[#221811] dark:text-[#C4AC86] dark:hover:bg-rose-950/30 dark:hover:text-rose-400"
                title="Logout"
                aria-label="Logout"
              >
                <LogOut className="h-4 w-4" />
              </button>
            </div>
          )}
        </div>

        <div className="flex items-center gap-2 lg:hidden">
          {isAuthenticated && (
            <Link
              to="/dashboard/notifications"
              className="relative inline-flex h-9 w-9 items-center justify-center rounded-full border border-[#C8A569] text-[#5E4226] dark:border-[#4F3920] dark:text-[#E8C678]"
              aria-label="Notifications"
            >
              <Bell className="h-4 w-4" />
              {unreadCount > 0 && (
                <span className="absolute -right-1 -top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-[#7C1B1B] px-1 text-[10px] font-bold text-[#FCF3DE]">
                  {unreadCount > 9 ? '9+' : unreadCount}
                </span>
              )}
            </Link>
          )}
          <button
            type="button"
            onClick={toggleTheme}
            className="inline-flex h-9 w-9 items-center justify-center rounded-full border border-[#C8A569] dark:border-[#4F3920]"
            aria-label="Toggle theme"
          >
            {darkMode ? <Sun className="h-4 w-4 text-amber-300" /> : <Moon className="h-4 w-4 text-[#7C1B1B]" />}
          </button>
          <button
            type="button"
            onClick={() => setMobileOpen((prev) => !prev)}
            className="inline-flex h-9 w-9 items-center justify-center rounded-lg border border-[#C8A569] dark:border-[#4F3920]"
            aria-label="Toggle navigation menu"
            aria-expanded={mobileOpen}
            aria-controls="mobile-nav-drawer"
          >
            {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
        </div>
      </div>

      {mobileOpen && (
        <div
          id="mobile-nav-drawer"
          className="border-t border-[#C8A569] bg-[#F7ECCE] px-4 py-4 shadow-md dark:border-[#4F3920] dark:bg-[#1B130E] lg:hidden"
        >
          <div className="flex flex-col gap-1.5">
            {isAuthenticated && user && (
              <Link
                to="/dashboard"
                onClick={() => setMobileOpen(false)}
                className="mb-2 flex items-center gap-3 rounded-2xl border border-[#C8A569] bg-[#FBF4DF] px-3 py-2.5 dark:border-[#4F3920] dark:bg-[#241A13]"
              >
                <UserAvatar src={user?.profilePictureUrl} name={user?.fullName} size="sm" />
                <div className="min-w-0">
                  <div className="truncate text-sm font-semibold">{user?.fullName}</div>
                  <div className="truncate text-xs text-[#7C1B1B] dark:text-[#E8C678]">@{user?.username}</div>
                </div>
              </Link>
            )}

            <Link to="/explore" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">Explore Poems</Link>
            <Link to="/shayari" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">Explore Shayari</Link>
            <Link to="/thoughts" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">Thoughts &amp; Quotes</Link>
            <Link to="/categories" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">Categories</Link>
            <Link to="/authors" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">Authors</Link>

            {isAuthenticated ? (
              <>
                <div className="my-1.5 border-t border-[#C8A569]/60 dark:border-[#4F3920]" />
                <Link to="/dashboard/write" onClick={() => setMobileOpen(false)} className="flex items-center gap-2 rounded-lg bg-[#7C1B1B]/12 px-3 py-2 text-sm font-semibold text-[#7C1B1B] dark:bg-[#D99B38]/15 dark:text-[#E8C678]">
                  <PenSquare className="h-4 w-4" /> Write New Poem
                </Link>
                <Link to="/dashboard" onClick={() => setMobileOpen(false)} className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">
                  <LayoutDashboard className="h-4 w-4" /> Dashboard
                </Link>
                <Link to="/dashboard/notifications" onClick={() => setMobileOpen(false)} className="flex items-center justify-between rounded-lg px-3 py-2 text-sm font-medium hover:bg-[#FBF4DF] dark:hover:bg-[#2A1E15]">
                  <span className="flex items-center gap-2">
                    <Bell className="h-4 w-4" /> Notifications
                  </span>
                  {unreadCount > 0 && (
                    <span className="rounded-full bg-[#7C1B1B] px-2 py-0.5 text-[11px] font-bold text-[#FCF3DE]">
                      {unreadCount}
                    </span>
                  )}
                </Link>
                {isAdmin && (
                  <Link to="/admin" onClick={() => setMobileOpen(false)} className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium text-[#7C1B1B] dark:text-[#E8C678]">
                    <Shield className="h-4 w-4" /> Admin Panel
                  </Link>
                )}
                <button
                  type="button"
                  onClick={handleLogout}
                  className="flex items-center gap-2 rounded-lg px-3 py-2 text-left text-sm font-medium text-rose-700 dark:text-rose-400"
                >
                  <LogOut className="h-4 w-4" /> Logout
                </button>
              </>
            ) : (
              <div className="flex flex-col gap-2 pt-2">
                <Link to="/login" onClick={() => setMobileOpen(false)} className="rounded-full border border-[#B3822B] py-2 text-center text-sm font-medium">
                  Sign In
                </Link>
                <Link to="/register" onClick={() => setMobileOpen(false)} className="rounded-full border border-[#B3822B] bg-[#7C1B1B] py-2 text-center text-sm font-semibold text-[#FCF3DE]">
                  Start Writing
                </Link>
              </div>
            )}
          </div>
        </div>
      )}
    </header>
  );
}
