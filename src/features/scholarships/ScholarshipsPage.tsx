import { useWorkflowAccess } from "@/shared/api/workflowApi";
import ScholarshipSetup from "@/features/scholarships/ScholarshipSetup";
import { useState } from "react";
import { Award, Check, HandCoins, ShieldCheck, Users } from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { ScholarshipApplication } from "@/services/api";
import { scholarshipsApi } from "@/features/scholarships/scholarshipsApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date, money } from "@/shared/utils/format";

export default function ScholarshipsPage() {
  const client = useQueryClient();
  const workflow = useWorkflowAccess();
  const canAllocate = workflow.data?.operations.includes(
    "scholarships.allocate",
  );
  const canDecide = workflow.data?.operations.includes("scholarships.decide");
  const query = useQuery({
    queryKey: ["scholarship-overview"],
    queryFn: scholarshipsApi.scholarshipOverview,
  });
  const [selectedId, setSelectedId] = useState("");
  const [decision, setDecision] = useState<"Approved" | "Rejected">("Approved");
  const [award, setAward] = useState("");
  const [reason, setReason] = useState("");
  const [allocationAmount, setAllocationAmount] = useState("");
  const [allocationType, setAllocationType] = useState<"Tuition" | "Stipend">(
    "Tuition",
  );
  const [allocationReference, setAllocationReference] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const selected = query.data?.applications.find(
    (item) => item.publicId === selectedId,
  );
  const pending =
    query.data?.applications.filter((item) => item.status === "Submitted")
      .length ?? 0;
  const approved =
    query.data?.applications.filter((item) => item.status === "Approved")
      .length ?? 0;
  const awarded =
    query.data?.applications.reduce(
      (sum, item) => sum + (item.awardAmount ?? 0),
      0,
    ) ?? 0;
  function select(item: ScholarshipApplication) {
    setSelectedId(item.publicId);
    setDecision(item.status === "Rejected" ? "Rejected" : "Approved");
    setAward(item.awardAmount?.toFixed(2) ?? "");
    setReason(item.decisionReason ?? "");
    setAllocationAmount(
      item.remainingAmount > 0 ? item.remainingAmount.toFixed(2) : "",
    );
    setAllocationType("Tuition");
    setAllocationReference("");
    setError("");
    setSuccess("");
  }
  async function decide() {
    if (!selected) return;
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await scholarshipsApi.decideScholarshipApplication(selected.publicId, {
        decision,
        ...(decision === "Approved" ? { awardAmount: Number(award) } : {}),
        ...(reason.trim() ? { reason: reason.trim() } : {}),
      });
      await client.invalidateQueries({ queryKey: ["scholarship-overview"] });
      setSuccess(
        decision === "Approved"
          ? "Scholarship award approved."
          : "Scholarship application rejected.",
      );
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The scholarship decision could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }
  async function allocate() {
    if (!selected) return;
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await scholarshipsApi.allocateScholarship(selected.publicId, {
        amount: Number(allocationAmount),
        allocationType,
        reference: allocationReference,
        idempotencyKey: `allocation-${selected.publicId}-${allocationReference.trim()}`,
      });
      await client.invalidateQueries({ queryKey: ["scholarship-overview"] });
      setSuccess("Scholarship allocation recorded.");
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The scholarship allocation could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        eyebrow="STUDENT AID"
        title="Scholarship review"
        description="Review aid applications against confirmed enrollment and configured award policies."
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
          title="Scholarship permissions are unavailable."
          message={workflow.error.message}
          onRetry={() => void workflow.refetch()}
        />
      )}
      {query.data?.term && (
        <ScholarshipSetup
          term={query.data.term.publicId}
          programs={query.data.programs}
        />
      )}
      {query.isError ? (
        <ErrorBanner
          title="Scholarship data is unavailable."
          message="Connect the institution API to load the review queue."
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
                  title="Decision could not be completed."
                  message={error}
                  onRetry={() => setError("")}
                />
              )}
            </>
            <div className="scholarship-summary">
              <div>
                <span>Programs</span>
                <strong>{query.data.programs.length}</strong>
              </div>
              <div>
                <span>Awaiting review</span>
                <strong className="warning-value">{pending}</strong>
              </div>
              <div>
                <span>Approved</span>
                <strong className="positive-value">{approved}</strong>
              </div>
              <div>
                <span>Approved value</span>
                <strong>{money(awarded)}</strong>
              </div>
            </div>
            <section className="scholarship-programs">
              <div className="section-heading">
                <div>
                  <p className="eyebrow">CONFIGURED PROGRAMS</p>
                  <h2>Eligibility and award policies</h2>
                </div>
                <span className="toolbar-count">
                  Institution-scoped policies
                </span>
              </div>
              <div className="program-grid">
                {query.data.programs.map((program) => (
                  <article key={program.publicId} className="program-card">
                    <div className="program-icon">
                      <Award size={18} />
                    </div>
                    <div className="program-card-copy">
                      <span>{program.code}</span>
                      <h3>{program.name}</h3>
                      <p>{program.benefitDescription}</p>
                    </div>
                    <div className="program-card-meta">
                      <span>Maximum award</span>
                      <strong>{money(program.maxAward)}</strong>
                      <small>
                        {program.allowStacking
                          ? "May stack with other awards"
                          : "Does not stack with other awards"}
                      </small>
                    </div>
                  </article>
                ))}
              </div>
            </section>
            <section className="scholarship-layout">
              <div className="table-card scholarship-table">
                <div className="schedule-table-heading">
                  <div>
                    <p className="eyebrow">REVIEW QUEUE</p>
                    <h2>{query.data.applications.length} applications</h2>
                  </div>
                  <span className="toolbar-count">
                    Select an application to decide
                  </span>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Student</th>
                      <th>Scholarship</th>
                      <th>Applied</th>
                      <th>Status</th>
                      <th>Award</th>
                    </tr>
                  </thead>
                  <tbody>
                    {query.data.applications.map((item) => (
                      <tr
                        key={item.publicId}
                        className={
                          selectedId === item.publicId ? "selected-row" : ""
                        }
                        onClick={() => select(item)}
                      >
                        <td>
                          <strong>{item.studentName}</strong>
                          <small>
                            {item.studentNumber} · {item.program}
                          </small>
                        </td>
                        <td>{item.scholarshipProgram}</td>
                        <td>{date(item.appliedAt)}</td>
                        <td>
                          <span
                            className={`status ${item.status === "Submitted" ? "pending" : item.status === "Approved" ? "approved" : ""}`}
                          >
                            {item.status}
                          </span>
                        </td>
                        <td>
                          {item.awardAmount === null
                            ? "—"
                            : money(item.awardAmount)}
                        </td>
                      </tr>
                    ))}
                    {query.data.applications.length === 0 && (
                      <tr>
                        <td colSpan={5} className="empty-table">
                          No scholarship applications are waiting for review.
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
              <aside className="panel scholarship-editor">
                <div className="panel-heading">
                  <div>
                    <p className="eyebrow">DECISION WORKSPACE</p>
                    <h2>{selected?.studentName ?? "Select an application"}</h2>
                  </div>
                  <ShieldCheck size={19} />
                </div>
                {selected ? (
                  <>
                    <div className="scholarship-applicant">
                      <Users size={16} />
                      <div>
                        <strong>{selected.studentNumber}</strong>
                        <span>{selected.program}</span>
                      </div>
                      <span
                        className={`status ${selected.status === "Submitted" ? "pending" : selected.status === "Approved" ? "approved" : ""}`}
                      >
                        {selected.status}
                      </span>
                    </div>
                    <div className="detail-grid">
                      <div>
                        <span>Scholarship</span>
                        <strong>{selected.scholarshipProgram}</strong>
                      </div>
                      <div>
                        <span>Applied</span>
                        <strong>{date(selected.appliedAt)}</strong>
                      </div>
                      <div>
                        <span>Enrollment</span>
                        <strong>
                          {selected.hasConfirmedEnrollment
                            ? "Confirmed"
                            : "Not confirmed"}
                        </strong>
                      </div>
                      <div>
                        <span>Existing award</span>
                        <strong>
                          {selected.awardAmount === null
                            ? "None"
                            : money(selected.awardAmount)}
                        </strong>
                      </div>
                      <div>
                        <span>Allocated</span>
                        <strong>{money(selected.allocatedAmount)}</strong>
                      </div>
                      <div>
                        <span>Remaining</span>
                        <strong>{money(selected.remainingAmount)}</strong>
                      </div>
                    </div>
                    {canDecide && (
                      <div className="decision-section">
                        <p className="eyebrow">REVIEW DECISION</p>
                        <h3>Record an outcome</h3>
                        <div className="decision-toggle">
                          <Button
                            className={decision === "Approved" ? "active" : ""}
                            onClick={() => setDecision("Approved")}
                          >
                            Approve
                          </Button>
                          <Button
                            className={decision === "Rejected" ? "active" : ""}
                            onClick={() => setDecision("Rejected")}
                          >
                            Reject
                          </Button>
                        </div>
                        {decision === "Approved" && (
                          <label className="compact-label">
                            Award amount
                            <Input
                              value={award}
                              type="number"
                              min="0.01"
                              step="0.01"
                              placeholder="Enter amount in PHP"
                              onChange={(event) => setAward(event.target.value)}
                            />
                          </label>
                        )}
                        <label className="compact-label">
                          {decision === "Approved"
                            ? "Decision note (optional)"
                            : "Reason for rejection"}
                          <Textarea
                            value={reason}
                            placeholder={
                              decision === "Approved"
                                ? "Add context for the award decision"
                                : "Explain why this application was rejected"
                            }
                            onChange={(event) => setReason(event.target.value)}
                          />
                        </label>
                        <Button
                          className="button primary full-width"
                          disabled={
                            busy ||
                            selected.status !== "Submitted" ||
                            !selected.hasConfirmedEnrollment
                          }
                          onClick={decide}
                        >
                          <HandCoins size={15} />
                          {busy ? "Saving decision…" : "Save decision"}
                        </Button>
                        {!selected.hasConfirmedEnrollment && (
                          <small className="decision-hint">
                            A confirmed enrollment is required before an award
                            can be recorded.
                          </small>
                        )}
                      </div>
                    )}
                    {canAllocate &&
                      selected.status === "Approved" &&
                      selected.remainingAmount > 0 && (
                        <div className="decision-section">
                          <p className="eyebrow">AWARD ALLOCATION</p>
                          <h3>Apply approved aid</h3>
                          <label className="compact-label">
                            Amount
                            <Input
                              value={allocationAmount}
                              type="number"
                              min="0.01"
                              max={selected.remainingAmount}
                              step="0.01"
                              onChange={(event) =>
                                setAllocationAmount(event.target.value)
                              }
                            />
                          </label>
                          <label className="compact-label">
                            Allocation type
                            <Select
                              value={allocationType}
                              onChange={(event) =>
                                setAllocationType(
                                  event.target.value as "Tuition" | "Stipend",
                                )
                              }
                            >
                              <option value="Tuition">Tuition credit</option>
                              <option value="Stipend">Student stipend</option>
                            </Select>
                          </label>
                          <label className="compact-label">
                            Reference
                            <Input
                              value={allocationReference}
                              placeholder="TES-2026-0001"
                              maxLength={120}
                              onChange={(event) =>
                                setAllocationReference(event.target.value)
                              }
                            />
                          </label>
                          <Button
                            className="button secondary full-width"
                            disabled={
                              busy ||
                              !allocationReference.trim() ||
                              Number(allocationAmount) <= 0
                            }
                            onClick={allocate}
                          >
                            <HandCoins size={15} /> Record allocation
                          </Button>
                          <small className="decision-hint">
                            Tuition allocations are posted as auditable credits
                            in the student finance ledger.
                          </small>
                        </div>
                      )}
                  </>
                ) : (
                  <div className="scholarship-empty">
                    <Award size={23} />
                    <p>
                      Select an application to review its enrollment status and
                      record an outcome.
                    </p>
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
