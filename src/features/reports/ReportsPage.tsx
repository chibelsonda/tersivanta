import ReportDatasets from "@/features/reports/ReportDatasets";
import {
  Download,
  FileBarChart2,
  GraduationCap,
  WalletCards,
} from "lucide-react";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { reportsApi } from "@/features/reports/reportsApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { money } from "@/shared/utils/format";

export default function ReportsPage() {
  const [termPublicId, setTermPublicId] = useState("");
  const query = useQuery({
    queryKey: ["reports-overview", termPublicId],
    queryFn: () => reportsApi.reportsOverview(termPublicId || undefined),
  });
  const [exportError, setExportError] = useState("");
  const metrics = query.data?.metrics ?? [];
  const metric = (key: string) => metrics.find((item) => item.key === key);

  async function exportReport() {
    setExportError("");
    try {
      await reportsApi.exportEnrollmentReport(termPublicId || undefined);
    } catch (error) {
      setExportError(
        error instanceof Error ? error.message : "Report export failed.",
      );
    }
  }

  return (
    <>
      <PageHeading
        eyebrow="REPORTS"
        title="Institution report center"
        description="Review scoped operational indicators and export the selected term’s official enrollment records."
        actions={
          <Button
            className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
            disabled={query.isLoading}
            onClick={() => void exportReport()}
          >
            <Download size={16} /> Export enrollment CSV
          </Button>
        }
      />
      {query.error && (
        <ErrorBanner
          title="Reports are unavailable."
          message={
            query.error instanceof Error
              ? query.error.message
              : "Connect the API to load reports."
          }
          onRetry={() => void query.refetch()}
        />
      )}
      {exportError && (
        <ErrorBanner
          title="Export failed."
          message={exportError}
          onRetry={() => setExportError("")}
        />
      )}
      {query.isLoading ? (
        <LoadingBlock />
      ) : query.data ? (
        <div className="space-y-5">
          <section className="panel flex flex-wrap items-center justify-between gap-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div>
              <p className="eyebrow">REPORTING PERIOD</p>
              <h2>{query.data.selectedTerm.label}</h2>
            </div>
            <label className="text-sm font-medium text-slate-700 dark:text-slate-200">
              Academic term
              <Select
                className="ml-3 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                value={termPublicId || query.data.selectedTerm.publicId}
                onChange={(event) => setTermPublicId(event.target.value)}
              >
                {query.data.terms.map((term) => (
                  <option key={term.publicId} value={term.publicId}>
                    {term.label}
                    {term.isCurrent ? " · Current" : ""}
                  </option>
                ))}
              </Select>
            </label>
          </section>
          <ReportDatasets
            key={query.data.selectedTerm.publicId}
            term={query.data.selectedTerm.publicId}
          />
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-5">
            {metrics.map((item) => (
              <article
                className="panel rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-700 dark:bg-slate-900"
                key={item.key}
              >
                <p className="text-xs font-semibold uppercase tracking-[0.12em] text-slate-500 dark:text-slate-400">
                  {item.label}
                </p>
                <strong className="mt-3 block text-2xl font-semibold text-slate-900 dark:text-slate-100">
                  {item.format === "currency"
                    ? money(item.value)
                    : item.value.toLocaleString()}
                </strong>
              </article>
            ))}
          </div>
          <div className="grid gap-5 xl:grid-cols-2">
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">ENROLLMENT MIX</p>
                  <h2>Confirmed enrollment by program</h2>
                </div>
                <GraduationCap size={18} />
              </div>
              <div className="space-y-3">
                {query.data.enrollmentByProgram.map((item) => (
                  <div key={item.label}>
                    <div className="flex justify-between text-sm">
                      <strong className="text-slate-800 dark:text-slate-100">
                        {item.label}
                      </strong>
                      <span className="text-slate-500 dark:text-slate-400">
                        {item.count} students · {item.units} units
                      </span>
                    </div>
                    <div className="mt-2 h-2 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
                      <div
                        className="h-full rounded-full bg-indigo-500"
                        style={{
                          width: `${Math.min(100, (item.count / Math.max(1, metric("confirmed_enrollments")?.value ?? 1)) * 100)}%`,
                        }}
                      />
                    </div>
                  </div>
                ))}
                {!query.data.enrollmentByProgram.length && (
                  <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                    No confirmed enrollment for this term.
                  </p>
                )}
              </div>
            </section>
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">ADMISSIONS</p>
                  <h2>Application status mix</h2>
                </div>
                <FileBarChart2 size={18} />
              </div>
              <div className="space-y-3">
                {query.data.admissionsByStatus.map((item) => (
                  <div
                    className="flex items-center justify-between rounded-lg border border-slate-200 px-3 py-3 dark:border-slate-700"
                    key={item.status}
                  >
                    <span className="text-sm text-slate-700 dark:text-slate-200">
                      {item.status}
                    </span>
                    <strong className="text-sm text-slate-900 dark:text-slate-100">
                      {item.count}
                    </strong>
                  </div>
                ))}
                {!query.data.admissionsByStatus.length && (
                  <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                    No applications found.
                  </p>
                )}
              </div>
            </section>
          </div>
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">RELEASE & COLLECTIONS</p>
                <h2>Operational readiness</h2>
              </div>
              <WalletCards size={18} />
            </div>
            <div className="grid gap-4 text-sm text-slate-600 dark:text-slate-300 sm:grid-cols-3">
              <span>
                Grades published:{" "}
                <strong className="text-slate-900 dark:text-slate-100">
                  {query.data.publishedGrades} / {query.data.totalGrades}
                </strong>
              </span>
              <span>
                Collection rate:{" "}
                <strong className="text-slate-900 dark:text-slate-100">
                  {metric("assessed")?.value
                    ? Math.round(
                        ((metric("paid")?.value ?? 0) /
                          metric("assessed")!.value) *
                          100,
                      )
                    : 0}
                  %
                </strong>
              </span>
              <span>
                Outstanding:{" "}
                <strong className="text-slate-900 dark:text-slate-100">
                  {money(metric("outstanding")?.value ?? 0)}
                </strong>
              </span>
            </div>
          </section>
        </div>
      ) : null}
    </>
  );
}
