import type { GradeCorrection, GradingOverview } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const facultyApi = {
  gradingOverview: () => request<GradingOverview>("/faculty/grading/overview"),
  assignFaculty: (offeringPublicId: string, facultyPublicId: string) =>
    request<GradingOverview>(
      `/faculty/offerings/${offeringPublicId}/assignment`,
      { method: "POST", body: JSON.stringify({ facultyPublicId }) },
    ),
  saveGrade: (
    offeringPublicId: string,
    studentPublicId: string,
    payload: { grade: number; remarks?: string },
  ) =>
    request<{
      publicId: string;
      studentPublicId: string;
      grade: number;
      status: string;
      remarks: string;
    }>(
      `/faculty/offerings/${offeringPublicId}/students/${studentPublicId}/grade`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  submitGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/submit`,
      { method: "POST" },
    ),
  approveGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/approve`,
      { method: "POST" },
    ),
  publishGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/publish`,
      { method: "POST" },
    ),
  createGradeCorrection: (
    offeringPublicId: string,
    studentPublicId: string,
    payload: {
      proposedGrade: number;
      proposedRemarks?: string;
      reason: string;
    },
  ) =>
    request<GradeCorrection>(
      `/faculty/offerings/${offeringPublicId}/students/${studentPublicId}/grade-corrections`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  decideGradeCorrection: (
    publicId: string,
    payload: { decision: "Approved" | "Rejected"; reason?: string },
  ) =>
    request<GradeCorrection>(
      `/faculty/grade-corrections/${publicId}/decision`,
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
    ),
};
