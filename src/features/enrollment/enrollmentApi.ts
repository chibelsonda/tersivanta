import type {
  Enrollment,
  EnrollmentOptions,
  EnrollmentReview,
  EnrollmentValidation,
  EnrollmentWaitlist,
  EnrollmentAmendment,
} from "@/services/api";
import { request } from "@/shared/api/client";

export const enrollmentApi = {
  review: (page: number, signal: AbortSignal) =>
    request<{ items: EnrollmentReview[]; total: number }>(
      `/enrollments/review?page=${page}&pageSize=10`,
      { signal },
    ),
  waitlist: (id: string, signal: AbortSignal) =>
    request<EnrollmentWaitlist[]>(`/enrollments/${id}/waitlist`, { signal }),
  setWaitlist: (id: string, offering: string, join: boolean) =>
    request<EnrollmentWaitlist[]>(`/enrollments/${id}/waitlist/${offering}`, {
      method: join ? "PUT" : "DELETE",
    }),
  amendments: (id: string, signal: AbortSignal) =>
    request<EnrollmentAmendment[]>(`/enrollments/${id}/amendments`, { signal }),
  amend: (id: string, offeringPublicIds: string[], reason: string) =>
    request<Enrollment>(`/enrollments/${id}/amendments`, {
      method: "POST",
      body: JSON.stringify({ offeringPublicIds, reason }),
    }),
  get: (id: string, signal?: AbortSignal) =>
    request<Enrollment>(`/enrollments/${id}`, { signal }),
  cancel: (id: string) =>
    request<Enrollment>(`/enrollments/${id}/cancel`, { method: "POST" }),
  quote: (id: string, offeringPublicIds: string[], signal: AbortSignal) =>
    request<EnrollmentValidation["estimate"]>(
      `/enrollments/${id}/assessment-preview`,
      { method: "POST", body: JSON.stringify({ offeringPublicIds }), signal },
    ),
  enrollmentOptions: () => request<EnrollmentOptions>("/enrollments/options"),
  createEnrollment: (studentPublicId: string, academicTermPublicId: string) =>
    request<Enrollment>("/enrollments", {
      method: "POST",
      body: JSON.stringify({ studentPublicId, academicTermPublicId }),
    }),
  addEnrollmentItem: (enrollmentPublicId: string, offeringPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/items`, {
      method: "POST",
      body: JSON.stringify({ offeringPublicId }),
    }),
  removeEnrollmentItem: (enrollmentPublicId: string, itemPublicId: string) =>
    request<Enrollment>(
      `/enrollments/${enrollmentPublicId}/items/${itemPublicId}`,
      { method: "DELETE" },
    ),
  validateEnrollment: (enrollmentPublicId: string) =>
    request<EnrollmentValidation>(
      `/enrollments/${enrollmentPublicId}/validate`,
      { method: "POST" },
    ),
  submitEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/submit`, {
      method: "POST",
    }),
  approveEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/approve`, {
      method: "POST",
    }),
  confirmEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/confirm`, {
      method: "POST",
    }),
};
