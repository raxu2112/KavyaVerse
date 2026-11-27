import axiosClient from './axiosClient';

export const accessRequestsApi = {
  createRequest: (poemId, message) =>
    axiosClient.post('/access-requests', { poemId: Number(poemId), message: message || null }),
  getReceived: (params) => axiosClient.get('/access-requests/received', { params }),
  getSent: (params) => axiosClient.get('/access-requests/sent', { params }),
  approve: (id, decisionNote) =>
    axiosClient.put(`/access-requests/${id}/approve`, { decisionNote: decisionNote || null }),
  reject: (id, decisionNote) =>
    axiosClient.put(`/access-requests/${id}/reject`, { decisionNote: decisionNote || null }),
  revoke: (id, decisionNote) =>
    axiosClient.delete(`/access-requests/${id}/revoke`, {
      data: { decisionNote: decisionNote || null },
    }),
};
