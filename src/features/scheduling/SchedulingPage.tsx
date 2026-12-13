import SchedulingSetup from "@/features/scheduling/SchedulingSetup";
import { getAuthenticatedUser } from "@/shared/api/client";
import { useState } from "react";
import { CalendarDays, Check, Clock3, MapPin, UserRound } from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { ScheduledOffering } from "@/services/api";
import { schedulingApi } from "@/features/scheduling/schedulingApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";

function displayTime(value: string | null) {
  return value
    ? new Date(`1970-01-01T${value}`).toLocaleTimeString([], {
        hour: "numeric",
        minute: "2-digit",
      })
    : "Not scheduled";
}
export default function SchedulingPage() {
  const client = useQueryClient();
  const canManage = ["admin", "registrar", "scheduler"].includes(
    getAuthenticatedUser()?.role ?? "",
  );
  const query = useQuery({
    queryKey: ["scheduling-offerings"],
    queryFn: schedulingApi.schedulingOfferings,
  });
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState({
    meetingDays: "",
    startTime: "",
    endTime: "",
    roomCode: "",
    instructorName: "",
  });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const selected = query.data?.offerings.find(
    (item) => item.publicId === selectedId,
  );
  function edit(item: ScheduledOffering) {
    setSelectedId(item.publicId);
    setForm({
      meetingDays: item.meetingDays,
      startTime: item.startTime?.slice(0, 5) ?? "",
      endTime: item.endTime?.slice(0, 5) ?? "",
      roomCode: item.roomCode,
      instructorName: item.instructorName,
    });
    setError("");
    setSuccess("");
  }
  async function save() {
    if (!selectedId) return;
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await schedulingApi.updateOfferingSchedule(selectedId, {
        ...form,
        startTime: `${form.startTime}:00`,
        endTime: `${form.endTime}:00`,
      });
      await client.invalidateQueries({ queryKey: ["scheduling-offerings"] });
      setSuccess("Schedule saved.");
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "The schedule could not be saved.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        eyebrow="SCHEDULING"
        title="Class schedule"
        description="Publish section meeting times with server-side room and instructor conflict checks."
        actions={
          query.data?.term && (
            <span className="workflow-state">
              <span className="live-dot" />
              {query.data.term.label}
            </span>
          )
        }
      />
      {canManage && <SchedulingSetup />}
      {query.isError ? (
        <ErrorBanner
          title="Scheduling data is unavailable."
          message="Connect the institution API to load current class offerings."
          onRetry={() => query.refetch()}
        />
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : (
        query.data && (
          <>
            <div>
              {success && (
                <div className="success-strip">
                  <Check size={16} /> {success}
                </div>
              )}
              {error && (
                <ErrorBanner
                  title="Schedule could not be saved."
                  message={error}
                  onRetry={() => setError("")}
                />
              )}
            </div>
            <section className="scheduling-layout">
              <div className="table-card schedule-table">
                <div className="schedule-table-heading">
                  <div>
                    <p className="eyebrow">CURRENT OFFERINGS</p>
                    <h2>{query.data.offerings.length} sections</h2>
                  </div>
                  <span className="toolbar-count">
                    Select a row to edit its schedule
                  </span>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Subject</th>
                      <th>Section</th>
                      <th>Meeting</th>
                      <th>Room</th>
                      <th>Instructor</th>
                      <th>Seats</th>
                      <th />
                    </tr>
                  </thead>
                  <tbody>
                    {query.data.offerings.map((offering) => (
                      <tr
                        key={offering.publicId}
                        className={
                          selectedId === offering.publicId ? "selected-row" : ""
                        }
                        onClick={canManage ? () => edit(offering) : undefined}
                      >
                        <td>
                          <strong>{offering.subjectCode}</strong>
                          <small>
                            {offering.subjectTitle} · {offering.units} units
                          </small>
                        </td>
                        <td>{offering.section}</td>
                        <td>
                          <strong>{offering.meetingDays}</strong>
                          <small>
                            {displayTime(offering.startTime)}–
                            {displayTime(offering.endTime)}
                          </small>
                        </td>
                        <td>
                          <span className="schedule-detail">
                            <MapPin size={13} />{" "}
                            {offering.roomCode || "Unassigned"}
                          </span>
                        </td>
                        <td>
                          <span className="schedule-detail">
                            <UserRound size={13} />{" "}
                            {offering.instructorName || "Unassigned"}
                          </span>
                        </td>
                        <td>
                          <span className="status">
                            {offering.availableSeats} / {offering.capacity}
                          </span>
                        </td>
                        <td>
                          <Button
                            className="row-action"
                            hidden={!canManage}
                            onClick={(event) => {
                              event.stopPropagation();
                              if (canManage) edit(offering);
                            }}
                          >
                            Edit
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <aside className="panel schedule-editor">
                <div className="panel-heading">
                  <div>
                    <p className="eyebrow">SCHEDULE EDITOR</p>
                    <h2>{selected?.section ?? "Select a section"}</h2>
                  </div>
                  <CalendarDays size={18} />
                </div>
                {selected ? (
                  <>
                    <p className="editor-subject">
                      {selected.subjectCode} · {selected.subjectTitle}
                    </p>
                    {(
                      [
                        "meetingDays",
                        "startTime",
                        "endTime",
                        "roomCode",
                        "instructorName",
                      ] as const
                    ).map((field) => (
                      <label key={field} className="form-label compact-label">
                        {field === "meetingDays"
                          ? "Meeting days"
                          : field === "startTime"
                            ? "Starts"
                            : field === "endTime"
                              ? "Ends"
                              : field === "roomCode"
                                ? "Room"
                                : "Instructor"}
                        <Input
                          value={form[field]}
                          type={field.includes("Time") ? "time" : "text"}
                          onChange={(event) =>
                            setForm({ ...form, [field]: event.target.value })
                          }
                        />
                      </label>
                    ))}
                    <div className="editor-note">
                      <Clock3 size={15} />
                      <span>
                        Overlapping room or instructor assignments are rejected
                        by the API.
                      </span>
                    </div>
                    <div className="editor-actions">
                      <Button
                        className="button secondary"
                        disabled={busy}
                        onClick={() => setSelectedId("")}
                      >
                        Cancel
                      </Button>
                      <Button
                        className="button primary"
                        disabled={busy}
                        onClick={save}
                      >
                        {busy ? "Saving…" : "Save schedule"}
                      </Button>
                    </div>
                  </>
                ) : (
                  <div className="profile-empty">
                    <CalendarDays size={20} />
                    <span>Choose a section to update its meeting pattern.</span>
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
