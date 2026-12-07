import {
  ArrowUpRight,
  CalendarDays,
  ChevronDown,
  CircleAlert,
  Clock3,
  MoreHorizontal,
  Plus,
  RefreshCw,
} from "lucide-react";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { dashboardApi } from "@/features/dashboard/dashboardApi";
import { getAuthenticatedUser } from "@/shared/api/client";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";

export default function DashboardPage() {
  const query = useQuery({
    queryKey: ["dashboard"],
    queryFn: dashboardApi.dashboard,
  });
  const dashboard = query.data;
  const user = getAuthenticatedUser();
  const firstName = user?.displayName.split(" ")[0] ?? "there";
  const maxTrend = Math.max(
    ...(dashboard?.enrollmentTrend.map((item) => item.value) ?? [1]),
  );
  return (
    <>
      <PageHeading
        eyebrow="ADMINISTRATIVE OVERVIEW"
        title={`Good morning, ${firstName}.`}
        description="Here’s what’s happening across your institution today."
        actions={
          <>
            <Button className="button secondary">
              <CalendarDays size={16} /> AY 2026–2027 <ChevronDown size={14} />
            </Button>
            <Button className="button primary">
              <Plus size={16} /> Quick action
            </Button>
          </>
        }
      />
      {query.isError && (
        <ErrorBanner
          title="Dashboard data is unavailable."
          message="Connect the Tersivanta API to load scoped institutional metrics."
          onRetry={() => query.refetch()}
        />
      )}
      {dashboard ? (
        <>
          <div className="context-line">
            <span className="live-dot" />
            {dashboard.institutionName} · {dashboard.campusName} ·{" "}
            {dashboard.academicTerm}{" "}
            <span className="context-muted">Data updated just now</span>
          </div>
          <section className="metric-grid" aria-label="Institutional metrics">
            {dashboard.metrics.map((metric) => (
              <article
                key={metric.key}
                className={`metric-card tone-${metric.tone}`}
              >
                <div className="metric-top">
                  <span>{metric.label}</span>
                  <MoreHorizontal size={17} />
                </div>
                <strong>{metric.value.toLocaleString()}</strong>
                <small className="metric-trend">
                  <ArrowUpRight size={14} /> {metric.trend}{" "}
                  <span>vs last term</span>
                </small>
              </article>
            ))}
          </section>
          <div className="dashboard-grid">
            <section className="panel chart-panel">
              <div className="panel-heading">
                <div>
                  <p className="eyebrow">ENROLLMENT</p>
                  <h2>Enrollment trend</h2>
                </div>
                <Button className="quiet-button">
                  Last 6 terms <ChevronDown size={14} />
                </Button>
              </div>
              <div className="chart">
                <div className="chart-y">
                  <span>4k</span>
                  <span>3k</span>
                  <span>2k</span>
                  <span>1k</span>
                  <span>0</span>
                </div>
                <div className="chart-plot">
                  {[0, 1, 2, 3, 4].map((line) => (
                    <div
                      key={line}
                      className="chart-gridline"
                      style={{ top: `${line * 25}%` }}
                    />
                  ))}
                  <div className="bar-row">
                    {dashboard.enrollmentTrend.map((item) => (
                      <div key={item.label} className="bar-group">
                        <div className="bar-value">
                          {item.value.toLocaleString()}
                        </div>
                        <div
                          className="bar"
                          style={{
                            height: `${Math.max(8, (item.value / maxTrend) * 88)}%`,
                          }}
                        />
                        <small>{item.label}</small>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            </section>
            <section className="panel queue-panel">
              <div className="panel-heading">
                <div>
                  <p className="eyebrow">ACTION REQUIRED</p>
                  <h2>Work queue</h2>
                </div>
                <Button className="quiet-button">
                  View all <ArrowUpRight size={14} />
                </Button>
              </div>
              <div className="queue-list">
                {dashboard.workQueue.map((item) => (
                  <Link key={item.route} to={item.route} className="queue-item">
                    <span className="queue-icon">
                      <Clock3 size={16} />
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
          </div>
        </>
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : (
        <div className="empty-state">
          <CircleAlert size={30} />
          <h3>No dashboard data</h3>
          <Button className="button secondary" onClick={() => query.refetch()}>
            <RefreshCw size={15} /> Retry
          </Button>
        </div>
      )}
    </>
  );
}
