import type {
  ScholarshipApplication,
  ScholarshipOverview,
} from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const scholarshipsApi = {
  scholarshipOverview: () =>
    request<ScholarshipOverview>("/scholarships/overview"),
  createScholarshipApplication: (payload: {
    studentPublicId: string;
    scholarshipProgramPublicId: string;
    academicTermPublicId: string;
    notes?: string;
  }) =>
    request<ScholarshipApplication>("/scholarships/applications", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  decideScholarshipApplication: (
    publicId: string,
    payload: {
      decision: "Approved" | "Rejected";
      awardAmount?: number;
      reason?: string;
    },
  ) =>
    request<ScholarshipApplication>(
      `/scholarships/applications/${publicId}/decision`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  allocateScholarship: (
    publicId: string,
    payload: {
      amount: number;
      allocationType: "Tuition" | "Stipend";
      reference: string;
      idempotencyKey: string;
    },
  ) =>
    request<ScholarshipApplication>(
      `/scholarships/applications/${publicId}/allocations`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
};
