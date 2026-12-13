import type {
  AdministrationOverview,
  InstitutionOrganization,
  InstitutionAcademicPolicy,
  InstitutionPortalPolicy,
} from "@/services/api";
import { request } from "@/shared/api/client";

export const administrationApi = {
  organization: () =>
    request<InstitutionOrganization>("/administration/organization"),
  createUnit: (payload: {
    type: string;
    code: string;
    name: string;
    parentPublicId: string | null;
  }) =>
    request("/administration/organization/units", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  assignProgram: (program: string, departmentPublicId: string | null) =>
    request(`/administration/organization/programs/${program}`, {
      method: "PUT",
      body: JSON.stringify({ departmentPublicId }),
    }),
  academicPolicy: () =>
    request<InstitutionAcademicPolicy>("/administration/academic-policy"),
  saveAcademicPolicy: (payload: InstitutionAcademicPolicy) =>
    request<InstitutionAcademicPolicy>("/administration/academic-policy", {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  portalPolicy: () =>
    request<InstitutionPortalPolicy>("/administration/portal-policy"),
  savePortalPolicy: (payload: InstitutionPortalPolicy) =>
    request<InstitutionPortalPolicy>("/administration/portal-policy", {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  updateScope: (
    id: string,
    payload: {
      campusPublicId: string | null;
      departmentPublicId: string | null;
      clearanceOffice: string | null;
    },
  ) =>
    request(`/administration/users/${id}/scope`, {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  administrationOverview: () =>
    request<AdministrationOverview>("/administration/overview"),
  updateUserAccess: (
    publicId: string,
    payload: { role: string; isActive: boolean },
  ) =>
    request<AdministrationOverview["users"][number]>(
      `/administration/users/${publicId}/access`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  provisionUsers: (csv: string) =>
    request<{
      created: {
        publicId: string;
        displayName: string;
        email: string;
        role: string;
        isActive: boolean;
      }[];
      skipped: string[];
    }>("/administration/users/provision", {
      method: "POST",
      body: JSON.stringify({ csv }),
    }),
  updateMfaPolicy: (required: boolean) =>
    request<AdministrationOverview["mfaPolicy"]>(
      "/administration/security/mfa-policy",
      { method: "POST", body: JSON.stringify({ required }) },
    ),
};
