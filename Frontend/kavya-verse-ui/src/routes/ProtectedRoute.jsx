import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { ShieldAlert } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

function FullScreenSpinner() {
  return (
    <div className="flex min-h-[60vh] items-center justify-center">
      <div className="h-9 w-9 animate-spin rounded-full border-4 border-[#7C1B1B]/25 border-t-[#7C1B1B] dark:border-[#D99B38]/25 dark:border-t-[#D99B38]" />
    </div>
  );
}

export function ProtectedRoute() {
  const { isAuthenticated, loading } = useAuth();
  const location = useLocation();

  if (loading) return <FullScreenSpinner />;
  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  return <Outlet />;
}

export function AdminRoute() {
  const { isAuthenticated, isAdmin, loading } = useAuth();
  const location = useLocation();

  if (loading) return <FullScreenSpinner />;
  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (!isAdmin) {
    return (
      <div className="mx-auto max-w-lg px-4 py-16 text-center">
        <div className="rounded-3xl border-2 border-[#C8A569] bg-[#F7ECCE] p-8 shadow-sm dark:border-[#5A4223] dark:bg-[#1E1510]">
          <ShieldAlert className="mx-auto h-12 w-12 text-[#7C1B1B] dark:text-[#E8C678]" />
          <h1 className="font-display mt-4 text-3xl font-bold">Royal Council Access Required</h1>
          <p className="font-poetry mt-2 text-sm text-[#5E4226] dark:text-[#C4AC86]">
            Your account does not carry administrator privileges to enter this chamber.
          </p>
        </div>
      </div>
    );
  }

  return <Outlet />;
}

export function GuestOnlyRoute() {
  const { isAuthenticated, loading } = useAuth();
  if (loading) return <FullScreenSpinner />;
  if (isAuthenticated) {
    return <Navigate to="/dashboard" replace />;
  }

  return <Outlet />;
}
