import type { AdministrationOverview } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const administrationApi = {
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
