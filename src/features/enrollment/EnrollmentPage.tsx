import EnrollmentAmendmentPanel from "@/features/enrollment/EnrollmentAmendmentPanel";
import EnrollmentReviewQueue from "@/features/enrollment/EnrollmentReviewQueue";
import { useWorkflowAccess } from "@/shared/api/workflowApi";
import { Link } from "react-router-dom";
import { getAuthenticatedUser } from "@/shared/api/client";
import { money } from "@/shared/utils/format";
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  ArrowRight,
  Check,
  CircleAlert,
  ClipboardCheck,
  GraduationCap,
  LoaderCircle,
  Plus,
  RefreshCw,
  ShieldCheck,
} from "lucide-react";
import type {
  Enrollment,
  EnrollmentReview,
  EnrollmentValidation,
} from "@/services/api";
import { enrollmentApi } from "@/features/enrollment/enrollmentApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";

export default function EnrollmentPage() {
  const isStudent = getAuthenticatedUser()?.role === "student";
  const [step, setStep] = useState(1);
  const [studentId, setStudentId] = useState("");
  const [offerings, setOfferings] = useState<string[]>([]);
  const [enrollmentId, setEnrollmentId] = useState("");
  const [enrollmentStatus, setEnrollmentStatus] =
    useState<Enrollment["status"]>("Draft");
  const [approvedByCurrentUser, setApprovedByCurrentUser] = useState(false);
  const [draftItems, setDraftItems] = useState<Enrollment["items"]>([]);
  const [validation, setValidation] = useState<EnrollmentValidation | null>(
    null,
  );
  const [error, setError] = useState("");
  const [completed, setCompleted] = useState(false);
  const [busy, setBusy] = useState(false);
  const query = useQuery({
    queryKey: ["enrollment-options"],
    queryFn: enrollmentApi.enrollmentOptions,
  });
  const workflow = useWorkflowAccess();
  const canApprove = workflow.data?.operations.includes("enrollments.approve");
  const canConfirm = workflow.data?.operations.includes("enrollments.confirm");
  const needsDifferentConfirmer =
    workflow.data?.rules.requireIndependentEnrollmentConfirmation &&
    approvedByCurrentUser;
  const client = useQueryClient();
  const refreshReview = () =>
    client.invalidateQueries({ queryKey: ["enrollment-review"] });
  const waiting = useQuery({
    queryKey: ["enrollment-waitlist", enrollmentId],
    queryFn: ({ signal }) => enrollmentApi.waitlist(enrollmentId, signal),
    enabled: Boolean(enrollmentId && step === 2),
  });
  const updateWaitlist = useMutation({
    mutationFn: ({ offering, join }: { offering: string; join: boolean }) =>
      enrollmentApi.setWaitlist(enrollmentId, offering, join),
    onSuccess: (entries) =>
      client.setQueryData(["enrollment-waitlist", enrollmentId], entries),
  });
  const preview = useQuery({
    queryKey: ["enrollment-estimate", enrollmentId, offerings],
    queryFn: ({ signal }) =>
      enrollmentApi.quote(enrollmentId, offerings, signal),
    enabled:
      step > 1 &&
      !completed &&
      enrollmentStatus !== "Cancelled" &&
      Boolean(enrollmentId) &&
      offerings.length > 0,
  });
  const estimate = preview.data ?? (step === 3 ? validation?.estimate : null);
  const options = query.data;
  const student = options?.students.find((item) => item.publicId === studentId);
  const selectedRows =
    options?.offerings.filter((item) => offerings.includes(item.publicId)) ??
    [];
  const totalUnits = selectedRows.reduce((sum, item) => sum + item.units, 0);

  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    try {
      await action();
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The request could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }

  async function chooseStudent() {
    if (!studentId || !options?.term) return;
    await run(async () => {
      const result = await enrollmentApi.createEnrollment(
        studentId,
        options.term!.publicId,
      );
      showEnrollment(result);
    });
  }

  function showEnrollment(enrollment: Enrollment) {
    setEnrollmentId(enrollment.publicId);
    setEnrollmentStatus(enrollment.status);
    setApprovedByCurrentUser(enrollment.approvedByCurrentUser);
    setDraftItems(enrollment.items);
    setOfferings(enrollment.items.map((item) => item.offeringPublicId));
    setValidation(null);
    setStep(enrollment.status === "Draft" ? 2 : 3);
    setCompleted(enrollment.status === "Confirmed");
  }

  async function openReview(entry: EnrollmentReview) {
    await run(async () => {
      const enrollment = await enrollmentApi.get(entry.publicId);
      setStudentId(entry.studentPublicId);
      showEnrollment(enrollment);
    });
  }

  async function chooseSubjects() {
    if (!enrollmentId || offerings.length === 0) return;
    await run(async () => {
      let draft = draftItems;
      for (const item of draft.filter(
        (current) => !offerings.includes(current.offeringPublicId),
      )) {
        draft = (
          await enrollmentApi.removeEnrollmentItem(enrollmentId, item.publicId)
        ).items;
      }
      for (const offeringId of offerings) {
        if (!draft.some((item) => item.offeringPublicId === offeringId)) {
          draft = (
            await enrollmentApi.addEnrollmentItem(enrollmentId, offeringId)
          ).items;
        }
      }
      setDraftItems(draft);
      const result = await enrollmentApi.validateEnrollment(enrollmentId);
      setValidation(result);
      if (!result.isValid) {
        setError(result.issues.map((issue) => issue.message).join(" "));
        return;
      }
      setStep(3);
    });
  }

  async function confirm() {
    if (!enrollmentId) return;
    await run(async () => {
      const result = await enrollmentApi.validateEnrollment(enrollmentId);
      setValidation(result);
      if (!result.isValid) {
        setError(result.issues.map((issue) => issue.message).join(" "));
        return;
      }
      const confirmed = await enrollmentApi.confirmEnrollment(enrollmentId);
      setEnrollmentStatus(confirmed.status);
      setCompleted(confirmed.status === "Confirmed");
      await refreshReview();
    });
  }

  async function submitForApproval() {
    if (!enrollmentId) return;
    await run(async () => {
      const result = await enrollmentApi.submitEnrollment(enrollmentId);
      setEnrollmentStatus(result.status);
      await refreshReview();
    });
  }

  async function approve() {
    if (!enrollmentId) return;
    await run(async () => {
      const result = await enrollmentApi.approveEnrollment(enrollmentId);
      setEnrollmentStatus(result.status);
      setApprovedByCurrentUser(result.approvedByCurrentUser);
      await refreshReview();
    });
  }

  async function cancel() {
    if (!enrollmentId || !window.confirm("Cancel this enrollment?")) return;
    await run(async () => {
      const result = await enrollmentApi.cancel(enrollmentId);
      setEnrollmentStatus(result.status);
      setCompleted(false);
      await refreshReview();
    });
  }

  function reset() {
    setCompleted(false);
    setStep(1);
    setEnrollmentId("");
    setEnrollmentStatus("Draft");
    setApprovedByCurrentUser(false);
    setDraftItems([]);
    setValidation(null);
    setStudentId("");
    setOfferings([]);
  }

  return (
    <>
      <PageHeading
        eyebrow="ENROLLMENT"
        title="New enrollment"
        description="A guided, policy-aware path from eligibility to official registration."
        actions={
          <span className="workflow-state">
            <span className="live-dot" /> Draft workflow
          </span>
        }
      />
      {error && (
        <ErrorBanner
          title="Enrollment could not continue."
          message={error}
          onRetry={() => setError("")}
        />
      )}
      {step === 1 && (canApprove || canConfirm) && (
        <EnrollmentReviewQueue busy={busy} onOpen={openReview} />
      )}
      {completed && !isStudent && options && (
        <EnrollmentAmendmentPanel
          enrollmentId={enrollmentId}
          options={options.offerings}
        />
      )}
      {completed ? (
        <div className="success-card">
          <div className="success-icon">
            <Check size={23} />
          </div>
          <p className="eyebrow">ENROLLMENT CONFIRMED</p>
          <h2>Registration is official.</h2>
          <p>
            The API confirmed the enrollment and reserved class seats in one
            transaction.
          </p>
          <Link
            className="button secondary"
            to={`/app/enrollment/${enrollmentId}/registration`}
          >
            View registration certificate
          </Link>
          <Button className="button primary" onClick={reset}>
            Start another enrollment
          </Button>
        </div>
      ) : (
        <section className="enrollment-layout">
          <div className="enrollment-main">
            <div className="stepper">
              {[
                { n: 1, label: "Student & eligibility" },
                { n: 2, label: "Subjects & schedule" },
                { n: 3, label: "Review & submit" },
              ].map((item) => (
                <div
                  key={item.n}
                  className={`step ${step === item.n ? "active" : ""} ${step > item.n ? "done" : ""}`}
                >
                  <span>{step > item.n ? "✓" : item.n}</span>
                  <small>{item.label}</small>
                </div>
              ))}
            </div>
            {query.isError ? (
              <div className="empty-state">
                <CircleAlert size={30} />
                <h3>Connect the API to start enrollment</h3>
                <p>
                  Student eligibility, available classes and confirmation are
                  all server-owned.
                </p>
                <Button
                  className="button secondary"
                  onClick={() => query.refetch()}
                >
                  <RefreshCw size={15} /> Retry
                </Button>
              </div>
            ) : query.isLoading ? (
              <LoadingBlock />
            ) : (
              <div className="enrollment-card">
                {step === 1 && (
                  <>
                    <div className="section-title">
                      <div className="section-icon">
                        <GraduationCap size={19} />
                      </div>
                      <div>
                        <h2>Start with the student</h2>
                        <p>
                          Choose a student and load the active academic term.
                        </p>
                      </div>
                    </div>
                    <label className="form-label">
                      Student
                      <Select
                        aria-label="Student"
                        value={studentId}
                        onChange={(event) => setStudentId(event.target.value)}
                      >
                        <option value="" disabled>
                          Select a student
                        </option>
                        {options?.students.map((item) => (
                          <option key={item.publicId} value={item.publicId}>
                            {item.studentNumber} · {item.name} · {item.program}
                          </option>
                        ))}
                      </Select>
                    </label>
                    {student && (
                      <div className="eligibility-card">
                        <ShieldCheck size={18} />
                        <div>
                          <strong>Eligibility checks ready</strong>
                          <span>
                            {student.name} · {student.program} · Active student
                            record
                          </span>
                        </div>
                        <Check size={17} />
                      </div>
                    )}
                  </>
                )}
                {step === 2 && (
                  <>
                    <div className="section-title">
                      <div className="section-icon">
                        <ClipboardCheck size={19} />
                      </div>
                      <div>
                        <h2>Select subjects and schedule</h2>
                        <p>
                          Available offerings are loaded for{" "}
                          {options?.term?.label}.
                        </p>
                      </div>
                    </div>
                    <div className="offering-list">
                      {options?.offerings.map((offering) => (
                        <div
                          key={offering.publicId}
                          className={`offering-row ${offerings.includes(offering.publicId) ? "selected" : ""}`}
                        >
                          <Input
                            type="checkbox"
                            aria-label={`${offering.subjectCode} ${offering.section}`}
                            checked={offerings.includes(offering.publicId)}
                            disabled={offering.availableSeats === 0}
                            onChange={(event) =>
                              setOfferings((current) =>
                                event.target.checked
                                  ? [...current, offering.publicId]
                                  : current.filter(
                                      (id) => id !== offering.publicId,
                                    ),
                              )
                            }
                          />
                          <span className="offering-copy">
                            <strong>
                              {offering.subjectCode} · {offering.subjectTitle}
                            </strong>
                            <small>
                              {offering.section} · {offering.units} units ·{" "}
                              {offering.availableSeats} seats available
                            </small>
                          </span>
                          <span
                            className={`status ${offering.availableSeats ? "" : "pending"}`}
                          >
                            {offering.availableSeats ? "Available" : "Full"}
                          </span>
                          {(() => {
                            const entry = waiting.data?.find(
                              (item) =>
                                item.offeringPublicId === offering.publicId,
                            );
                            return entry || offering.availableSeats === 0 ? (
                              <Button
                                className="button secondary compact"
                                disabled={updateWaitlist.isPending}
                                onClick={() =>
                                  updateWaitlist.mutate({
                                    offering: offering.publicId,
                                    join: !entry,
                                  })
                                }
                              >
                                {entry
                                  ? `Leave waitlist (#${entry.position})`
                                  : "Join waitlist"}
                              </Button>
                            ) : null;
                          })()}
                        </div>
                      ))}
                    </div>
                    {updateWaitlist.error && (
                      <p className="text-sm text-red-600" role="alert">
                        {updateWaitlist.error.message}
                      </p>
                    )}
                    {validation && !validation.isValid && (
                      <div className="note-box error-note">
                        <CircleAlert size={17} />
                        <span>
                          {validation.issues
                            .map((issue) => issue.message)
                            .join(" ")}
                        </span>
                      </div>
                    )}
                  </>
                )}
                {step === 3 && (
                  <>
                    <div className="section-title">
                      <div className="section-icon">
                        <ClipboardCheck size={19} />
                      </div>
                      <div>
                        <h2>Review and submit</h2>
                        <p>
                          Confirm the selected subjects before the server posts
                          registration.
                        </p>
                      </div>
                    </div>
                    <div className="review-card">
                      <div>
                        <span>Status</span>
                        <strong>{enrollmentStatus}</strong>
                      </div>
                      <div>
                        <span>Student</span>
                        <strong>{student?.name}</strong>
                      </div>
                      <div>
                        <span>Academic term</span>
                        <strong>{options?.term?.label}</strong>
                      </div>
                      <div>
                        <span>Selected units</span>
                        <strong>{totalUnits}</strong>
                      </div>
                    </div>
                    <div className="selected-summary">
                      <p className="eyebrow">SELECTED OFFERINGS</p>
                      {selectedRows.map((row) => (
                        <div key={row.publicId}>
                          <span>
                            {row.subjectCode} · {row.subjectTitle}
                          </span>
                          <b>{row.units} units</b>
                        </div>
                      ))}
                    </div>
                    <div className="note-box">
                      <ShieldCheck size={17} />
                      <span>
                        Confirmation runs capacity, duplicate enrollment and
                        term checks again on the server.
                      </span>
                    </div>
                  </>
                )}
              </div>
            )}
            <div className="enrollment-footer">
              <Button
                className="button secondary"
                disabled={step === 1 || busy}
                onClick={() => {
                  if (enrollmentStatus !== "Draft") reset();
                  else setStep((value) => value - 1);
                }}
              >
                <ArrowLeft size={15} /> Back
              </Button>
              <span>
                {totalUnits} units selected · Step {step} of 3
              </span>
              {!isStudent && step === 3 && enrollmentStatus !== "Cancelled" && (
                <Button
                  className="button secondary"
                  disabled={busy}
                  onClick={cancel}
                >
                  Cancel enrollment
                </Button>
              )}
              {step < 3 ? (
                <Button
                  className="button primary"
                  disabled={
                    busy || (step === 1 ? !studentId : !offerings.length)
                  }
                  onClick={step === 1 ? chooseStudent : chooseSubjects}
                >
                  {busy ? "Checking…" : "Continue"}{" "}
                  {busy ? (
                    <LoaderCircle className="spin" size={15} />
                  ) : (
                    <ArrowRight size={15} />
                  )}
                </Button>
              ) : (
                <>
                  {enrollmentStatus === "Draft" && (
                    <Button
                      className="button primary"
                      disabled={busy}
                      onClick={submitForApproval}
                    >
                      {busy ? "Submitting…" : "Submit for approval"}{" "}
                      {busy ? (
                        <LoaderCircle className="spin" size={15} />
                      ) : (
                        <ArrowRight size={15} />
                      )}
                    </Button>
                  )}
                  {!isStudent && workflow.error && (
                    <ErrorBanner
                      title="Approval permissions are unavailable."
                      message={workflow.error.message}
                      onRetry={() => void workflow.refetch()}
                    />
                  )}
                  {canApprove && enrollmentStatus === "Submitted" && (
                    <Button
                      className="button primary"
                      disabled={busy}
                      onClick={approve}
                    >
                      {busy ? "Approving…" : "Approve enrollment"}{" "}
                      {busy ? (
                        <LoaderCircle className="spin" size={15} />
                      ) : (
                        <ShieldCheck size={15} />
                      )}
                    </Button>
                  )}
                  {canConfirm && enrollmentStatus === "Approved" && (
                    <Button
                      className="button primary"
                      disabled={busy || needsDifferentConfirmer}
                      onClick={confirm}
                    >
                      {busy ? "Confirming…" : "Confirm enrollment"}{" "}
                      {busy ? (
                        <LoaderCircle className="spin" size={15} />
                      ) : (
                        <Check size={15} />
                      )}
                    </Button>
                  )}
                  {enrollmentStatus === "Approved" &&
                    needsDifferentConfirmer && (
                      <span>
                        A different staff member must confirm this enrollment.
                      </span>
                    )}
                </>
              )}
            </div>
          </div>
          <aside className="panel registration-summary">
            <div className="panel-heading">
              <div>
                <p className="eyebrow">REGISTRATION SUMMARY</p>
                <h2>Live draft</h2>
              </div>
              <Plus size={18} />
            </div>
            <div className="summary-box">
              <div>
                <span>Student</span>
                <strong>{student?.name ?? "Not selected"}</strong>
              </div>
              <div>
                <span>Classes</span>
                <strong>{selectedRows.length}</strong>
              </div>
              <div>
                <span>Units</span>
                <strong>{totalUnits}</strong>
              </div>
              <div>
                <span>Status</span>
                <strong>
                  {enrollmentId ? enrollmentStatus : "Not started"}
                </strong>
              </div>
            </div>
            {estimate && (
              <div className="grid gap-1 pt-3 text-sm">
                <strong>Estimated assessment</strong>
                <span>Tuition {money(estimate.tuition)}</span>
                <span>
                  Miscellaneous fees {money(estimate.miscellaneousFee)}
                </span>
                <strong>Total {money(estimate.total)}</strong>
              </div>
            )}

            {preview.error && step === 2 && (
              <p className="pt-3 text-sm text-red-600" role="alert">
                {preview.error.message}
              </p>
            )}
            {((step === 2 && preview.isSuccess) ||
              (step === 3 && validation)) &&
              !estimate && (
                <p className="pt-3 text-sm">
                  A tuition schedule is unavailable for this program and term.
                </p>
              )}
          </aside>
        </section>
      )}
    </>
  );
}
