import axiosClient from './axiosClient';

export const poemsApi = {
  getHomeFeed: () => axiosClient.get('/poems/home'),
  getPublicPoems: (params) => axiosClient.get('/poems', { params }),
  getPoemById: (id, token) =>
    axiosClient.get(`/poems/${id}`, { params: token ? { token } : undefined }),
  getPoemBySlug: (slug, token) =>
    axiosClient.get(`/poems/slug/${encodeURIComponent(slug)}`, {
      params: token ? { token } : undefined,
    }),
  getMyPoems: (params) => axiosClient.get('/poems/mine', { params }),
  getWriterDashboard: () => axiosClient.get('/dashboard/writer'),
  createPoem: (payload) => axiosClient.post('/poems', payload),
  updatePoem: (id, payload) => axiosClient.put(`/poems/${id}`, payload),
  updateVisibility: (id, visibility) =>
    axiosClient.patch(`/poems/${id}/visibility`, { visibility }),
  publishPoem: (id) => axiosClient.post(`/poems/${id}/publish`),
  unpublishPoem: (id) => axiosClient.post(`/poems/${id}/unpublish`),
  archivePoem: (id) => axiosClient.post(`/poems/${id}/archive`),
  deletePoem: (id) => axiosClient.delete(`/poems/${id}`),
  uploadCoverImage: (id, file) => {
    const formData = new FormData();
    formData.append('coverImage', file);
    return axiosClient.post(`/poems/${id}/cover`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
  },
  getCategories: () => axiosClient.get('/categories'),
  getPopularTags: (limit = 30) => axiosClient.get('/categories/tags', { params: { limit } }),
  getWriters: (params) => axiosClient.get('/users/writers', { params }),
  getWriterPublicPoems: (username, params) =>
    axiosClient.get(`/users/${encodeURIComponent(username)}/poems`, { params }),
  submitContact: (payload) => axiosClient.post('/contact', payload),
};
