import axiosClient from './axiosClient';

export const adminApi = {
  getDashboardStats: () => axiosClient.get('/admin/dashboard'),
  getUsers: (params) => axiosClient.get('/admin/users', { params }),
  updateUserStatus: (id, payload) => axiosClient.put(`/admin/users/${id}/status`, payload),
  getPoems: (params) => axiosClient.get('/admin/poems', { params }),
  toggleFeaturePoem: (id, isFeatured) =>
    axiosClient.patch(`/admin/poems/${id}/feature`, { isFeatured }),
  removePoem: (id, reason) =>
    axiosClient.delete(`/admin/poems/${id}`, { data: { reason: reason || null } }),

  getCategories: () => axiosClient.get('/admin/categories'),
  createCategory: (payload) => axiosClient.post('/admin/categories', payload),
  updateCategory: (id, payload) => axiosClient.put(`/admin/categories/${id}`, payload),
  deleteCategory: (id) => axiosClient.delete(`/admin/categories/${id}`),

  getTags: () => axiosClient.get('/admin/tags'),
  createTag: (name) => axiosClient.post('/admin/tags', { name }),
  deleteTag: (id) => axiosClient.delete(`/admin/tags/${id}`),

  getComments: (params) => axiosClient.get('/admin/comments', { params }),
  deleteComment: (id) => axiosClient.delete(`/admin/comments/${id}`),

  getReports: (params) => axiosClient.get('/admin/reports', { params }),
  resolveReport: (id, payload) => axiosClient.put(`/admin/reports/${id}/resolve`, payload),

  getUploadsAudit: (params) => axiosClient.get('/admin/uploads', { params }),
  removeUpload: (id) => axiosClient.delete(`/admin/uploads/${id}`),

  getAccessRequestsAudit: (params) => axiosClient.get('/admin/access-requests', { params }),

  getWebsiteSettings: () => axiosClient.get('/admin/settings'),
  updateWebsiteSettings: (payload) => axiosClient.put('/admin/settings', payload),
};
