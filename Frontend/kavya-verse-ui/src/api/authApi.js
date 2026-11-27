import axiosClient from './axiosClient';

export const authApi = {
  register: (formData) =>
    axiosClient.post('/auth/register', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
  login: (payload) => axiosClient.post('/auth/login', payload),
  refresh: () => axiosClient.post('/auth/refresh'),
  logout: () => axiosClient.post('/auth/logout'),
  me: () => axiosClient.get('/auth/me'),
  verifyEmail: (payload) => axiosClient.post('/auth/verify-email', payload),
  resendVerification: (payload) => axiosClient.post('/auth/resend-verification', payload),
  forgotPassword: (payload) => axiosClient.post('/auth/forgot-password', payload),
  resetPassword: (payload) => axiosClient.post('/auth/reset-password', payload),
  changePassword: (payload) => axiosClient.post('/auth/change-password', payload),
};
