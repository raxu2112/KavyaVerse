import axiosClient from './axiosClient';

export const usersApi = {
  getOwnProfile: () => axiosClient.get('/users/profile'),
  updateOwnProfile: (formData) => axiosClient.put('/users/profile', formData),
  updateSettings: (payload) => axiosClient.put('/users/settings', payload),
  getPublicProfile: (username) => axiosClient.get(`/users/${encodeURIComponent(username)}`),
};

export const adminApi = {
  getDashboardStats: () => axiosClient.get('/admin/dashboard'),
};
