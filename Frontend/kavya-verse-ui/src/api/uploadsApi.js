import axiosClient from './axiosClient';

export const uploadsApi = {
  uploadFile: (file, poemId, onUploadProgress) => {
    const formData = new FormData();
    formData.append('file', file);
    if (poemId) {
      formData.append('poemId', String(poemId));
    }

    return axiosClient.post('/uploads', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
      onUploadProgress: (progressEvent) => {
        if (onUploadProgress && progressEvent.total) {
          const percent = Math.round((progressEvent.loaded * 100) / progressEvent.total);
          onUploadProgress(percent);
        }
      },
    });
  },
  getMyUploads: (params) => axiosClient.get('/uploads/mine', { params }),
  attachToPoem: (fileId, poemId) =>
    axiosClient.patch(`/uploads/${fileId}/poem`, { poemId: poemId ? Number(poemId) : null }),
  deleteUpload: (fileId) => axiosClient.delete(`/uploads/${fileId}`),
  fetchTextPreview: (fileId, token) =>
    axiosClient.get(`/uploads/${fileId}/preview`, {
      params: token ? { token } : undefined,
    }),
  fetchBlobPreview: (fileId, token) =>
    axiosClient.get(`/uploads/${fileId}/preview`, {
      params: token ? { token } : undefined,
      responseType: 'blob',
    }),
  downloadAuthorized: async (fileId, originalFileName, token) => {
    const res = await axiosClient.get(`/uploads/${fileId}/download`, {
      params: token ? { token } : undefined,
      responseType: 'blob',
    });

    const blobUrl = URL.createObjectURL(res.data);
    const link = document.createElement('a');
    link.href = blobUrl;
    link.download = originalFileName || 'document';
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(blobUrl), 1000);
  },
};
