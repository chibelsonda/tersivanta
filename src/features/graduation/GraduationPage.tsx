import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CheckCircle2, GraduationCap, RefreshCw, Save } from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { graduationApi } from "@/features/graduation/graduationApi";
import { useWorkflowAccess } from "@/shared/api/workflowApi";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";

const nstpSchema = z.object({
  studentPublicId: z.string().min(1, "Select a student."),
  component: z.enum(["ROTC", "CWTS", "LTS"]),
  units: z.coerce.number().positive("Units must be greater than zero.").max(6),
  status: z.enum(["In progress", "Completed"]),
  notes: z.string().trim().max(500).optional(),
});

type NstpValues = z.infer<typeof nstpSchema>;

function statusClasses(status: string) {
  return status === "Eligible"
    ? "bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300"
    : "bg-amber-50 text-amber-700 dark:bg-amber-950 dark:text-amber-300";
}

export default function GraduationPage() {
  const client = useQueryClient();
  const workflow = useWorkflowAccess();
  const canDecide = workflow.data?.operations.includes("graduation.decide");
  const [success, setSuccess] = useState("");
  const overviewQuery = useQuery({
    queryKey: ["graduation-overview"],
    queryFn: graduationApi.graduationOverview,
  });
  const form = useForm<NstpValues>({
    resolver: zodResolver(nstpSchema),
    defaultValues: {
      studentPublicId: "",
      component: "CWTS",
      units: 2,
      status: "In progress",
      notes: "",
    },
  });
  const nstpMutation = useMutation({
    mutationFn: ({ studentPublicId, ...payload }: NstpValues) =>
      graduationApi.upsertNstp(studentPublicId, payload),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["graduation-overview"] });
      setSuccess("NSTP record saved.");
    },
  });
  const evaluationMutation = useMutation({
    mutationFn: graduationApi.evaluateGraduation,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["graduation-overview"] });
      setSuccess("Graduation evaluation completed.");
    },
  });
  const approvalMutation = useMutation({
    mutationFn: (studentPublicId: string) =>
      graduationApi.requestGraduationApproval(studentPublicId),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["graduation-overview"] });
      setSuccess("Graduation approval requested.");
    },
  });
  const approvalDecisionMutation = useMutation({
    mutationFn: ({
      publicId,
      decision,
    }: {
      publicId: string;
      decision: "Approved" | "Rejected";
    }) => graduationApi.decideGraduationApproval(publicId, { decision }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["graduation-overview"] });
      setSuccess("Graduation approval decision recorded.");
    },
  });
  const queryError = overviewQuery.error;
  const mutationError =
    nstpMutation.error ??
    evaluationMutation.error ??
    approvalMutation.error ??
    approvalDecisionMutation.error;
  const students = overviewQuery.data?.students ?? [];
  const eligibleCount = students.filter(
    (student) => student.evaluation?.status === "Eligible",
  ).length;
  const evaluatedCount = students.filter(
    (student) => student.evaluation,
  ).length;

  async function submit(values: NstpValues) {
    setSuccess("");
    await nstpMutation.mutateAsync(values);
  }

  async function evaluate(studentPublicId: string) {
    setSuccess("");
    await evaluationMutation.mutateAsync(studentPublicId);
  }

  return (
    <>
      <PageHeading
        eyebrow="REGISTRAR / GRADUATION"
        title="NSTP & graduation evaluation"
        description="Record current-term NSTP completion and evaluate academic unit deficiencies within your institution scope."
        actions={
          <div className="flex flex-wrap items-center gap-3">
            <span className="workflow-state">
              {overviewQuery.data?.currentTerm ?? "No current term"}
            </span>
            <span className="workflow-state">
              <CheckCircle2 size={15} /> {eligibleCount} eligible
            </span>
          </div>
        }
      />
      {workflow.error && (
        <ErrorBanner
          title="Graduation approval permissions are unavailable."
          message={workflow.error.message}
          onRetry={() => void workflow.refetch()}
        />
      )}
      {queryError && (
        <ErrorBanner
          title="Graduation data is unavailable."
          message={
            queryError instanceof Error
              ? queryError.message
              : "Connect the API to load graduation records."
          }
          onRetry={() => void overviewQuery.refetch()}
        />
      )}
      {mutationError && (
        <ErrorBanner
          title="The graduation action could not be completed."
          message={
            mutationError instanceof Error
              ? mutationError.message
              : "Review the record and try again."
          }
          onRetry={() => {
            nstpMutation.reset();
            evaluationMutation.reset();
            approvalMutation.reset();
            approvalDecisionMutation.reset();
          }}
        />
      )}
      {success && <SuccessStrip>{success}</SuccessStrip>}
      {overviewQuery.isLoading ? (
        <LoadingBlock />
      ) : (
        <div className="grid gap-5 xl:grid-cols-[minmax(280px,0.72fr)_minmax(0,1.28fr)]">
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">NSTP RECORD</p>
                <h2>Save completion details</h2>
              </div>
              <GraduationCap size={18} />
            </div>
            <form className="space-y-4" onSubmit={form.handleSubmit(submit)}>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Student
                <Select
                  className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  {...form.register("studentPublicId")}
                >
                  <option value="">Select a student</option>
                  {students.map((student) => (
                    <option
                      key={student.studentPublicId}
                      value={student.studentPublicId}
                    >
                      {student.studentNumber} · {student.studentName}
                    </option>
                  ))}
                </Select>
                {form.formState.errors.studentPublicId && (
                  <small className="form-error">
                    {form.formState.errors.studentPublicId.message}
                  </small>
                )}
              </label>
              <div className="grid gap-4 sm:grid-cols-2">
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Component
                  <Select
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                    {...form.register("component")}
                  >
                    <option value="ROTC">ROTC</option>
                    <option value="CWTS">CWTS</option>
                    <option value="LTS">LTS</option>
                  </Select>
                </label>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Units
                  <Input
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                    min="0.5"
                    max="6"
                    step="0.5"
                    type="number"
                    {...form.register("units", { valueAsNumber: true })}
                  />
                  {form.formState.errors.units && (
                    <small className="form-error">
                      {form.formState.errors.units.message}
                    </small>
                  )}
                </label>
              </div>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Status
                <Select
                  className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  {...form.register("status")}
                >
                  <option value="In progress">In progress</option>
                  <option value="Completed">Completed</option>
                </Select>
              </label>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Notes
                <Textarea
                  className="mt-2 block w-full resize-y rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition placeholder:text-slate-400 focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  rows={3}
                  placeholder="Optional completion notes"
                  {...form.register("notes")}
                />
              </label>
              <Button
                className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                disabled={nstpMutation.isPending}
                type="submit"
              >
                <Save size={15} />{" "}
                {nstpMutation.isPending ? "Saving…" : "Save NSTP record"}
              </Button>
            </form>
          </section>
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">EVALUATION QUEUE</p>
                <h2>Graduation readiness</h2>
                <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">
                  {evaluatedCount} of {students.length} active students
                  evaluated
                </p>
              </div>
              <RefreshCw size={18} />
            </div>
            <div className="space-y-3">
              {students.map((student) => {
                const evaluation = student.evaluation;
                return (
                  <article
                    className="rounded-lg border border-slate-200 p-4 dark:border-slate-700"
                    key={student.studentPublicId}
                  >
                    <div className="flex flex-wrap items-start justify-between gap-3">
                      <div>
                        <strong className="block text-sm font-semibold text-slate-800 dark:text-slate-100">
                          {student.studentName}
                        </strong>
                        <span className="mt-1 block text-xs text-slate-600 dark:text-slate-300">
                          {student.studentNumber} · {student.program} ·{" "}
                          {student.yearLevel}
                        </span>
                      </div>
                      <span
                        className={`inline-flex rounded-full px-2 py-1 text-[11px] font-semibold ${evaluation ? statusClasses(evaluation.status) : "bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-300"}`}
                      >
                        {evaluation?.status ?? "Not evaluated"}
                      </span>
                    </div>
                    <div className="mt-3 flex flex-wrap gap-2">
                      {student.nstpRecords.length ? (
                        student.nstpRecords.map((record) => (
                          <span
                            className={`rounded-full px-2 py-1 text-[11px] font-medium ${record.status === "Completed" ? "bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300" : "bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-300"}`}
                            key={record.publicId}
                          >
                            {record.component} · {record.units} units ·{" "}
                            {record.status}
                          </span>
                        ))
                      ) : (
                        <span className="text-xs text-slate-500 dark:text-slate-400">
                          No NSTP record for the current term.
                        </span>
                      )}
                    </div>
                    {evaluation && (
                      <div className="mt-3 grid gap-2 text-xs text-slate-600 dark:text-slate-300 sm:grid-cols-3">
                        <span>
                          Academic units: {evaluation.earnedUnits} /{" "}
                          {evaluation.requiredUnits}
                        </span>
                        <span>NSTP units: {evaluation.nstpUnits}</span>
                        <span>Checked {date(evaluation.evaluatedAtUtc)}</span>
                      </div>
                    )}
                    {evaluation?.deficiencies.length ? (
                      <ul className="mt-3 space-y-1 text-xs text-amber-700 dark:text-amber-300">
                        {evaluation.deficiencies.map((deficiency) => (
                          <li key={deficiency}>• {deficiency}</li>
                        ))}
                      </ul>
                    ) : null}
                    <div className="mt-3 flex flex-wrap items-center gap-2">
                      <span className="text-xs text-slate-600 dark:text-slate-300">
                        Approval: {student.approval?.status ?? "Not requested"}
                      </span>
                      {evaluation?.status === "Eligible" &&
                        (!student.approval ||
                          student.approval.status === "Rejected") && (
                          <Button
                            className="inline-flex items-center gap-2 rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:cursor-not-allowed disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                            disabled={approvalMutation.isPending}
                            onClick={() =>
                              void approvalMutation.mutateAsync(
                                student.studentPublicId,
                              )
                            }
                          >
                            Request approval
                          </Button>
                        )}
                      {canDecide && student.approval?.status === "Pending" && (
                        <>
                          <Button
                            className="inline-flex items-center gap-2 rounded-md bg-emerald-600 px-2 py-1 text-xs font-semibold text-white transition hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-60"
                            disabled={approvalDecisionMutation.isPending}
                            onClick={() =>
                              void approvalDecisionMutation.mutateAsync({
                                publicId: student.approval!.publicId,
                                decision: "Approved",
                              })
                            }
                          >
                            Approve
                          </Button>
                          <Button
                            className="inline-flex items-center gap-2 rounded-md px-2 py-1 text-xs font-semibold text-rose-600 transition hover:bg-rose-50 disabled:cursor-not-allowed disabled:opacity-60 dark:text-rose-300 dark:hover:bg-rose-950"
                            disabled={approvalDecisionMutation.isPending}
                            onClick={() =>
                              void approvalDecisionMutation.mutateAsync({
                                publicId: student.approval!.publicId,
                                decision: "Rejected",
                              })
                            }
                          >
                            Reject
                          </Button>
                        </>
                      )}
                    </div>
                    <Button
                      className="mt-3 inline-flex items-center gap-2 rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:cursor-not-allowed disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                      disabled={evaluationMutation.isPending}
                      onClick={() => void evaluate(student.studentPublicId)}
                    >
                      <RefreshCw size={13} /> Evaluate now
                    </Button>
                  </article>
                );
              })}
              {!students.length && (
                <div className="flex flex-col items-center justify-center gap-2 px-4 py-10 text-center text-slate-500 dark:text-slate-400">
                  <GraduationCap size={26} />
                  <h3>No active students</h3>
                  <p>Student records will appear here when available.</p>
                </div>
              )}
            </div>
          </section>
        </div>
      )}
    </>
  );
}
