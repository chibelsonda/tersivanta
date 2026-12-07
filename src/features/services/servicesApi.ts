import type {
  Clearance,
  ServiceAnnouncement,
  ServiceOverview,
  ServiceRequest,
} from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const servicesApi = {
  servicesOverview: () => request<ServiceOverview>("/services/overview"),
  createServiceRequest: (payload: {
    studentPublicId: string;
    serviceType: string;
    description: string;
  }) =>
    request<ServiceRequest>("/services/requests", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  updateServiceRequest: (
    publicId: string,
    payload: { status: string; notes?: string },
  ) =>
    request<ServiceRequest>(`/services/requests/${publicId}/status`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  createClearance: (payload: {
    studentPublicId: string;
    office: string;
    notes?: string;
  }) =>
    request<Clearance>("/services/clearances", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  clearClearance: (publicId: string, notes?: string) =>
    request<Clearance>(`/services/clearances/${publicId}/clear`, {
      method: "POST",
      body: JSON.stringify({ notes }),
    }),
  createServiceAnnouncement: (payload: {
    title: string;
    message: string;
    audience: string;
    expiresAtUtc?: string;
  }) =>
    request<ServiceAnnouncement>("/services/announcements", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  publishServiceAnnouncement: (publicId: string) =>
    request<ServiceAnnouncement>(
      `/services/announcements/${publicId}/publish`,
      { method: "POST" },
    ),
};
