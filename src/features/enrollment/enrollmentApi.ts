import type {
  Enrollment,
  EnrollmentOptions,
  EnrollmentValidation,
} from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const enrollmentApi = {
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
