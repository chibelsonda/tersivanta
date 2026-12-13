import { keepPreviousData, useMutation, useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { reportsApi } from "@/features/reports/reportsApi";
import type { ReportDatasetFilters } from "@/services/api";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { downloadFile } from "@/shared/utils/download";

const reportTypes = [
  ["enrollment", "Enrollment"],
  ["students", "Student master list"],
  ["admissions", "Admissions"],
  ["collections", "Collections"],
  ["grades", "Published grades"],
  ["scholarships", "Scholarships and subsidies"],
  ["nstp", "NSTP"],
  ["clearances", "Clearances"],
  ["graduation", "Graduation"],
];

export default function ReportDatasets({ term }: { term: string }) {
  const [kind, setKind] = useState("enrollment");
  const [filters, setFilters] = useState<ReportDatasetFilters>({
    termPublicId: term,
    campusPublicId: "",
    departmentPublicId: "",
    programPublicId: "",
    from: "",
    to: "",
    page: 1,
  });
  const options = useQuery({
    queryKey: ["report-filters"],
    queryFn: ({ signal }) => reportsApi.filters(signal),
  });
  const query = useQuery({
    queryKey: ["report-dataset", kind, filters],
    queryFn: ({ signal }) => reportsApi.dataset(kind, filters, signal),
    placeholderData: keepPreviousData,
  });
  const exportFile = useMutation({
    mutationFn: async (format: "csv" | "xlsx") =>
      downloadFile(
        await reportsApi.exportDataset(kind, format, filters),
        `${kind}.${format}`,
      ),
  });
  const pageCount = Math.max(1, Math.ceil((query.data?.total ?? 0) / 25));

  function apply(name: keyof ReportDatasetFilters, value: string) {
    setFilters((current) => ({ ...current, [name]: value, page: 1 }));
  }

  return (
    <section className="panel space-y-3 p-4" id="dataset-print">
      <h2 className="font-semibold">
        {reportTypes.find(([id]) => id === kind)?.[1] ?? "Report data"}
      </h2>
      <div className="flex flex-wrap items-end justify-between gap-3 print:hidden">
        <div className="flex flex-wrap items-end gap-2">
          <label className="form-label">
            Report
            <Select
              className="input"
              value={kind}
              onChange={(event) => {
                setKind(event.target.value);
                setFilters((current) => ({ ...current, page: 1 }));
              }}
            >
              {reportTypes.map(([id, label]) => (
                <option key={id} value={id}>
                  {label}
                </option>
              ))}
            </Select>
          </label>
          {(
            [
              ["campusPublicId", "Campus", options.data?.campuses],
              ["departmentPublicId", "Department", options.data?.departments],
              ["programPublicId", "Program", options.data?.programs],
            ] as const
          ).map(([field, label, items]) => (
            <label className="form-label" key={field}>
              {label}
              <Select
                className="input max-w-56"
                value={filters[field]}
                onChange={(event) => apply(field, event.target.value)}
              >
                <option value="">All</option>
                {items?.map((item) => (
                  <option key={item.publicId} value={item.publicId}>
                    {item.label}
                  </option>
                ))}
              </Select>
            </label>
          ))}
          <label className="form-label">
            From
            <Input
              className="input"
              type="date"
              value={filters.from}
              onChange={(event) => apply("from", event.target.value)}
            />
          </label>
          <label className="form-label">
            Through
            <Input
              className="input"
              type="date"
              value={filters.to}
              onChange={(event) => apply("to", event.target.value)}
            />
          </label>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button
            className="button secondary"
            onClick={() => exportFile.mutate("csv")}
            disabled={exportFile.isPending}
          >
            Export CSV
          </Button>
          <Button
            className="button secondary"
            onClick={() => exportFile.mutate("xlsx")}
            disabled={exportFile.isPending}
          >
            Export Excel
          </Button>
          <Button
            className="button secondary"
            onClick={() => window.print()}
            disabled={!query.data?.rows.length}
          >
            Print page
          </Button>
        </div>
      </div>
      {options.error && (
        <ErrorBanner
          title="Report filters unavailable"
          message={options.error.message}
          onRetry={() => options.refetch()}
        />
      )}
      {exportFile.error && (
        <p role="alert" className="text-sm text-red-600">
          {exportFile.error.message}
        </p>
      )}
      {query.error && (
        <ErrorBanner
          title="Report unavailable"
          message={query.error.message}
          onRetry={() => query.refetch()}
        />
      )}
      {query.isPending && <LoadingBlock />}
      {query.data && (
        <div
          className="table-card overflow-x-auto"
          aria-busy={query.isFetching}
        >
          <table>
            <thead>
              <tr>
                {query.data.columns.map((name) => (
                  <th key={name}>{name}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {query.data.rows.map((row, index) => (
                <tr key={index}>
                  {row.map((cell, column) => (
                    <td key={column}>{cell}</td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
          {query.data.rows.length === 0 && (
            <p className="p-4 text-sm">No records match these filters.</p>
          )}
          <div className="table-footer flex-wrap gap-2">
            <span>{query.data.total} records</span>
            <div className="flex flex-wrap items-center gap-2">
              <Button
                className="button secondary print:hidden"
                disabled={filters.page <= 1 || query.isFetching}
                onClick={() =>
                  setFilters({ ...filters, page: filters.page - 1 })
                }
              >
                Previous
              </Button>
              <span>
                Page {filters.page} of {pageCount}
              </span>
              <Button
                className="button secondary print:hidden"
                disabled={filters.page >= pageCount || query.isFetching}
                onClick={() =>
                  setFilters({ ...filters, page: filters.page + 1 })
                }
              >
                Next
              </Button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
