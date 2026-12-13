import type { Admission, AdmissionDetail } from "@/services/api";
import { request, requestBlob } from "@/shared/api/client";

export const admissionsApi = {
  admissions: () =>
    request<{ items: Admission[]; total: number }>("/admissions?pageSize=25"),
  admission: (publicId: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}`),
  verifyAdmissionRequirement: (publicId: string, requirementPublicId: string) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/requirements/${requirementPublicId}/verify`,
      { method: "POST" },
    ),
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
