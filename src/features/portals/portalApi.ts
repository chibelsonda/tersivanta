import type {
  ApplicantApplication,
  AuthSession,
  ApplicantPortal,
  ApplicantRegistration,
  IdentityActionResponse,
  StudentPortal,
} from "@/services/api";
import { request, requestBlob } from "@/shared/api/client";

export const portalApi = {
  institutionOptions: (signal: AbortSignal) =>
    request<{ publicId: string; name: string }[]>(
      "/auth/registration/institutions",
      { signal },
    ),
  register: (data: ApplicantRegistration) =>
    request<IdentityActionResponse>("/auth/registration/applicant", {
      method: "POST",
      body: JSON.stringify(data),
    }),
  student: ({ signal }: { signal: AbortSignal }) =>
    request<StudentPortal>("/portals/student", { signal }),
  applicant: ({ signal }: { signal: AbortSignal }) =>
    request<ApplicantPortal>("/portals/applicant", { signal }),
  application: (id: string, signal: AbortSignal) =>
    request<ApplicantApplication>(`/portals/applicant/applications/${id}`, {
      signal,
    }),
  activateStudent: (id: string, mfaCode?: string) =>
    request<AuthSession>(
      `/portals/applicant/applications/${id}/activate-student`,
      {
        method: "POST",
        body: JSON.stringify({ mfaCode }),
      },
    ),
  submit: (data: {
    campusPublicId: string;
    programPublicId: string;
    type: string;
  }) =>
    request<{ publicId: string }>("/portals/applicant/applications", {
      method: "POST",
      body: JSON.stringify(data),
    }),
  upload: (id: string, documentType: string, file: File) => {
    const data = new FormData();
    data.set("documentType", documentType);
    data.set("file", file);
    return request(`/portals/applicant/applications/${id}/files`, {
      method: "POST",
      body: data,
    });
  },
  download: (application: string, file: string) =>
    requestBlob(`/portals/applicant/applications/${application}/files/${file}`),
};
