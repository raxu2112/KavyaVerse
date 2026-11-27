import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

let inMemoryAccessToken = null;
let unauthorizedHandler = null;
let refreshPromise = null;

export const setAccessToken = (token) => {
  inMemoryAccessToken = token || null;
};

export const getAccessToken = () => inMemoryAccessToken;

export const registerUnauthorizedHandler = (handler) => {
  unauthorizedHandler = handler;
};

const axiosClient = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
});

const VISITOR_STORAGE_KEY = 'kavyaverse_visitor_id';
let fallbackVisitorId = null;

function getOrCreateVisitorId() {
  if (typeof window === 'undefined') return null;
  try {
    let existing = window.localStorage.getItem(VISITOR_STORAGE_KEY);
    if (!existing || !/^[A-Za-z0-9_-]{16,64}$/.test(existing)) {
      existing =
        typeof window.crypto?.randomUUID === 'function'
          ? window.crypto.randomUUID().replace(/-/g, '')
          : `${Date.now().toString(36)}${Math.random().toString(36).slice(2)}`.padEnd(20, '0').slice(0, 32);
      window.localStorage.setItem(VISITOR_STORAGE_KEY, existing);
    }
    return existing;
  } catch {
    if (!fallbackVisitorId) {
      fallbackVisitorId = `${Date.now().toString(36)}${Math.random().toString(36).slice(2)}`.padEnd(20, '0').slice(0, 32);
    }
    return fallbackVisitorId;
  }
}

axiosClient.interceptors.request.use((config) => {
  if (inMemoryAccessToken && !config.headers.Authorization) {
    config.headers.Authorization = `Bearer ${inMemoryAccessToken}`;
  }
  const visitorId = getOrCreateVisitorId();
  if (visitorId && !config.headers['X-Visitor-Id']) {
    config.headers['X-Visitor-Id'] = visitorId;
  }
  return config;
});

axiosClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    const status = error.response?.status;
    const requestUrl = originalRequest?.url || '';

    const isAuthLifecycleCall =
      requestUrl.includes('/auth/login') ||
      requestUrl.includes('/auth/register') ||
      requestUrl.includes('/auth/refresh') ||
      requestUrl.includes('/auth/logout');

    if (status === 401 && originalRequest && !originalRequest._retry && !isAuthLifecycleCall) {
      originalRequest._retry = true;

      try {
        if (!refreshPromise) {
          refreshPromise = axios
            .post(`${API_BASE_URL}/auth/refresh`, {}, { withCredentials: true })
            .then((res) => {
              const newToken = res.data?.data?.accessToken || null;
              setAccessToken(newToken);
              return newToken;
            })
            .finally(() => {
              refreshPromise = null;
            });
        }

        const refreshedToken = await refreshPromise;
        if (refreshedToken) {
          originalRequest.headers.Authorization = `Bearer ${refreshedToken}`;
          return axiosClient(originalRequest);
        }
      } catch {
        setAccessToken(null);
        if (unauthorizedHandler) {
          unauthorizedHandler();
        }
      }
    }

    return Promise.reject(error);
  }
);

export const extractApiError = (error, fallback = 'Something went wrong. Please try again.') => {
  const data = error?.response?.data;
  if (data?.errors?.length) {
    return data.errors.join(' ');
  }
  if (data?.message) {
    return data.message;
  }
  return error?.message || fallback;
};

export default axiosClient;
