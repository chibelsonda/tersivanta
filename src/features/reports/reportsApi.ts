import type {
  ReportsOverview,
  ReportDataset,
  ReportDatasetFilters,
  ReportFilterOptions,
} from "@/services/api";
import { request, requestBlob } from "@/shared/api/client";

function datasetParams(filters: ReportDatasetFilters) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(filters))
    if (value) params.set(name, String(value));
  return params;
}

export const reportsApi = {
  filters: (signal: AbortSignal) =>
    request<ReportFilterOptions>("/reports/filters", { signal }),
  dataset: (kind: string, filters: ReportDatasetFilters, signal: AbortSignal) =>
    request<ReportDataset>(
      `/reports/datasets/${kind}?${datasetParams(filters)}`,
      { signal },
    ),
  exportDataset: (
    kind: string,
    format: "csv" | "xlsx",
    filters: ReportDatasetFilters,
  ) =>
    requestBlob(
      `/reports/datasets/${kind}/export?format=${format}&${datasetParams(filters)}`,
    ),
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
