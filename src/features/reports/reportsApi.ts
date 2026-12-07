import type { ReportsOverview } from "@/shared/api/types";
import { request, requestBlob } from "@/shared/api/client";

export const reportsApi = {
  reportsOverview: (termPublicId?: string) =>
    request<ReportsOverview>(
      `/reports/overview${termPublicId ? `?termPublicId=${encodeURIComponent(termPublicId)}` : ""}`,
    ),
  exportEnrollmentReport: async (termPublicId?: string) => {
    const blob = await requestBlob(
      `/reports/enrollment.csv${termPublicId ? `?termPublicId=${encodeURIComponent(termPublicId)}` : ""}`,
      { headers: { Accept: "text/csv" } },
    );
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "tersivanta-enrollment-report.csv";
    anchor.click();
    URL.revokeObjectURL(url);
  },
};
