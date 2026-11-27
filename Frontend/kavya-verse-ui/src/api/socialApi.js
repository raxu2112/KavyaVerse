import axiosClient from './axiosClient';

export const socialApi = {
  likePoem: (poemId) => axiosClient.post(`/poems/${poemId}/like`),
  unlikePoem: (poemId) => axiosClient.delete(`/poems/${poemId}/like`),
  bookmarkPoem: (poemId) => axiosClient.post(`/poems/${poemId}/bookmark`),
  removeBookmark: (poemId) => axiosClient.delete(`/poems/${poemId}/bookmark`),
  getMyBookmarks: (params) => axiosClient.get('/poems/bookmarks', { params }),

  followUser: (userId) => axiosClient.post(`/users/${userId}/follow`),
  unfollowUser: (userId) => axiosClient.delete(`/users/${userId}/follow`),

  getComments: (poemId, params, token) =>
    axiosClient.get(`/poems/${poemId}/comments`, {
      params: { ...params, ...(token ? { token } : {}) },
    }),
  addComment: (poemId, payload) => axiosClient.post(`/poems/${poemId}/comments`, payload),
  updateComment: (poemId, commentId, content) =>
    axiosClient.put(`/poems/${poemId}/comments/${commentId}`, { content }),
  deleteComment: (poemId, commentId) =>
    axiosClient.delete(`/poems/${poemId}/comments/${commentId}`),

  getNotifications: (params) => axiosClient.get('/notifications', { params }),
  getUnreadNotificationCount: () => axiosClient.get('/notifications/unread-count'),
  markNotificationRead: (id) => axiosClient.patch(`/notifications/${id}/read`),
  markAllNotificationsRead: () => axiosClient.post('/notifications/read-all'),

  submitReport: (payload) => axiosClient.post('/reports', payload),
};
