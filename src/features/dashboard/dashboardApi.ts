import type { Dashboard } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const dashboardApi = {
  dashboard: () => request<Dashboard>("/dashboard"),
};
