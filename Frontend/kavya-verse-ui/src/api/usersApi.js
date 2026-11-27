import axiosClient from './axiosClient';

export const usersApi = {
  getOwnProfile: () => axiosClient.get('/users/profile'),
  updateOwnProfile: (formData) =>
    axiosClient.put('/users/profile', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
  updateSettings: (payload) => axiosClient.put('/users/settings', payload),
  getPublicProfile: (username) => axiosClient.get(`/users/${encodeURIComponent(username)}`),
};

export const adminApi = {
  getDashboardStats: () => axiosClient.get('/admin/dashboard'),
};
