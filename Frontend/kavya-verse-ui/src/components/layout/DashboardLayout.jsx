import { useState } from 'react';
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  Bell,
  BookOpen,
  Bookmark,
  ExternalLink,
  FileUp,
  LayoutDashboard,
  Lock,
  LogOut,
  Menu,
  PenSquare,
  Settings,
  User,
  X,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';

export default function DashboardLayout() {
  const { user, logout } = useAuth();
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const navigate = useNavigate();

  const items = [
    { to: '/dashboard', label: 'Overview', icon: LayoutDashboard, end: true },
    { to: '/dashboard/poems', label: 'My Poems', icon: BookOpen },
    { to: '/dashboard/write', label: 'Write New Poem', icon: PenSquare },
    { to: '/dashboard/uploads', label: 'My Uploads', icon: FileUp },
    { to: '/dashboard/access-requests', label: 'Access Requests', icon: Lock },
    { to: '/dashboard/favorites', label: 'Favorites', icon: Bookmark },
    { to: '/dashboard/notifications', label: 'Notifications', icon: Bell },
    { to: '/dashboard/profile', label: 'My Profile', icon: User },
    { to: '/dashboard/settings', label: 'Settings', icon: Settings },
  ];

  const handleLogout = async () => {
    await logout();
    navigate('/');
  };

  return (
    <div className="mx-auto flex max-w-7xl flex-col gap-5 px-4 py-6 sm:px-6 lg:flex-row lg:gap-6 lg:py-8">
      <div className="flex items-center justify-between rounded-2xl border border-[#C8A569] bg-[#F7ECCE] px-4 py-3 dark:border-[#4B3621] dark:bg-[#1E1510] lg:hidden">
        <span className="font-display text-xl font-bold">Writer Chamber</span>
        <button
          type="button"
          onClick={() => setSidebarOpen((prev) => !prev)}
          aria-expanded={sidebarOpen}
          aria-controls="writer-sidebar-nav"
          className="inline-flex items-center gap-1.5 rounded-lg border border-[#C8A569] px-3 py-1.5 text-xs font-semibold dark:border-[#4F3920]"
        >
          {sidebarOpen ? <X className="h-4 w-4" /> : <Menu className="h-4 w-4" />}
          {sidebarOpen ? 'Close' : 'Menu'}
        </button>
      </div>

      <aside
        id="writer-sidebar-nav"
        className={`${sidebarOpen ? 'block' : 'hidden'} w-full shrink-0 lg:block lg:w-64`}
      >
        <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE]/95 p-4 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510]/95 lg:sticky lg:top-24 lg:max-h-[calc(100vh-7rem)] lg:overflow-y-auto">
          <div className="font-royal mb-3 px-3 text-[11px] font-bold uppercase tracking-wider text-[#7C1B1B] dark:text-[#D99B38]">
            Writer Chamber
          </div>
          <nav className="space-y-1" aria-label="Writer dashboard navigation">
            {items.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  onClick={() => setSidebarOpen(false)}
                  className={({ isActive }) =>
                    `flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-medium transition-colors ${
                      isActive
                        ? 'border border-[#B3822B] bg-[#7C1B1B] text-[#FCF3DE] shadow-sm dark:bg-[#B87D24] dark:text-[#170E07]'
                        : 'text-[#5E4226] hover:bg-[#FBF4DF] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:bg-[#2A1E15] dark:hover:text-[#F2E4C6]'
                    }`
                  }
                >
                  <Icon className="h-4 w-4 shrink-0" />
                  <span>{item.label}</span>
                </NavLink>
              );
            })}

            {user?.username && (
              <Link
                to={`/writers/${user.username}`}
                onClick={() => setSidebarOpen(false)}
                className="flex items-center justify-between rounded-xl px-3.5 py-2.5 text-xs font-semibold text-[#7C1B1B] transition-colors hover:bg-[#FBF4DF] dark:text-[#E8C678] dark:hover:bg-[#2A1E15]"
              >
                <span>View Public Profile</span>
                <ExternalLink className="h-3.5 w-3.5" />
              </Link>
            )}

            <button
              type="button"
              onClick={handleLogout}
              className="mt-2 flex w-full items-center gap-3 rounded-xl px-3.5 py-2.5 text-left text-sm font-medium text-rose-700 transition-colors hover:bg-rose-100/70 dark:text-rose-400 dark:hover:bg-rose-950/30"
            >
              <LogOut className="h-4 w-4 shrink-0" />
              <span>Logout</span>
            </button>
          </nav>
        </div>
      </aside>

      <div className="min-w-0 flex-1">
        <Outlet />
      </div>
    </div>
  );
}
