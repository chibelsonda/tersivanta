import type {
  Admission,
  AdmissionDetail,
  AdmissionQuota,
  AdmissionRequirementSettings,
  AdmissionSettings,
} from "@/services/api";
import { request, requestBlob } from "@/shared/api/client";

export const admissionsApi = {
  admissions: (page: number, signal: AbortSignal) =>
    request<{ items: Admission[]; total: number }>(
      `/admissions?page=${page}&pageSize=25`,
      { signal },
    ),
  admission: (publicId: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}`),
  settings: (term: string, signal: AbortSignal) =>
    request<AdmissionSettings>(
      `/admissions/settings${term ? `?termPublicId=${encodeURIComponent(term)}` : ""}`,
      { signal },
    ),
  saveRequirement: (
    payload: Omit<AdmissionRequirementSettings, "publicId"> & {
      publicId?: string;
    },
  ) =>
    request<AdmissionRequirementSettings>("/admissions/settings/requirements", {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  saveQuota: (payload: Omit<AdmissionQuota, "accepted">) =>
    request<AdmissionQuota>("/admissions/settings/quotas", {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  verifyAdmissionRequirement: (
    publicId: string,
    requirementPublicId: string,
    note?: string,
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/requirements/${requirementPublicId}/verify`,
      { method: "POST", body: JSON.stringify({ note }) },
    ),
  recommendAcceptance: (publicId: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}/recommendation`, {
      method: "POST",
    }),
  decideAdmission: (publicId: string, decision: string, reason?: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}/decision`, {
      method: "POST",
      body: JSON.stringify({ decision, reason }),
    }),
  uploadDocument: (publicId: string, documentType: string, file: File) => {
    const body = new FormData();
    body.set("file", file);
    body.set("documentType", documentType);
    return request(`/admissions/${publicId}/files`, { method: "POST", body });
  },
  downloadDocument: (publicId: string, fileId: string) =>
    requestBlob(`/admissions/${publicId}/files/${fileId}`),
  updateAdmissionDocument: (
    publicId: string,
    documentPublicId: string,
    payload: { status: string; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/documents/${documentPublicId}/status`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  scheduleAdmissionExam: (
    publicId: string,
    payload: { examType: string; scheduledAtUtc: string },
  ) =>
    request<AdmissionDetail>(`/admissions/${publicId}/exams`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  recordAdmissionExamResult: (
    publicId: string,
    examPublicId: string,
    payload: { status: string; score?: number; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/exams/${examPublicId}/result`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  scheduleAdmissionInterview: (
    publicId: string,
    payload: { interviewer: string; scheduledAtUtc: string },
  ) =>
    request<AdmissionDetail>(`/admissions/${publicId}/interviews`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  recordAdmissionInterviewResult: (
    publicId: string,
    interviewPublicId: string,
    payload: { status: string; rating?: number; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/interviews/${interviewPublicId}/result`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
};
