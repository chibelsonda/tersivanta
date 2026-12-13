import { useState } from "react";
import { Clock3 } from "lucide-react";
import { Link } from "react-router-dom";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { dashboardApi } from "@/features/dashboard/dashboardApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { money } from "@/shared/utils/format";

export default function DashboardPage() {
  const [campus, setCampus] = useState("");
  const [term, setTerm] = useState("");
  const query = useQuery({
    queryKey: ["dashboard", campus, term],
    queryFn: ({ signal }) => dashboardApi.dashboard(campus, term, signal),
    placeholderData: keepPreviousData,
  });
  const dashboard = query.data;
  const maxTrend = Math.max(
    1,
    ...(dashboard?.enrollmentTrend.map((item) => item.value) ?? []),
  );

  return (
    <>
      <PageHeading
        eyebrow="OVERVIEW"
        title="Institution dashboard"
        description={
          dashboard?.institutionName ?? "Institutional metrics and work queues"
        }
        actions={
          dashboard && (
            <div className="flex flex-wrap gap-2">
              <Select
                aria-label="Campus"
                className="button secondary"
                value={campus}
                onChange={(event) => setCampus(event.target.value)}
              >
                <option value="">All campuses</option>
                {dashboard.campuses.map((item) => (
                  <option key={item.publicId} value={item.publicId}>
                    {item.label}
                  </option>
                ))}
              </Select>
              <Select
                aria-label="Academic term"
                className="button secondary"
                value={term || dashboard.selectedTermPublicId || ""}
                onChange={(event) => setTerm(event.target.value)}
              >
                {!dashboard.terms.length && (
                  <option value="">No academic term</option>
                )}
                {dashboard.terms.map((item) => (
                  <option key={item.publicId} value={item.publicId}>
                    {item.label}
                  </option>
                ))}
              </Select>
            </div>
          )
        }
      />
      {query.isError && (
        <ErrorBanner
          title="Dashboard data is unavailable."
          message={query.error.message}
          onRetry={() => query.refetch()}
        />
      )}
      {query.isPending && <LoadingBlock />}
      {dashboard && (
        <>
          <section
            className="metric-grid"
            aria-label="Institutional metrics"
            aria-busy={query.isFetching}
          >
            {dashboard.metrics.map((metric) => (
              <article
                key={metric.key}
                className={`metric-card tone-${metric.tone}`}
              >
                <div className="metric-top">
                  <span>{metric.label}</span>
                </div>
                <strong>
                  {metric.currency === "PHP"
                    ? money(metric.value)
                    : metric.value.toLocaleString()}
                </strong>
                {metric.trend && <small>{metric.trend}</small>}
              </article>
            ))}
          </section>
          <div className="dashboard-grid">
            {dashboard.enrollmentTrend.length > 0 && (
              <section className="panel chart-panel">
                <h2 className="mb-4 text-base font-semibold">
                  Confirmed enrollment by term
                </h2>
                <ul className="space-y-3">
                  {dashboard.enrollmentTrend.map((item) => (
                    <li key={item.label} className="grid gap-1">
                      <div className="flex justify-between gap-3 text-sm">
                        <span>{item.label}</span>
                        <strong>{item.value.toLocaleString()}</strong>
                      </div>
                      <div
                        className="h-2 rounded bg-slate-100 dark:bg-slate-800"
                        aria-hidden="true"
                      >
                        <div
                          className="h-2 rounded bg-indigo-600 dark:bg-indigo-400"
                          style={{ width: `${(item.value / maxTrend) * 100}%` }}
                        />
                      </div>
                    </li>
                  ))}
                </ul>
              </section>
            )}
            {dashboard.workQueue.length > 0 && (
              <section className="panel queue-panel">
                <h2 className="mb-4 text-base font-semibold">Work queue</h2>
                <div className="queue-list">
                  {dashboard.workQueue.map((item) => (
                    <Link
                      key={item.route}
                      to={item.route}
                      className="queue-item"
                    >
                      <span className="queue-icon">
                        <Clock3 size={18} />
                      </span>
                      <span>
                        <strong>{item.label}</strong>
                        <small>{item.detail}</small>
                      </span>
                      <b>{item.count}</b>
                    </Link>
                  ))}
                </div>
              </section>
            )}
          </div>
          {dashboard.metrics.length === 0 && (
            <p className="empty-state">
              No institutional metrics are available for your role.
            </p>
          )}
        </>
      )}
    </>
  );
}
