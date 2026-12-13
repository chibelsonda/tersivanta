import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Download,
  FileCheck2,
  FileText,
  Plus,
  Send,
  ShieldCheck,
} from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { registrarApi } from "@/features/registrar/registrarApi";
import { studentsApi } from "@/features/students/studentsApi";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";
import { Button, Select, Textarea } from "@/shared/components/FormControls";

const documentTypes = [
  "Certificate of enrollment",
  "Transcript of records",
  "Certificate of grades",
  "Certificate of registration",
  "Certificate of good moral character",
  "Honorable dismissal",
];

const requestSchema = z.object({
  studentPublicId: z.string().min(1, "Select a student."),
  documentType: z.string().min(1, "Select a document type."),
  purpose: z.string().trim().min(1, "Enter the request purpose.").max(250),
});

type RequestValues = z.infer<typeof requestSchema>;

export default function RegistrarPage() {
  const client = useQueryClient();
  const [success, setSuccess] = useState("");
  const [downloadError, setDownloadError] = useState<unknown>(null);
  const requestsQuery = useQuery({
    queryKey: ["registrar-document-requests"],
    queryFn: registrarApi.registrarDocumentRequests,
  });
  const studentsQuery = useQuery({
    queryKey: ["registrar-students"],
    queryFn: () => studentsApi.students(),
  });
  const form = useForm<RequestValues>({
    resolver: zodResolver(requestSchema),
    defaultValues: {
      studentPublicId: "",
      documentType: documentTypes[0],
      purpose: "",
    },
  });
  const createMutation = useMutation({
    mutationFn: registrarApi.createDocumentRequest,
    onSuccess: async () => {
      await client.invalidateQueries({
        queryKey: ["registrar-document-requests"],
      });
      form.reset({
        studentPublicId: "",
        documentType: documentTypes[0],
        purpose: "",
      });
      setSuccess("Document request created.");
    },
  });
  const issueMutation = useMutation({
    mutationFn: ({ publicId, notes }: { publicId: string; notes?: string }) =>
      registrarApi.issueDocumentRequest(publicId, notes),
    onSuccess: async () => {
      await client.invalidateQueries({
        queryKey: ["registrar-document-requests"],
      });
      setSuccess("Document request marked as issued.");
    },
  });
  const queryError = requestsQuery.error ?? studentsQuery.error;
  const mutationError =
    createMutation.error ?? issueMutation.error ?? downloadError;

  async function submit(values: RequestValues) {
    setSuccess("");
    await createMutation.mutateAsync(values);
  }

  async function issue(publicId: string, type: string) {
    setSuccess("");
    const needsStatement = ![
      "Certificate of enrollment",
      "Certificate of registration",
      "Transcript of records",
      "Certificate of grades",
    ].includes(type);
    const notes = needsStatement
      ? window.prompt("Enter the registrar’s certification statement")
      : undefined;
    if (needsStatement && !notes?.trim()) return;
    await issueMutation.mutateAsync({ publicId, notes: notes ?? undefined });
  }

  async function download(publicId: string) {
    setSuccess("");
    setDownloadError(null);
    try {
      const document = await registrarApi.downloadDocumentRequest(publicId);
      const bytes = Uint8Array.from(atob(document.contentBase64), (character) =>
        character.charCodeAt(0),
      );
      const url = URL.createObjectURL(
        new Blob([bytes], { type: document.contentType }),
      );
      const anchor = window.document.createElement("a");
      anchor.href = url;
      anchor.download = document.fileName;
      anchor.click();
      URL.revokeObjectURL(url);
      setSuccess("Document download started.");
    } catch (error) {
      setSuccess("");
      setDownloadError(error);
      createMutation.reset();
      issueMutation.reset();
    }
  }

  return (
    <>
      <PageHeading
        eyebrow="REGISTRAR"
        title="Document requests"
        description="Track official student document requests and issue records within your institution scope."
        actions={
          <div className="flex flex-wrap items-center gap-3">
            <span className="workflow-state">
              <span className="live-dot" />{" "}
              {requestsQuery.data?.requestedCount ?? 0} pending
            </span>
            <span className="workflow-state">
              <FileCheck2 size={15} /> {requestsQuery.data?.issuedCount ?? 0}{" "}
              issued
            </span>
          </div>
        }
      />
      {queryError && (
        <ErrorBanner
          title="Registrar data is unavailable."
          message={
            queryError instanceof Error
              ? queryError.message
              : "Connect the API to load document requests."
          }
          onRetry={() => {
            void requestsQuery.refetch();
            void studentsQuery.refetch();
          }}
        />
      )}
      {mutationError && (
        <ErrorBanner
          title="The registrar action could not be completed."
          message={
            mutationError instanceof Error
              ? mutationError.message
              : "Review the request and try again."
          }
          onRetry={() => {
            createMutation.reset();
            issueMutation.reset();
            setDownloadError(null);
          }}
        />
      )}
      {success && <SuccessStrip>{success}</SuccessStrip>}
      {requestsQuery.isLoading || studentsQuery.isLoading ? (
        <LoadingBlock />
      ) : (
        <div className="grid gap-5 xl:grid-cols-[minmax(280px,0.72fr)_minmax(0,1.28fr)]">
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">NEW REQUEST</p>
                <h2>Create document request</h2>
              </div>
              <Plus size={18} />
            </div>
            <form className="space-y-4" onSubmit={form.handleSubmit(submit)}>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Student
                <Select
                  className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  {...form.register("studentPublicId")}
                >
                  <option value="">Select a student</option>
                  {studentsQuery.data?.items.map((student) => (
                    <option key={student.publicId} value={student.publicId}>
                      {student.studentNumber} · {student.name}
                    </option>
                  ))}
                </Select>
                {form.formState.errors.studentPublicId && (
                  <small className="form-error">
                    {form.formState.errors.studentPublicId.message}
                  </small>
                )}
              </label>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Document type
                <Select
                  className="mt-2 block w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  {...form.register("documentType")}
                >
                  {documentTypes.map((documentType) => (
                    <option key={documentType} value={documentType}>
                      {documentType}
                    </option>
                  ))}
                </Select>
              </label>
              <label className="block text-sm font-medium text-slate-700 dark:text-slate-200">
                Purpose
                <Textarea
                  className="mt-2 block w-full resize-y rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm text-slate-700 outline-none transition placeholder:text-slate-400 focus:border-indigo-500 focus:ring-2 focus:ring-indigo-100 dark:border-slate-700 dark:bg-slate-950 dark:text-slate-100 dark:focus:ring-indigo-900"
                  rows={3}
                  placeholder="e.g. Scholarship application"
                  {...form.register("purpose")}
                />
                {form.formState.errors.purpose && (
                  <small className="form-error">
                    {form.formState.errors.purpose.message}
                  </small>
                )}
              </label>
              <Button
                className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                disabled={createMutation.isPending}
                type="submit"
              >
                <Send size={15} />{" "}
                {createMutation.isPending ? "Creating…" : "Create request"}
              </Button>
            </form>
          </section>
          <section className="panel rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-700 dark:bg-slate-900">
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <p className="eyebrow">REQUEST QUEUE</p>
                <h2>Official documents</h2>
              </div>
              <ShieldCheck size={18} />
            </div>
            <div className="space-y-2">
              {requestsQuery.data?.requests.map((request) => (
                <article
                  className="flex items-start gap-3 rounded-lg border border-slate-200 p-3 dark:border-slate-700"
                  key={request.publicId}
                >
                  <div className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-indigo-50 text-indigo-600 dark:bg-indigo-950 dark:text-indigo-300">
                    <FileText size={17} />
                  </div>
                  <div className="min-w-0 flex-1">
                    <strong className="block text-sm font-semibold text-slate-800 dark:text-slate-100">
                      {request.documentType}
                    </strong>
                    <span className="mt-1 block text-xs text-slate-600 dark:text-slate-300">
                      {request.studentName} · {request.studentNumber}
                    </span>
                    <small className="mt-1 block text-xs text-slate-500 dark:text-slate-400">
                      {request.purpose} · Requested{" "}
                      {date(request.requestedAtUtc)}
                    </small>
                  </div>
                  <div className="flex shrink-0 flex-col items-end gap-2">
                    <span
                      className={`inline-flex rounded-full px-2 py-1 text-[11px] font-semibold ${request.status === "Issued" ? "bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300" : "bg-amber-50 text-amber-700 dark:bg-amber-950 dark:text-amber-300"}`}
                    >
                      {request.status}
                    </span>
                    {request.status === "Requested" && (
                      <Button
                        className="rounded-md px-2 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50 disabled:cursor-not-allowed disabled:opacity-60 dark:text-indigo-300 dark:hover:bg-indigo-950"
                        disabled={issueMutation.isPending}
                        onClick={() =>
                          void issue(request.publicId, request.documentType)
                        }
                      >
                        Issue
                      </Button>
                    )}
                    {request.downloadAvailable && (
                      <Button
                        className="rounded-md px-2 py-1 text-xs font-semibold text-emerald-600 transition hover:bg-emerald-50 disabled:cursor-not-allowed disabled:opacity-60 dark:text-emerald-300 dark:hover:bg-emerald-950"
                        onClick={() => void download(request.publicId)}
                      >
                        <Download size={13} /> Download
                      </Button>
                    )}
                  </div>
                </article>
              ))}
              {!requestsQuery.data?.requests.length && (
                <div className="flex flex-col items-center justify-center gap-2 px-4 py-10 text-center text-slate-500 dark:text-slate-400">
                  <FileText size={26} />
                  <h3>No document requests</h3>
                  <p>Create a request to start the registrar queue.</p>
                </div>
              )}
            </div>
          </section>
        </div>
      )}
    </>
  );
}
