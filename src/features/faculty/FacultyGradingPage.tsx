import { getAuthenticatedUser } from "@/shared/api/client";
import { useWorkflowAccess } from "@/shared/api/workflowApi";
import { useState } from "react";
import {
  Check,
  ClipboardCheck,
  GraduationCap,
  Save,
  UserRound,
} from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { type GradebookStudent, type GradingOffering } from "@/services/api";
import { facultyApi } from "@/features/faculty/facultyApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";

export default function FacultyGradingPage() {
  const client = useQueryClient();
  const canAssign = ["admin", "registrar"].includes(
    getAuthenticatedUser()?.role ?? "",
  );
  const workflow = useWorkflowAccess();
  const canApprove = workflow.data?.operations.includes("grading.approve");
  const canPublish = workflow.data?.operations.includes("grading.publish");
  const canDecideCorrection = workflow.data?.operations.includes(
    "grading.decide_correction",
  );
  const query = useQuery({
    queryKey: ["grading-overview"],
    queryFn: facultyApi.gradingOverview,
  });
  const [selectedId, setSelectedId] = useState("");
  const [faculty, setFaculty] = useState("");
  const [grades, setGrades] = useState<Record<string, string>>({});
  const [remarks, setRemarks] = useState<Record<string, string>>({});
  const [correctionStudentId, setCorrectionStudentId] = useState("");
  const [correctionGrade, setCorrectionGrade] = useState("");
  const [correctionReason, setCorrectionReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [saving, setSaving] = useState("");
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const selected = query.data?.offerings.find(
    (item) => item.publicId === selectedId,
  );
  const published =
    query.data?.offerings.filter((item) => item.gradeStatus === "Published")
      .length ?? 0;
  const review =
    query.data?.offerings.filter(
      (item) =>
        item.gradeStatus === "Submitted" || item.gradeStatus === "Approved",
    ).length ?? 0;
  function choose(offering: GradingOffering) {
    setSelectedId(offering.publicId);
    setFaculty(offering.facultyPublicId ?? "");
    setGrades(
      Object.fromEntries(
        offering.students.map((student) => [
          student.studentPublicId,
          student.grade === null ? "" : String(student.grade),
        ]),
      ),
    );
    setRemarks(
      Object.fromEntries(
        offering.students.map((student) => [
          student.studentPublicId,
          student.remarks,
        ]),
      ),
    );
    setError("");
    setSuccess("");
    setCorrectionStudentId("");
    setCorrectionReason("");
  }
  async function refresh() {
    await client.invalidateQueries({ queryKey: ["grading-overview"] });
  }
  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await action();
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The grading action could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function assign() {
    if (!selected || !faculty) return;
    await run(async () => {
      await facultyApi.assignFaculty(selected.publicId, faculty);
      await refresh();
      setSuccess("Faculty assignment updated.");
    });
  }
  async function saveGrade(student: GradebookStudent) {
    if (!selected || !grades[student.studentPublicId]) return;
    setSaving(student.studentPublicId);
    setError("");
    try {
      await facultyApi.saveGrade(selected.publicId, student.studentPublicId, {
        grade: Number(grades[student.studentPublicId]),
        remarks: remarks[student.studentPublicId] ?? "",
      });
      await refresh();
      setSuccess(`Grade saved for ${student.studentName}.`);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "The grade could not be saved.",
      );
    } finally {
      setSaving("");
    }
  }
  async function transition(action: "submit" | "approve" | "publish") {
    if (!selected) return;
    await run(async () => {
      if (action === "submit") await facultyApi.submitGrades(selected.publicId);
      if (action === "approve")
        await facultyApi.approveGrades(selected.publicId);
      if (action === "publish")
        await facultyApi.publishGrades(selected.publicId);
      await refresh();
      setSuccess(
        action === "submit"
          ? "Grades submitted for review."
          : action === "approve"
            ? "Grades approved."
            : "Grades published to the academic record.",
      );
    });
  }
  async function submitCorrection() {
    if (!selected || !correctionStudentId) return;
    await run(async () => {
      await facultyApi.createGradeCorrection(
        selected.publicId,
        correctionStudentId,
        {
          proposedGrade: Number(correctionGrade),
          reason: correctionReason,
        },
      );
      await refresh();
      setCorrectionStudentId("");
      setCorrectionReason("");
      setSuccess("Grade correction submitted for registrar review.");
    });
  }
  const statusClass = (status: string) =>
    status === "Published" || status === "Approved"
      ? "approved"
      : status === "Submitted"
        ? "pending"
        : "";
  return (
    <>
      <PageHeading
        eyebrow="ACADEMIC OPERATIONS"
        title="Faculty & grading"
        description="Assign teaching loads, maintain gradebooks, and move final grades through approval and release."
        actions={
          query.data?.term && (
            <span className="workflow-state">
              <span className="live-dot" />
              {query.data.term.label}
            </span>
          )
        }
      />
      {workflow.error && (
        <ErrorBanner
          title="Grading permissions are unavailable."
          message={workflow.error.message}
          onRetry={() => void workflow.refetch()}
        />
      )}
      {query.isError ? (
        <ErrorBanner
          title="Grading data is unavailable."
          message="Connect the institution API to load faculty and current-term gradebooks."
          onRetry={() => query.refetch()}
        />
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : (
        query.data && (
          <>
            <>
              {success && (
                <div className="success-strip">
                  <Check size={16} /> {success}
                </div>
              )}
              {error && (
                <ErrorBanner
                  title="Grading action could not be completed."
                  message={error}
                  onRetry={() => setError("")}
                />
              )}
            </>
            <div className="grading-summary">
              <div>
                <span>Faculty</span>
                <strong>{query.data.faculty.length}</strong>
              </div>
              <div>
                <span>Current sections</span>
                <strong>{query.data.offerings.length}</strong>
              </div>
              <div>
                <span>In review</span>
                <strong className="warning-value">{review}</strong>
              </div>
              <div>
                <span>Published</span>
                <strong className="positive-value">{published}</strong>
              </div>
            </div>
            {query.data.corrections.length > 0 && (
              <section className="table-card">
                <div className="schedule-table-heading">
                  <div>
                    <p className="eyebrow">GRADE CORRECTIONS</p>
                    <h2>{query.data.corrections.length} requests</h2>
                  </div>
                  <span className="toolbar-count">
                    Published-grade changes require registrar approval
                  </span>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Student</th>
                      <th>Subject</th>
                      <th>Change</th>
                      <th>Reason</th>
                      <th>Action</th>
                    </tr>
                  </thead>
                  <tbody>
                    {query.data.corrections.map((correction) => (
                      <tr key={correction.publicId}>
                        <td>{correction.studentName}</td>
                        <td>{correction.subjectCode}</td>
                        <td>
                          {correction.currentGrade} → {correction.proposedGrade}
                        </td>
                        <td>{correction.reason}</td>
                        <td>
                          {canDecideCorrection &&
                          correction.status === "Pending" ? (
                            <div className="decision-toggle">
                              <Button
                                className="active"
                                disabled={busy}
                                onClick={() =>
                                  run(async () => {
                                    await facultyApi.decideGradeCorrection(
                                      correction.publicId,
                                      { decision: "Approved" },
                                    );
                                    await refresh();
                                    setSuccess("Grade correction approved.");
                                  })
                                }
                              >
                                Approve
                              </Button>
                              <Button
                                disabled={busy}
                                onClick={() =>
                                  run(async () => {
                                    await facultyApi.decideGradeCorrection(
                                      correction.publicId,
                                      { decision: "Rejected" },
                                    );
                                    await refresh();
                                    setSuccess("Grade correction rejected.");
                                  })
                                }
                              >
                                Reject
                              </Button>
                            </div>
                          ) : (
                            <span
                              className={`status ${statusClass(correction.status)}`}
                            >
                              {correction.status}
                            </span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </section>
            )}
            <section className="grading-layout">
              <div className="table-card grading-table">
                <div className="schedule-table-heading">
                  <div>
                    <p className="eyebrow">TEACHING LOADS</p>
                    <h2>{query.data.offerings.length} sections</h2>
                  </div>
                  <span className="toolbar-count">
                    Select a section to open its gradebook
                  </span>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Subject</th>
                      <th>Section</th>
                      <th>Faculty</th>
                      <th>Students</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {query.data.offerings.map((offering) => (
                      <tr
                        key={offering.publicId}
                        className={
                          selectedId === offering.publicId ? "selected-row" : ""
                        }
                        onClick={() => choose(offering)}
                      >
                        <td>
                          <strong>{offering.subjectCode}</strong>
                          <small>{offering.subjectTitle}</small>
                        </td>
                        <td>{offering.section}</td>
                        <td>
                          <span className="faculty-cell">
                            <UserRound size={13} />
                            {offering.facultyName}
                          </span>
                        </td>
                        <td>{offering.students.length}</td>
                        <td>
                          <span
                            className={`status ${statusClass(offering.gradeStatus)}`}
                          >
                            {offering.gradeStatus}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <aside className="panel grading-editor">
                <div className="panel-heading">
                  <div>
                    <p className="eyebrow">GRADEBOOK</p>
                    <h2>{selected?.section ?? "Select a section"}</h2>
                  </div>
                  <ClipboardCheck size={19} />
                </div>
                {selected ? (
                  <>
                    <p className="editor-subject">
                      {selected.subjectCode} · {selected.subjectTitle}
                    </p>
                    {canAssign && (
                      <div className="faculty-assignment">
                        <label className="form-label compact-label">
                          Assigned faculty
                          <Select
                            value={faculty}
                            onChange={(event) => setFaculty(event.target.value)}
                          >
                            <option value="">Select faculty</option>
                            {query.data.faculty.map((member) => (
                              <option
                                key={member.publicId}
                                value={member.publicId}
                              >
                                {member.displayName} · {member.department}
                                {` · ${member.assignedUnits}/${member.workloadLimitUnits} units`}
                              </option>
                            ))}
                          </Select>
                        </label>
                        <Button
                          className="button secondary compact-button"
                          disabled={busy || !faculty}
                          onClick={assign}
                        >
                          <Save size={14} /> Assign
                        </Button>
                      </div>
                    )}
                    <div className="gradebook-heading">
                      <div>
                        <p className="eyebrow">STUDENT GRADES</p>
                        <h3>{selected.students.length} enrolled</h3>
                      </div>
                      <span
                        className={`status ${statusClass(selected.gradeStatus)}`}
                      >
                        {selected.gradeStatus}
                      </span>
                    </div>
                    {selected.students.length ? (
                      <div className="gradebook-list">
                        {selected.students.map((student) => (
                          <div
                            key={student.studentPublicId}
                            className="grade-row"
                          >
                            <div className="grade-student">
                              <strong>{student.studentName}</strong>
                              <small>{student.studentNumber}</small>
                            </div>
                            <Input
                              value={grades[student.studentPublicId] ?? ""}
                              type="number"
                              min="0"
                              max="100"
                              step="0.01"
                              aria-label="Grade"
                              placeholder="—"
                              onChange={(event) =>
                                setGrades({
                                  ...grades,
                                  [student.studentPublicId]: event.target.value,
                                })
                              }
                            />
                            <Button
                              className="row-action"
                              disabled={
                                busy ||
                                saving === student.studentPublicId ||
                                selected.gradeStatus !== "Draft"
                              }
                              onClick={() => saveGrade(student)}
                            >
                              {saving === student.studentPublicId
                                ? "Saving…"
                                : "Save"}
                            </Button>
                            {selected.gradeStatus === "Published" && (
                              <Button
                                className="row-action"
                                disabled={busy}
                                onClick={() => {
                                  setCorrectionStudentId(
                                    student.studentPublicId,
                                  );
                                  setCorrectionGrade(
                                    String(student.grade ?? ""),
                                  );
                                  setCorrectionReason("");
                                }}
                              >
                                Correct
                              </Button>
                            )}
                            <Input
                              className="grade-remarks"
                              value={remarks[student.studentPublicId] ?? ""}
                              placeholder="Remarks"
                              aria-label="Remarks"
                              onChange={(event) =>
                                setRemarks({
                                  ...remarks,
                                  [student.studentPublicId]: event.target.value,
                                })
                              }
                            />
                          </div>
                        ))}
                      </div>
                    ) : (
                      <div className="profile-empty">
                        <GraduationCap size={20} />
                        <span>
                          Confirmed students will appear here for grading.
                        </span>
                      </div>
                    )}
                    {selected.gradeStatus === "Published" &&
                      correctionStudentId && (
                        <div className="decision-section">
                          <p className="eyebrow">CORRECTION REQUEST</p>
                          <h3>
                            {selected.students.find(
                              (student) =>
                                student.studentPublicId === correctionStudentId,
                            )?.studentName ?? "Published grade"}
                          </h3>
                          <label className="compact-label">
                            Proposed grade
                            <Input
                              value={correctionGrade}
                              type="number"
                              min="0"
                              max="100"
                              step="0.01"
                              onChange={(event) =>
                                setCorrectionGrade(event.target.value)
                              }
                            />
                          </label>
                          <label className="compact-label">
                            Reason
                            <Textarea
                              value={correctionReason}
                              placeholder="Explain the published-grade correction"
                              onChange={(event) =>
                                setCorrectionReason(event.target.value)
                              }
                            />
                          </label>
                          <Button
                            className="button secondary full-width"
                            disabled={
                              busy ||
                              !correctionReason.trim() ||
                              Number(correctionGrade) < 0 ||
                              Number(correctionGrade) > 100
                            }
                            onClick={submitCorrection}
                          >
                            Submit correction request
                          </Button>
                        </div>
                      )}
                    <div className="grading-actions">
                      {selected.gradeStatus === "Draft" && (
                        <Button
                          className="button primary"
                          disabled={busy || !selected.students.length}
                          onClick={() => transition("submit")}
                        >
                          Submit for review
                        </Button>
                      )}
                      {canApprove && selected.gradeStatus === "Submitted" && (
                        <Button
                          className="button primary"
                          disabled={busy}
                          onClick={() => transition("approve")}
                        >
                          Approve grades
                        </Button>
                      )}
                      {canPublish && selected.gradeStatus === "Approved" && (
                        <Button
                          className="button primary"
                          disabled={busy}
                          onClick={() => transition("publish")}
                        >
                          Publish grades
                        </Button>
                      )}
                      {selected.gradeStatus === "Published" && (
                        <span className="published-note">
                          <Check size={14} /> Published and locked
                        </span>
                      )}
                    </div>
                  </>
                ) : (
                  <div className="profile-empty">
                    <ClipboardCheck size={20} />
                    <span>
                      Choose a section to assign faculty and manage its
                      gradebook.
                    </span>
                  </div>
                )}
              </aside>
            </section>
          </>
        )
      )}
    </>
  );
}
