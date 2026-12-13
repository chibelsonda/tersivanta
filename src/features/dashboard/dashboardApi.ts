import type { Dashboard } from "@/services/api";
import { request } from "@/shared/api/client";

export const dashboardApi = {
  dashboard: (campus: string, term: string, signal: AbortSignal) => {
    const params = new URLSearchParams();
    if (campus) params.set("campusPublicId", campus);
    if (term) params.set("termPublicId", term);
    return request<Dashboard>(`/dashboard?${params}`, { signal });
  },
};
