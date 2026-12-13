import type {
  ScholarshipApplication,
  ScholarshipOverview,
  ScholarshipPolicy,
  PortalOption,
} from "@/services/api";
import { request } from "@/shared/api/client";

export const scholarshipsApi = {
  candidates: (signal: AbortSignal) =>
    request<PortalOption[]>("/scholarships/candidates", { signal }),
  policies: (program: string, signal: AbortSignal) =>
    request<ScholarshipPolicy[]>(`/scholarships/programs/${program}/policies`, {
      signal,
    }),
  savePolicy: (
    payload: Omit<ScholarshipPolicy, "publicId" | "version"> & {
      programPublicId: string | null;
      code: string;
      name: string;
      description: string;
    },
  ) =>
    request<ScholarshipPolicy>("/scholarships/policies", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  scholarshipOverview: () =>
    request<ScholarshipOverview>("/scholarships/overview"),
  createScholarshipApplication: (payload: {
    studentPublicId: string;
    scholarshipProgramPublicId: string;
    academicTermPublicId: string;
    notes?: string;
    isRenewal?: boolean;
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
