import type {
  GraduationEvaluation,
  GraduationOverview,
  GraduationStudent,
  NstpRecord,
} from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const graduationApi = {
  graduationOverview: () => request<GraduationOverview>("/graduation/overview"),
  upsertNstp: (
    studentPublicId: string,
    payload: {
      component: string;
      units: number;
      status: string;
      notes?: string;
    },
  ) =>
    request<NstpRecord>(`/graduation/students/${studentPublicId}/nstp`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  evaluateGraduation: (studentPublicId: string) =>
    request<GraduationEvaluation>(
      `/graduation/students/${studentPublicId}/evaluate`,
      { method: "POST" },
    ),
  requestGraduationApproval: (studentPublicId: string, notes?: string) =>
    request<GraduationStudent["approval"]>(
      `/graduation/students/${studentPublicId}/approval`,
      { method: "POST", body: JSON.stringify({ notes }) },
    ),
  decideGraduationApproval: (
    publicId: string,
    payload: { decision: "Approved" | "Rejected"; reason?: string },
  ) =>
    request<NonNullable<GraduationStudent["approval"]>>(
      `/graduation/approvals/${publicId}/decision`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
};
