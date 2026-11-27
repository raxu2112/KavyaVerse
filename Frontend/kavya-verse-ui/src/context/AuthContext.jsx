import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { authApi } from '../api/authApi';
import { registerUnauthorizedHandler, setAccessToken } from '../api/axiosClient';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);

  const clearSession = useCallback(() => {
    setAccessToken(null);
    setUser(null);
  }, []);

  useEffect(() => {
    registerUnauthorizedHandler(clearSession);
  }, [clearSession]);

  // Restore session silently via HttpOnly refresh cookie on initial app mount.
  useEffect(() => {
    let active = true;
    authApi
      .refresh()
      .then((res) => {
        if (!active) return;
        const data = res.data?.data;
        if (data?.accessToken) {
          setAccessToken(data.accessToken);
          setUser(data.user);
        }
      })
      .catch(() => {
        if (active) clearSession();
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [clearSession]);

  const login = async (credentials) => {
    const res = await authApi.login(credentials);
    const data = res.data?.data;
    setAccessToken(data?.accessToken);
    setUser(data?.user ?? null);
    return res.data;
  };

  const register = async (formData) => {
    const res = await authApi.register(formData);
    const data = res.data?.data;
    if (data?.accessToken) {
      setAccessToken(data.accessToken);
      setUser(data.user);
    }
    return res.data;
  };

  const logout = async () => {
    try {
      await authApi.logout();
    } finally {
      clearSession();
    }
  };

  const refreshCurrentUser = async () => {
    const res = await authApi.me();
    setUser(res.data?.data ?? null);
    return res.data?.data;
  };

  const isAuthenticated = Boolean(user);
  const isAdmin = Boolean(user?.roles?.includes('Admin'));

  return (
    <AuthContext.Provider
      value={{
        user,
        setUser,
        loading,
        isAuthenticated,
        isAdmin,
        login,
        register,
        logout,
        refreshCurrentUser,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
};
