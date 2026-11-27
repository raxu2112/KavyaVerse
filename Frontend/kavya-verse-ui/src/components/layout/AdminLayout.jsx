import { useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import {
  Bell,
  BookOpen,
  Compass,
  FileText,
  Flag,
  KeyRound,
  LayoutDashboard,
  LogOut,
  Menu,
  MessageSquare,
  PenSquare,
  PenTool,
  Settings,
  Shield,
  Tag,
  User,
  Users,
  X,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';

export default function AdminLayout() {
  const { logout } = useAuth();
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const navigate = useNavigate();

  const items = [
    { to: '/admin', label: 'Dashboard', icon: LayoutDashboard, end: true },
    { to: '/admin/users', label: 'Manage Users', icon: Users },
    { to: '/admin/writers', label: 'Manage Writers', icon: PenTool },
    { to: '/admin/poems', label: 'Manage Poems', icon: BookOpen },
    { to: '/admin/write', label: 'Write / Publish Kavita', icon: PenSquare },
    { to: '/admin/categories', label: 'Manage Categories', icon: Compass },
    { to: '/admin/tags', label: 'Manage Tags', icon: Tag },
    { to: '/admin/comments', label: 'Manage Comments', icon: MessageSquare },
    { to: '/admin/reports', label: 'Manage Reports', icon: Flag },
    { to: '/admin/uploads', label: 'Manage Uploaded Files', icon: FileText },
    { to: '/admin/access-requests', label: 'Access Requests Audit', icon: KeyRound },
    { to: '/admin/notifications', label: 'Notifications', icon: Bell },
    { to: '/admin/settings', label: 'Website Settings', icon: Settings },
    { to: '/admin/profile', label: 'Admin Profile', icon: User },
  ];

  const handleLogout = async () => {
    await logout();
    navigate('/');
  };

  return (
    <div className="mx-auto flex max-w-7xl flex-col gap-5 px-4 py-6 sm:px-6 lg:flex-row lg:gap-6 lg:py-8">
      <div className="flex items-center justify-between rounded-2xl border border-[#C8A569] bg-[#F7ECCE] px-4 py-3 dark:border-[#4B3621] dark:bg-[#1E1510] lg:hidden">
        <span className="inline-flex items-center gap-2 font-display text-xl font-bold">
          <Shield className="h-5 w-5 text-[#7C1B1B] dark:text-[#D99B38]" /> Royal Council Panel
        </span>
        <button
          type="button"
          onClick={() => setSidebarOpen((prev) => !prev)}
          aria-expanded={sidebarOpen}
          aria-controls="admin-sidebar-nav"
          className="inline-flex items-center gap-1.5 rounded-lg border border-[#C8A569] px-3 py-1.5 text-xs font-semibold dark:border-[#4F3920]"
        >
          {sidebarOpen ? <X className="h-4 w-4" /> : <Menu className="h-4 w-4" />}
          {sidebarOpen ? 'Close' : 'Menu'}
        </button>
      </div>

      <aside
        id="admin-sidebar-nav"
        className={`${sidebarOpen ? 'block' : 'hidden'} w-full shrink-0 lg:block lg:w-64`}
      >
        <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE]/95 p-4 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510]/95 lg:sticky lg:top-24 lg:max-h-[calc(100vh-7rem)] lg:overflow-y-auto">
          <div className="font-royal mb-3 flex items-center gap-2 px-3 text-[11px] font-bold uppercase tracking-wider text-[#7C1B1B] dark:text-[#D99B38]">
            <Shield className="h-3.5 w-3.5" /> Council Panel
          </div>
          <nav className="space-y-1" aria-label="Admin navigation">
            {items.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  onClick={() => setSidebarOpen(false)}
                  className={({ isActive }) =>
                    `flex items-center gap-2.5 rounded-xl px-3 py-2 text-xs font-medium transition-colors ${
                      isActive
                        ? 'border border-[#B3822B] bg-[#7C1B1B] text-[#FCF3DE] shadow-sm dark:bg-[#B87D24] dark:text-[#170E07]'
                        : 'text-[#5E4226] hover:bg-[#FBF4DF] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:bg-[#2A1E15] dark:hover:text-[#F2E4C6]'
                    }`
                  }
                >
                  <Icon className="h-4 w-4 shrink-0" />
                  <span className="truncate">{item.label}</span>
                </NavLink>
              );
            })}

            <button
              type="button"
              onClick={handleLogout}
              className="mt-2 flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-left text-xs font-medium text-rose-700 transition-colors hover:bg-rose-100/70 dark:text-rose-400 dark:hover:bg-rose-950/30"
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
