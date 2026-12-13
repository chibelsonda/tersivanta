import { downloadFile } from "@/shared/utils/download";
import { useEffect, useState } from "react";
import {
  CalendarClock,
  Check,
  CircleAlert,
  FileCheck2,
  FilePlus2,
  RefreshCw,
  ShieldCheck,
  UserRoundCheck,
  X,
} from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { admissionsApi } from "@/features/admissions/admissionsApi";
import { ErrorBanner } from "@/shared/components/AsyncState";
import { Button, Input, Textarea } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date, initials } from "@/shared/utils/format";

export default function AdmissionsPage() {
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [documentType, setDocumentType] = useState("PSA birth certificate");
  const [file, setFile] = useState<File>();
  const [fileInputKey, setFileInputKey] = useState(0);
  const [examType, setExamType] = useState("Entrance examination");
  const [examScheduledAt, setExamScheduledAt] = useState("");
  const [interviewer, setInterviewer] = useState("");
  const [interviewScheduledAt, setInterviewScheduledAt] = useState("");
  const list = useQuery({
    queryKey: ["admissions"],
    queryFn: admissionsApi.admissions,
  });
  const detail = useQuery({
    queryKey: ["admission", selectedId],
    queryFn: () => admissionsApi.admission(selectedId!),
    enabled: Boolean(selectedId),
  });
  const applications = list.data?.items ?? [];
  const pending =
    detail.data?.requirements.filter(
      (item) => item.status !== "Verified" && item.isRequired,
    ) ?? [];
  useEffect(() => {
    setReason("");
    setError("");
  }, [selectedId]);
  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    try {
      await action();
      await list.refetch();
      await detail.refetch();
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The admission action could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        eyebrow="ADMISSIONS"
        title="Admission applications"
        description="Review applicant journeys, verify requirements and record auditable decisions."
        actions={
          <>
            <Button className="button secondary" onClick={() => list.refetch()}>
              <RefreshCw size={15} /> Refresh
            </Button>
            <Button className="button primary">New application</Button>
          </>
        }
      />
      {list.isError ? (
        <ErrorBanner
          title="Admission queue is unavailable."
          message="Connect the API to load applications in your authorized scope."
          onRetry={() => list.refetch()}
        />
      ) : (
        <section className="workspace-content admissions-workspace">
          <div className="admission-toolbar">
            <span className="status-filter">
              <span className="live-dot" /> All applications
            </span>
            <span className="toolbar-count">
              {applications.length} records loaded
            </span>
          </div>
          <div className="table-card">
            <table>
              <thead>
                <tr>
                  <th>Applicant</th>
                  <th>Application</th>
                  <th>Program</th>
                  <th>Type</th>
                  <th>Submitted</th>
                  <th>Status</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {applications.map((application) => (
                  <tr
                    key={application.publicId}
                    onClick={() => setSelectedId(application.publicId)}
                  >
                    <td>
                      <strong>{application.applicantName}</strong>
                    </td>
                    <td>{application.applicationNumber}</td>
                    <td>{application.program}</td>
                    <td>{application.type}</td>
                    <td>{date(application.submittedAt)}</td>
                    <td>
                      <span
                        className={`status ${application.status === "For review" ? "pending" : ""}`}
                      >
                        {application.status}
                      </span>
                    </td>
                    <td>
                      <Button
                        className="row-action"
                        onClick={(event) => {
                          event.stopPropagation();
                          setSelectedId(application.publicId);
                        }}
                      >
                        Review
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {!applications.length && !list.isLoading && (
              <div className="empty-state">
                <FileCheck2 size={30} />
                <h3>No applications in scope</h3>
                <p>New applications will appear here after submission.</p>
              </div>
            )}
            <div className="table-footer">
              <span>Server-side results</span>
              <span>Page 1</span>
            </div>
          </div>
        </section>
      )}
      {selectedId && (
        <div
          className="drawer-scrim"
          onClick={(event) => {
            if (event.target === event.currentTarget) setSelectedId(null);
          }}
        >
          <aside className="review-drawer">
            <div className="drawer-header">
              <div>
                <p className="eyebrow">APPLICATION REVIEW</p>
                <h2>{detail.data?.applicationNumber ?? "Loading…"}</h2>
              </div>
              <Button
                className="icon-button"
                aria-label="Close review"
                onClick={() => setSelectedId(null)}
              >
                <X size={18} />
              </Button>
            </div>
            {detail.isLoading ? (
              <div className="drawer-loading">
                <div className="skeleton wide" />
                <div className="skeleton form-skeleton" />
              </div>
            ) : (
              detail.data && (
                <div className="drawer-body">
                  <div className="applicant-hero">
                    <span className="avatar">
                      {initials(detail.data.applicantName)}
                    </span>
                    <div>
                      <h3>{detail.data.applicantName}</h3>
                      <p>
                        {detail.data.email} ·{" "}
                        {detail.data.phone || "No phone recorded"}
                      </p>
                    </div>
                    <span
                      className={`status ${detail.data.status === "For review" ? "pending" : ""}`}
                    >
                      {detail.data.status}
                    </span>
                  </div>
                  <div className="detail-grid">
                    <div>
                      <span>Program</span>
                      <strong>{detail.data.program}</strong>
                    </div>
                    <div>
                      <span>Campus</span>
                      <strong>{detail.data.campus}</strong>
                    </div>
                    <div>
                      <span>Applicant type</span>
                      <strong>{detail.data.type}</strong>
                    </div>
                    <div>
                      <span>Converted student</span>
                      <strong>
                        {detail.data.converted ? "Yes" : "Not yet"}
                      </strong>
                    </div>
                  </div>
                  <section className="drawer-section">
                    <div className="drawer-section-heading">
                      <div>
                        <p className="eyebrow">REQUIREMENTS</p>
                        <h3>Document verification</h3>
                      </div>
                      <span>
                        {
                          detail.data.requirements.filter(
                            (item) => item.status === "Verified",
                          ).length
                        }{" "}
                        / {detail.data.requirements.length} verified
                      </span>
                    </div>
                    <div className="requirement-list">
                      {detail.data.requirements.map((requirement) => (
                        <div
                          key={requirement.publicId}
                          className="requirement-row"
                        >
                          <span
                            className={`requirement-icon ${requirement.status === "Verified" ? "verified" : ""}`}
                          >
                            {requirement.status === "Verified" ? (
                              <Check size={15} />
                            ) : (
                              <FileCheck2 size={15} />
                            )}
                          </span>
                          <span>
                            <strong>{requirement.name}</strong>
                            <small>
                              {requirement.isRequired ? "Required" : "Optional"}{" "}
                              · {requirement.status}
                            </small>
                          </span>
                          {requirement.status !== "Verified" ? (
                            <Button
                              className="button secondary compact"
                              disabled={busy}
                              onClick={() =>
                                run(() =>
                                  admissionsApi
                                    .verifyAdmissionRequirement(
                                      selectedId,
                                      requirement.publicId,
                                    )
                                    .then(() => undefined),
                                )
                              }
                            >
                              Verify
                            </Button>
                          ) : (
                            <ShieldCheck className="verified-mark" size={16} />
                          )}
                        </div>
                      ))}
                    </div>
                  </section>
                  <div className="grid gap-4 lg:grid-cols-3">
                    <section className="rounded-lg border border-slate-200 p-4 dark:border-slate-700">
                      <div className="mb-3 flex items-start justify-between gap-3">
                        <div>
                          <p className="eyebrow">SUBMITTED FILES</p>
                          <h3>Document records</h3>
                        </div>
                        <FilePlus2 size={17} />
                      </div>
                      <form
                        className="space-y-2"
                        onSubmit={(event) => {
                          event.preventDefault();
                          if (!file || !selectedId) return;
                          void run(async () => {
                            await admissionsApi.uploadDocument(
                              selectedId,
                              documentType,
                              file,
                            );
                            setFile(undefined);
                            setFileInputKey((value) => value + 1);
                          });
                        }}
                      >
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          value={documentType}
                          onChange={(event) =>
                            setDocumentType(event.target.value)
                          }
                          placeholder="Document type"
                          required
                        />
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          key={fileInputKey}
                          type="file"
                          accept=".pdf,.png,.jpg,.jpeg"
                          aria-label="Admission document file"
                          onChange={(event) => setFile(event.target.files?.[0])}
                          required
                        />
                        <Button
                          className="button secondary compact"
                          disabled={busy}
                          type="submit"
                        >
                          Upload document
                        </Button>
                      </form>
                      <div className="mt-3 space-y-2">
                        {detail.data.documents.map((document) => (
                          <div
                            className="rounded-md bg-slate-50 p-2 text-xs dark:bg-slate-800"
                            key={document.publicId}
                          >
                            <strong className="block text-slate-800 dark:text-slate-100">
                              {document.documentType}
                            </strong>
                            <span className="block text-slate-500 dark:text-slate-400">
                              {document.fileName} · {document.status}
                            </span>
                            {document.hasContent && (
                              <Button
                                className="button secondary compact"
                                onClick={() =>
                                  void run(async () =>
                                    downloadFile(
                                      await admissionsApi.downloadDocument(
                                        selectedId,
                                        document.publicId,
                                      ),
                                      document.fileName,
                                    ),
                                  )
                                }
                              >
                                Download
                              </Button>
                            )}
                            {document.status === "Submitted" && (
                              <Button
                                className="mt-1 font-semibold text-indigo-600 dark:text-indigo-300"
                                disabled={busy}
                                onClick={() =>
                                  void run(() =>
                                    admissionsApi
                                      .updateAdmissionDocument(
                                        selectedId,
                                        document.publicId,
                                        { status: "Verified" },
                                      )
                                      .then(() => undefined),
                                  )
                                }
                              >
                                Verify
                              </Button>
                            )}
                          </div>
                        ))}
                        {!detail.data.documents.length && (
                          <small className="text-slate-500 dark:text-slate-400">
                            No submitted file metadata.
                          </small>
                        )}
                      </div>
                    </section>
                    <section className="rounded-lg border border-slate-200 p-4 dark:border-slate-700">
                      <div className="mb-3 flex items-start justify-between gap-3">
                        <div>
                          <p className="eyebrow">EXAMINATION</p>
                          <h3>Entrance exams</h3>
                        </div>
                        <CalendarClock size={17} />
                      </div>
                      <form
                        className="space-y-2"
                        onSubmit={(event) => {
                          event.preventDefault();
                          void run(() =>
                            admissionsApi
                              .scheduleAdmissionExam(selectedId, {
                                examType,
                                scheduledAtUtc: new Date(
                                  examScheduledAt,
                                ).toISOString(),
                              })
                              .then(() => {
                                setExamScheduledAt("");
                              }),
                          );
                        }}
                      >
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          value={examType}
                          onChange={(event) => setExamType(event.target.value)}
                          placeholder="Exam type"
                          required
                        />
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          value={examScheduledAt}
                          onChange={(event) =>
                            setExamScheduledAt(event.target.value)
                          }
                          type="datetime-local"
                          required
                        />
                        <Button
                          className="button secondary compact"
                          disabled={busy}
                          type="submit"
                        >
                          Schedule exam
                        </Button>
                      </form>
                      <div className="mt-3 space-y-2">
                        {detail.data.exams.map((exam) => (
                          <div
                            className="rounded-md bg-slate-50 p-2 text-xs dark:bg-slate-800"
                            key={exam.publicId}
                          >
                            <strong className="block text-slate-800 dark:text-slate-100">
                              {exam.examType}
                            </strong>
                            <span className="block text-slate-500 dark:text-slate-400">
                              {date(exam.scheduledAtUtc)} · {exam.status}
                              {exam.score === null ? "" : ` · ${exam.score}%`}
                            </span>
                            {exam.status === "Scheduled" && (
                              <Button
                                className="mt-1 font-semibold text-indigo-600 dark:text-indigo-300"
                                disabled={busy}
                                onClick={() =>
                                  void run(() =>
                                    admissionsApi
                                      .recordAdmissionExamResult(
                                        selectedId,
                                        exam.publicId,
                                        { status: "Completed" },
                                      )
                                      .then(() => undefined),
                                  )
                                }
                              >
                                Mark completed
                              </Button>
                            )}
                          </div>
                        ))}
                        {!detail.data.exams.length && (
                          <small className="text-slate-500 dark:text-slate-400">
                            No exams scheduled.
                          </small>
                        )}
                      </div>
                    </section>
                    <section className="rounded-lg border border-slate-200 p-4 dark:border-slate-700">
                      <div className="mb-3 flex items-start justify-between gap-3">
                        <div>
                          <p className="eyebrow">INTERVIEW</p>
                          <h3>Interview records</h3>
                        </div>
                        <UserRoundCheck size={17} />
                      </div>
                      <form
                        className="space-y-2"
                        onSubmit={(event) => {
                          event.preventDefault();
                          void run(() =>
                            admissionsApi
                              .scheduleAdmissionInterview(selectedId, {
                                interviewer,
                                scheduledAtUtc: new Date(
                                  interviewScheduledAt,
                                ).toISOString(),
                              })
                              .then(() => {
                                setInterviewScheduledAt("");
                              }),
                          );
                        }}
                      >
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          value={interviewer}
                          onChange={(event) =>
                            setInterviewer(event.target.value)
                          }
                          placeholder="Interviewer"
                          required
                        />
                        <Input
                          className="w-full rounded-md border border-slate-200 px-2 py-1.5 text-xs dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                          value={interviewScheduledAt}
                          onChange={(event) =>
                            setInterviewScheduledAt(event.target.value)
                          }
                          type="datetime-local"
                          required
                        />
                        <Button
                          className="button secondary compact"
                          disabled={busy}
                          type="submit"
                        >
                          Schedule interview
                        </Button>
                      </form>
                      <div className="mt-3 space-y-2">
                        {detail.data.interviews.map((interview) => (
                          <div
                            className="rounded-md bg-slate-50 p-2 text-xs dark:bg-slate-800"
                            key={interview.publicId}
                          >
                            <strong className="block text-slate-800 dark:text-slate-100">
                              {interview.interviewer}
                            </strong>
                            <span className="block text-slate-500 dark:text-slate-400">
                              {date(interview.scheduledAtUtc)} ·{" "}
                              {interview.status}
                              {interview.rating === null
                                ? ""
                                : ` · ${interview.rating}/5`}
                            </span>
                            {interview.status === "Scheduled" && (
                              <Button
                                className="mt-1 font-semibold text-indigo-600 dark:text-indigo-300"
                                disabled={busy}
                                onClick={() =>
                                  void run(() =>
                                    admissionsApi
                                      .recordAdmissionInterviewResult(
                                        selectedId,
                                        interview.publicId,
                                        { status: "Completed", rating: 3 },
                                      )
                                      .then(() => undefined),
                                  )
                                }
                              >
                                Mark completed
                              </Button>
                            )}
                          </div>
                        ))}
                        {!detail.data.interviews.length && (
                          <small className="text-slate-500 dark:text-slate-400">
                            No interviews scheduled.
                          </small>
                        )}
                      </div>
                    </section>
                  </div>
                  <section className="drawer-section decision-section">
                    <p className="eyebrow">DECISION</p>
                    <h3>Record admission outcome</h3>
                    <Textarea
                      value={reason}
                      onChange={(event) => setReason(event.target.value)}
                      placeholder="Add a note or condition for the applicant"
                    />
                    {error && (
                      <div className="drawer-error">
                        <CircleAlert size={15} /> {error}
                      </div>
                    )}
                    <div className="decision-actions">
                      <Button
                        className="button secondary"
                        disabled={busy || pending.length > 0}
                        onClick={() =>
                          run(() =>
                            admissionsApi
                              .decideAdmission(selectedId, "Rejected", reason)
                              .then(() => undefined),
                          )
                        }
                      >
                        Reject
                      </Button>
                      <Button
                        className="button secondary"
                        disabled={busy || pending.length > 0}
                        onClick={() =>
                          run(() =>
                            admissionsApi
                              .decideAdmission(selectedId, "Waitlisted", reason)
                              .then(() => undefined),
                          )
                        }
                      >
                        Waitlist
                      </Button>
                      <Button
                        className="button primary"
                        disabled={busy || pending.length > 0}
                        onClick={() =>
                          run(() =>
                            admissionsApi
                              .decideAdmission(selectedId, "Accepted", reason)
                              .then(() => undefined),
                          )
                        }
                      >
                        Accept & convert
                      </Button>
                    </div>
                    {pending.length > 0 && (
                      <small className="decision-hint">
                        Verify all required documents before accepting this
                        applicant.
                      </small>
                    )}
                  </section>
                </div>
              )
            )}
          </aside>
        </div>
      )}
    </>
  );
}
