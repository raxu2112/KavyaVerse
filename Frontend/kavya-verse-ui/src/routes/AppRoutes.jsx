import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { CardGridSkeleton } from '../components/common/LoadingSkeleton';
import MainLayout from '../components/layout/MainLayout';
import HomePage from '../pages/public/HomePage';
import { AdminRoute, GuestOnlyRoute, ProtectedRoute } from './ProtectedRoute';

const DashboardLayout = lazy(() => import('../components/layout/DashboardLayout'));
const AdminLayout = lazy(() => import('../components/layout/AdminLayout'));

const ExplorePoemsPage = lazy(() => import('../pages/public/ExplorePoemsPage'));
const CategoriesPage = lazy(() => import('../pages/public/CategoriesPage'));
const AuthorsPage = lazy(() => import('../pages/public/AuthorsPage'));
const PublicWriterProfilePage = lazy(() => import('../pages/public/PublicWriterProfilePage'));
const PoemDetailsPage = lazy(() => import('../pages/public/PoemDetailsPage'));
const AboutPage = lazy(() => import('../pages/public/AboutPage'));
const ContactPage = lazy(() => import('../pages/public/ContactPage'));
const PrivacyPolicyPage = lazy(() => import('../pages/public/PrivacyPolicyPage'));
const TermsPage = lazy(() => import('../pages/public/TermsPage'));

const LoginPage = lazy(() => import('../pages/auth/LoginPage'));
const RegisterPage = lazy(() => import('../pages/auth/RegisterPage'));
const ForgotPasswordPage = lazy(() => import('../pages/auth/ForgotPasswordPage'));
const ResetPasswordPage = lazy(() => import('../pages/auth/ResetPasswordPage'));
const VerifyEmailPage = lazy(() => import('../pages/auth/VerifyEmailPage'));

const DashboardOverviewPage = lazy(() => import('../pages/dashboard/DashboardOverviewPage'));
const MyPoemsPage = lazy(() => import('../pages/dashboard/MyPoemsPage'));
const WritePoemPage = lazy(() => import('../pages/dashboard/WritePoemPage'));
const MyUploadsPage = lazy(() => import('../pages/dashboard/MyUploadsPage'));
const AccessRequestsPage = lazy(() => import('../pages/dashboard/AccessRequestsPage'));
const FavoritesPage = lazy(() => import('../pages/dashboard/FavoritesPage'));
const NotificationsPage = lazy(() => import('../pages/dashboard/NotificationsPage'));
const ProfileSettingsPage = lazy(() => import('../pages/dashboard/ProfileSettingsPage'));

const AdminDashboardPage = lazy(() => import('../pages/admin/AdminDashboardPage'));
const AdminUsersPage = lazy(() => import('../pages/admin/AdminUsersPage'));
const AdminPoemsPage = lazy(() => import('../pages/admin/AdminPoemsPage'));
const AdminCategoriesPage = lazy(() =>
  import('../pages/admin/AdminTaxonomyPages').then((m) => ({ default: m.AdminCategoriesPage }))
);
const AdminTagsPage = lazy(() =>
  import('../pages/admin/AdminTaxonomyPages').then((m) => ({ default: m.AdminTagsPage }))
);
const AdminCommentsPage = lazy(() =>
  import('../pages/admin/AdminModerationPages').then((m) => ({ default: m.AdminCommentsPage }))
);
const AdminReportsPage = lazy(() =>
  import('../pages/admin/AdminModerationPages').then((m) => ({ default: m.AdminReportsPage }))
);
const AdminUploadsAuditPage = lazy(() =>
  import('../pages/admin/AdminModerationPages').then((m) => ({ default: m.AdminUploadsAuditPage }))
);
const AdminAccessAuditPage = lazy(() =>
  import('../pages/admin/AdminModerationPages').then((m) => ({ default: m.AdminAccessAuditPage }))
);
const AdminSettingsPage = lazy(() =>
  import('../pages/admin/AdminModerationPages').then((m) => ({ default: m.AdminSettingsPage }))
);

function RouteFallback() {
  return (
    <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6">
      <CardGridSkeleton count={3} />
    </div>
  );
}

export default function AppRoutes() {
  return (
    <Suspense fallback={<RouteFallback />}>
      <Routes>
        <Route element={<MainLayout />}>
          <Route path="/" element={<HomePage />} />
          <Route path="/explore" element={<ExplorePoemsPage />} />
          <Route
            path="/poems"
            element={
              <ExplorePoemsPage
                defaultContentType="1"
                pageTitle="Explore Poems (Kavita)"
                pageSubtitle="Read curated verses and classical or modern kavita."
              />
            }
          />
          <Route
            path="/shayari"
            element={
              <ExplorePoemsPage
                defaultContentType="2"
                pageTitle="Explore Shayari"
                pageSubtitle="Couplets, ghazals, and heartfelt shayari from our writers."
              />
            }
          />
          <Route
            path="/thoughts"
            element={
              <ExplorePoemsPage
                defaultContentType="3"
                pageTitle="Thoughts & Reflections"
                pageSubtitle="Personal musings, mindful essays, and daily reflections."
              />
            }
          />
          <Route path="/categories" element={<CategoriesPage />} />
          <Route path="/authors" element={<AuthorsPage />} />
          <Route path="/writers/:username" element={<PublicWriterProfilePage />} />
          <Route path="/poems/:idOrSlug" element={<PoemDetailsPage />} />
          <Route path="/about" element={<AboutPage />} />
          <Route path="/contact" element={<ContactPage />} />
          <Route path="/privacy-policy" element={<PrivacyPolicyPage />} />
          <Route path="/terms" element={<TermsPage />} />
          <Route path="/verify-email" element={<VerifyEmailPage />} />

          <Route element={<GuestOnlyRoute />}>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />
            <Route path="/reset-password" element={<ResetPasswordPage />} />
          </Route>

          <Route element={<ProtectedRoute />}>
            <Route path="/dashboard" element={<DashboardLayout />}>
              <Route index element={<DashboardOverviewPage />} />
              <Route path="poems" element={<MyPoemsPage />} />
              <Route path="write" element={<WritePoemPage />} />
              <Route path="poems/:id/edit" element={<WritePoemPage />} />
              <Route path="uploads" element={<MyUploadsPage />} />
              <Route path="access-requests" element={<AccessRequestsPage />} />
              <Route path="favorites" element={<FavoritesPage />} />
              <Route path="notifications" element={<NotificationsPage />} />
              <Route path="profile" element={<ProfileSettingsPage />} />
              <Route path="settings" element={<ProfileSettingsPage />} />
            </Route>
          </Route>

          <Route element={<AdminRoute />}>
            <Route path="/admin" element={<AdminLayout />}>
              <Route index element={<AdminDashboardPage />} />
              <Route path="users" element={<AdminUsersPage />} />
              <Route path="writers" element={<AdminUsersPage writersOnly />} />
              <Route path="poems" element={<AdminPoemsPage />} />
              <Route path="write" element={<WritePoemPage />} />
              <Route path="poems/:id/edit" element={<WritePoemPage />} />
              <Route path="categories" element={<AdminCategoriesPage />} />
              <Route path="tags" element={<AdminTagsPage />} />
              <Route path="comments" element={<AdminCommentsPage />} />
              <Route path="reports" element={<AdminReportsPage />} />
              <Route path="uploads" element={<AdminUploadsAuditPage />} />
              <Route path="access-requests" element={<AdminAccessAuditPage />} />
              <Route path="notifications" element={<NotificationsPage />} />
              <Route path="settings" element={<AdminSettingsPage />} />
              <Route path="profile" element={<ProfileSettingsPage />} />
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </Suspense>
  );
}
