import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ClipboardCheck,
  Headphones,
  Megaphone,
  Send,
  ShieldCheck,
} from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { servicesApi } from "@/features/services/servicesApi";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";

const serviceSchema = z.object({
  studentPublicId: z.string().min(1, "Select a student."),
  serviceType: z.string().trim().min(1, "Enter a service type.").max(80),
  description: z.string().trim().min(1, "Describe the request.").max(500),
});
const clearanceSchema = z.object({
  studentPublicId: z.string().min(1, "Select a student."),
  office: z.string().trim().min(1, "Enter an office.").max(80),
  notes: z.string().trim().max(500).optional(),
});
const announcementSchema = z.object({
  title: z.string().trim().min(1, "Enter a title.").max(120),
  message: z.string().trim().min(1, "Enter a message.").max(2000),
  audience: z.enum(["All students", "Faculty", "Staff"]),
  expiresAtUtc: z.string().optional(),
});

type ServiceValues = z.infer<typeof serviceSchema>;
type ClearanceValues = z.infer<typeof clearanceSchema>;
type AnnouncementValues = z.infer<typeof announcementSchema>;

function requestStatusClasses(status: string) {
  if (status === "Completed" || status === "Cleared") {
    return "bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300";
  }
  if (status === "Rejected") {
    return "bg-rose-50 text-rose-700 dark:bg-rose-950 dark:text-rose-300";
  }
  return "bg-amber-50 text-amber-700 dark:bg-amber-950 dark:text-amber-300";
}

export default function ServicesPage() {
  const client = useQueryClient();
  const [success, setSuccess] = useState("");
  const overviewQuery = useQuery({
    queryKey: ["services-overview"],
    queryFn: servicesApi.servicesOverview,
  });
  const requestForm = useForm<ServiceValues>({
    resolver: zodResolver(serviceSchema),
    defaultValues: {
      studentPublicId: "",
      serviceType: "Registrar",
      description: "",
    },
  });
  const clearanceForm = useForm<ClearanceValues>({
    resolver: zodResolver(clearanceSchema),
    defaultValues: { studentPublicId: "", office: "Finance", notes: "" },
  });
  const announcementForm = useForm<AnnouncementValues>({
    resolver: zodResolver(announcementSchema),
    defaultValues: {
      title: "",
      message: "",
      audience: "All students",
      expiresAtUtc: "",
    },
  });
  const createRequestMutation = useMutation({
    mutationFn: servicesApi.createServiceRequest,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      requestForm.reset({
        studentPublicId: "",
        serviceType: "Registrar",
        description: "",
      });
      setSuccess("Service request created.");
    },
  });
  const updateRequestMutation = useMutation({
    mutationFn: ({ publicId, status }: { publicId: string; status: string }) =>
      servicesApi.updateServiceRequest(publicId, { status }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      setSuccess("Service request updated.");
    },
  });
  const createClearanceMutation = useMutation({
    mutationFn: servicesApi.createClearance,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      clearanceForm.reset({
        studentPublicId: "",
        office: "Finance",
        notes: "",
      });
      setSuccess("Clearance request created.");
    },
  });
  const clearMutation = useMutation({
    mutationFn: (publicId: string) => servicesApi.clearClearance(publicId),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      setSuccess("Clearance marked as cleared.");
    },
  });
  const createAnnouncementMutation = useMutation({
    mutationFn: servicesApi.createServiceAnnouncement,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      announcementForm.reset({
        title: "",
        message: "",
        audience: "All students",
        expiresAtUtc: "",
      });
      setSuccess("Announcement saved as draft.");
    },
  });
  const publishAnnouncementMutation = useMutation({
    mutationFn: servicesApi.publishServiceAnnouncement,
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["services-overview"] });
      setSuccess("Announcement published.");
    },
  });
  const queryError = overviewQuery.error;
  const mutationError =
    createRequestMutation.error ??
    updateRequestMutation.error ??
    createClearanceMutation.error ??
    clearMutation.error ??
    createAnnouncementMutation.error ??
    publishAnnouncementMutation.error;
  const requests = overviewQuery.data?.requests ?? [];
  const clearances = overviewQuery.data?.clearances ?? [];

  async function submitRequest(values: ServiceValues) {
    setSuccess("");
    await createRequestMutation.mutateAsync(values);
  }

  async function submitClearance(values: ClearanceValues) {
    setSuccess("");
    await createClearanceMutation.mutateAsync(values);
  }

  async function submitAnnouncement(values: AnnouncementValues) {
    setSuccess("");
    await createAnnouncementMutation.mutateAsync({
      ...values,
      ...(values.expiresAtUtc
        ? { expiresAtUtc: new Date(values.expiresAtUtc).toISOString() }
        : {}),
    });
  }

  return (
    <>
      <PageHeading
        eyebrow="STUDENT SERVICES"
        title="Service desk & clearances"
        description="Coordinate office requests and current-term clearances with an auditable, institution-scoped queue."
        actions={
          <div className="flex flex-wrap items-center gap-3">
            <span className="workflow-state">
              {overviewQuery.data?.currentTerm ?? "No current term"}
            </span>
            <span className="workflow-state">
              <Headphones size={15} />{" "}
              {requests.filter((item) => item.status === "Requested").length}{" "}
              open requests
            </span>
          </div>
        }
      />
      {queryError && (
        <ErrorBanner
          title="Service data is unavailable."
          message={
            queryError instanceof Error
              ? queryError.message
              : "Connect the API to load service queues."
          }
          onRetry={() => void overviewQuery.refetch()}
        />
      )}
      {mutationError && (
        <ErrorBanner
          title="The service action could not be completed."
          message={
            mutationError instanceof Error
              ? mutationError.message
              : "Review the action and try again."
          }
          onRetry={() => {
            createRequestMutation.reset();
            updateRequestMutation.reset();
            createClearanceMutation.reset();
            clearMutation.reset();
            createAnnouncementMutation.reset();
            publishAnnouncementMutation.reset();
          }}
        />
      )}
      {success && <SuccessStrip>{success}</SuccessStrip>}
      {overviewQuery.isLoading ? (
        <LoadingBlock />
      ) : (
        <div className="space-y-5">
          <div className="grid gap-5 xl:grid-cols-2">
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">NEW REQUEST</p>
                  <h2>Open a service request</h2>
                </div>
                <Send size={18} />
              </div>
              <form
                className="space-y-4"
                onSubmit={requestForm.handleSubmit(submitRequest)}
              >
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Student
                  <Select
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    {...requestForm.register("studentPublicId")}
                  >
                    <option value="">Select a student</option>
                    {overviewQuery.data?.students.map((student) => (
                      <option key={student.publicId} value={student.publicId}>
                        {student.studentNumber} · {student.studentName}
                      </option>
                    ))}
                  </Select>
                  {requestForm.formState.errors.studentPublicId && (
                    <small className="form-error">
                      {requestForm.formState.errors.studentPublicId.message}
                    </small>
                  )}
                </label>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Service type
                  <Input
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    placeholder="e.g. Registrar"
                    {...requestForm.register("serviceType")}
                  />
                  {requestForm.formState.errors.serviceType && (
                    <small className="form-error">
                      {requestForm.formState.errors.serviceType.message}
                    </small>
                  )}
                </label>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Description
                  <Textarea
                    className="mt-2 block w-full resize-y rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    rows={3}
                    placeholder="Describe the student request"
                    {...requestForm.register("description")}
                  />
                  {requestForm.formState.errors.description && (
                    <small className="form-error">
                      {requestForm.formState.errors.description.message}
                    </small>
                  )}
                </label>
                <Button
                  className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                  disabled={createRequestMutation.isPending}
                  type="submit"
                >
                  <Send size={15} />{" "}
                  {createRequestMutation.isPending
                    ? "Sending…"
                    : "Create request"}
                </Button>
              </form>
            </section>
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">CLEARANCE</p>
                  <h2>Start office clearance</h2>
                </div>
                <ShieldCheck size={18} />
              </div>
              <form
                className="space-y-4"
                onSubmit={clearanceForm.handleSubmit(submitClearance)}
              >
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Student
                  <Select
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    {...clearanceForm.register("studentPublicId")}
                  >
                    <option value="">Select a student</option>
                    {overviewQuery.data?.students.map((student) => (
                      <option key={student.publicId} value={student.publicId}>
                        {student.studentNumber} · {student.studentName}
                      </option>
                    ))}
                  </Select>
                  {clearanceForm.formState.errors.studentPublicId && (
                    <small className="form-error">
                      {clearanceForm.formState.errors.studentPublicId.message}
                    </small>
                  )}
                </label>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Office
                  <Input
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    placeholder="e.g. Finance"
                    {...clearanceForm.register("office")}
                  />
                  {clearanceForm.formState.errors.office && (
                    <small className="form-error">
                      {clearanceForm.formState.errors.office.message}
                    </small>
                  )}
                </label>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Notes
                  <Textarea
                    className="mt-2 block w-full resize-y rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    rows={3}
                    placeholder="Optional office note"
                    {...clearanceForm.register("notes")}
                  />
                </label>
                <Button
                  className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                  disabled={createClearanceMutation.isPending}
                  type="submit"
                >
                  <ShieldCheck size={15} />{" "}
                  {createClearanceMutation.isPending
                    ? "Starting…"
                    : "Start clearance"}
                </Button>
              </form>
            </section>
          </div>
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">ANNOUNCEMENTS</p>
                <h2>Publish a service notice</h2>
              </div>
              <Megaphone size={18} />
            </div>
            <div className="grid gap-5 lg:grid-cols-[minmax(0,0.8fr)_minmax(0,1.2fr)]">
              <form
                className="space-y-4"
                onSubmit={announcementForm.handleSubmit(submitAnnouncement)}
              >
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Title
                  <Input
                    className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    {...announcementForm.register("title")}
                  />
                </label>
                <div className="grid gap-4 sm:grid-cols-2">
                  <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                    Audience
                    <Select
                      className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                      {...announcementForm.register("audience")}
                    >
                      <option value="All students">All students</option>
                      <option value="Faculty">Faculty</option>
                      <option value="Staff">Staff</option>
                    </Select>
                  </label>
                  <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                    Expires
                    <Input
                      className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                      type="date"
                      {...announcementForm.register("expiresAtUtc")}
                    />
                  </label>
                </div>
                <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                  Message
                  <Textarea
                    className="mt-2 block w-full resize-y rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100"
                    rows={4}
                    {...announcementForm.register("message")}
                  />
                </label>
                <Button
                  className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                  disabled={createAnnouncementMutation.isPending}
                  type="submit"
                >
                  <Megaphone size={15} /> Save draft
                </Button>
              </form>
              <div className="space-y-2">
                {overviewQuery.data?.announcements.map((announcement) => (
                  <article
                    className="rounded-lg border border-slate-200 p-3 dark:border-slate-700"
                    key={announcement.publicId}
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div>
                        <strong className="block text-sm text-slate-800 dark:text-slate-100">
                          {announcement.title}
                        </strong>
                        <span className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                          {announcement.audience}
                        </span>
                      </div>
                      <span
                        className={`inline-flex rounded-full px-2 py-1 text-[11px] font-semibold ${requestStatusClasses(announcement.status === "Published" ? "Completed" : "Requested")}`}
                      >
                        {announcement.status}
                      </span>
                    </div>
                    <p className="mt-2 whitespace-pre-wrap text-sm text-slate-600 dark:text-slate-300">
                      {announcement.message}
                    </p>
                    {announcement.status === "Draft" && (
                      <Button
                        className="mt-3 rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                        disabled={publishAnnouncementMutation.isPending}
                        onClick={() =>
                          void publishAnnouncementMutation.mutateAsync(
                            announcement.publicId,
                          )
                        }
                      >
                        Publish notice
                      </Button>
                    )}
                  </article>
                ))}
                {!overviewQuery.data?.announcements.length && (
                  <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                    No announcements yet.
                  </p>
                )}
              </div>
            </div>
          </section>
          <div className="grid gap-5 xl:grid-cols-2">
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">SERVICE QUEUE</p>
                  <h2>Office requests</h2>
                </div>
                <Headphones size={18} />
              </div>
              <div className="space-y-2">
                {requests.map((request) => (
                  <article
                    className="rounded-lg border border-slate-200 p-3 dark:border-slate-700"
                    key={request.publicId}
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div>
                        <strong className="block text-sm text-slate-800 dark:text-slate-100">
                          {request.serviceType}
                        </strong>
                        <span className="mt-1 block text-xs text-slate-600 dark:text-slate-300">
                          {request.studentName} · {request.studentNumber}
                        </span>
                        <small className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                          {request.description} · {date(request.requestedAtUtc)}
                        </small>
                      </div>
                      <span
                        className={`inline-flex rounded-full px-2 py-1 text-[11px] font-semibold ${requestStatusClasses(request.status)}`}
                      >
                        {request.status}
                      </span>
                    </div>
                    {request.status !== "Completed" &&
                      request.status !== "Rejected" && (
                        <Button
                          className="mt-3 rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                          disabled={updateRequestMutation.isPending}
                          onClick={() =>
                            void updateRequestMutation.mutateAsync({
                              publicId: request.publicId,
                              status:
                                request.status === "Requested"
                                  ? "In progress"
                                  : "Completed",
                            })
                          }
                        >
                          {request.status === "Requested"
                            ? "Start work"
                            : "Complete"}
                        </Button>
                      )}
                  </article>
                ))}
                {!requests.length && (
                  <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                    No service requests yet.
                  </p>
                )}
              </div>
            </section>
            <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
              <div className="mb-5 flex items-start justify-between gap-4">
                <div>
                  <p className="eyebrow">CLEARANCE QUEUE</p>
                  <h2>Current-term clearances</h2>
                </div>
                <ClipboardCheck size={18} />
              </div>
              <div className="space-y-2">
                {clearances.map((clearance) => (
                  <article
                    className="rounded-lg border border-slate-200 p-3 dark:border-slate-700"
                    key={clearance.publicId}
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div>
                        <strong className="block text-sm text-slate-800 dark:text-slate-100">
                          {clearance.office}
                        </strong>
                        <span className="mt-1 block text-xs text-slate-600 dark:text-slate-300">
                          {clearance.studentName} · {clearance.studentNumber}
                        </span>
                        <small className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                          {clearance.notes || "No notes"} ·{" "}
                          {date(clearance.requestedAtUtc)}
                        </small>
                      </div>
                      <span
                        className={`inline-flex rounded-full px-2 py-1 text-[11px] font-semibold ${requestStatusClasses(clearance.status)}`}
                      >
                        {clearance.status}
                      </span>
                    </div>
                    {clearance.status !== "Cleared" && (
                      <Button
                        className="mt-3 rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                        disabled={clearMutation.isPending}
                        onClick={() =>
                          void clearMutation.mutateAsync(clearance.publicId)
                        }
                      >
                        Mark cleared
                      </Button>
                    )}
                  </article>
                ))}
                {!clearances.length && (
                  <p className="py-8 text-center text-sm text-slate-500 dark:text-slate-400">
                    No current-term clearances yet.
                  </p>
                )}
              </div>
            </section>
          </div>
        </div>
      )}
    </>
  );
}
