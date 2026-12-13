import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { ActivateStudentPanel } from "@/features/portals/ActivateStudentPanel";
import { portalApi } from "@/features/portals/portalApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";
import { downloadFile } from "@/shared/utils/download";

export default function ApplicantPortalPage() {
  const client = useQueryClient();
  const [selected, setSelected] = useState("");
  const portal = useQuery({
    queryKey: ["applicant-portal"],
    queryFn: portalApi.applicant,
  });
  const application = useQuery({
    queryKey: ["applicant-application", selected],
    queryFn: ({ signal }) => portalApi.application(selected, signal),
    enabled: Boolean(selected),
  });
  const submission = useMutation({
    mutationFn: portalApi.submit,
    onSuccess: async (item) => {
      setSelected(item.publicId);
      await client.invalidateQueries({ queryKey: ["applicant-portal"] });
    },
  });
  const upload = useMutation({
    mutationFn: ({
      applicationId,
      type,
      file,
    }: {
      applicationId: string;
      type: string;
      file: File;
    }) => portalApi.upload(applicationId, type, file),
    onSuccess: async (_, request) => {
      await client.invalidateQueries({
        queryKey: ["applicant-application", request.applicationId],
      });
    },
  });
  const download = useMutation({
    mutationFn: async ({
      publicId,
      name,
    }: {
      publicId: string;
      name: string;
    }) => downloadFile(await portalApi.download(selected, publicId), name),
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    submission.mutate({
      campusPublicId: String(data.get("campus")),
      programPublicId: String(data.get("program")),
      type: String(data.get("type")),
    });
  }

  function uploadFile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const file = data.get("file");
    if (file instanceof File && file.size > 0)
      upload.mutate({
        applicationId: selected,
        type: String(data.get("documentType")),
        file,
      });
  }

  return (
    <>
      <PageHeading
        eyebrow="ADMISSIONS"
        title="Applicant portal"
        description={portal.data?.institution ?? "Manage your applications"}
      />
      {portal.isPending && <LoadingBlock />}
      {portal.isError && (
        <ErrorBanner
          title="Applications unavailable"
          message={portal.error.message}
          onRetry={() => portal.refetch()}
        />
      )}
      {portal.data && (
        <div className="grid gap-4 lg:grid-cols-2">
          <section className="panel p-4">
            <h2 className="mb-3 font-semibold">Your applications</h2>
            {portal.data.applications.length > 0 ? (
              <ul className="grid gap-2">
                {portal.data.applications.map((item) => (
                  <li key={item.publicId}>
                    <Button
                      className="button secondary w-full justify-start"
                      aria-pressed={item.publicId === selected}
                      onClick={() => setSelected(item.publicId)}
                    >
                      {item.program} · {item.status}
                    </Button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="text-sm">You have no applications.</p>
            )}
            {portal.data.canApply && (
              <form className="mt-5 grid gap-3" onSubmit={submit}>
                <h3 className="font-semibold">New application</h3>
                <label className="form-label">
                  Campus
                  <Select
                    className="input"
                    name="campus"
                    aria-label="Campus"
                    required
                  >
                    <option value="">Select campus</option>
                    {portal.data.campuses.map((item) => (
                      <option key={item.publicId} value={item.publicId}>
                        {item.label}
                      </option>
                    ))}
                  </Select>
                </label>
                <label className="form-label">
                  Program
                  <Select
                    className="input"
                    name="program"
                    aria-label="Program"
                    required
                  >
                    <option value="">Select program</option>
                    {portal.data.programs.map((item) => (
                      <option key={item.publicId} value={item.publicId}>
                        {item.label}
                      </option>
                    ))}
                  </Select>
                </label>
                <label className="form-label">
                  Applicant type
                  <Select className="input" name="type">
                    {["Freshman", "Transferee", "Returning", "Graduate"].map(
                      (item) => (
                        <option key={item}>{item}</option>
                      ),
                    )}
                  </Select>
                </label>
                {submission.error && (
                  <p role="alert" className="text-sm text-red-600">
                    {submission.error.message}
                  </p>
                )}
                <Button
                  className="button primary justify-self-start"
                  type="submit"
                  disabled={submission.isPending}
                >
                  Submit application
                </Button>
              </form>
            )}
          </section>
          {selected && application.isPending && <LoadingBlock />}
          {application.isError && (
            <ErrorBanner
              title="Application unavailable"
              message={application.error.message}
              onRetry={() => application.refetch()}
            />
          )}
          {application.data && (
            <section className="panel space-y-4 p-4">
              <div>
                <h2 className="font-semibold">Application details</h2>
                <p className="text-sm">
                  {application.data.applicationNumber} ·{" "}
                  {application.data.status}
                </p>
                {application.data.decisionReason && (
                  <p className="mt-1 text-sm">
                    {application.data.decisionReason}
                  </p>
                )}
              </div>
              {application.data.canActivateStudent && (
                <ActivateStudentPanel
                  key={application.data.publicId}
                  application={application.data}
                />
              )}
              <div>
                <h3 className="font-semibold">Requirements</h3>
                {application.data.requirements.map((item) => (
                  <p key={item.code} className="text-sm">
                    {item.name}
                    {item.required ? " (required)" : ""} · {item.status}
                  </p>
                ))}
              </div>
              <div>
                <h3 className="font-semibold">Documents</h3>
                {application.data.documents.map((item) => (
                  <div
                    key={item.publicId}
                    className="flex items-center justify-between gap-2 py-1 text-sm"
                  >
                    <span>
                      {item.name} · {item.status}
                    </span>
                    {item.hasContent && (
                      <Button
                        className="button secondary"
                        disabled={download.isPending}
                        onClick={() => download.mutate(item)}
                      >
                        Download
                      </Button>
                    )}
                  </div>
                ))}
                {download.error && (
                  <p role="alert" className="text-sm text-red-600">
                    {download.error.message}
                  </p>
                )}
              </div>
              {!["Accepted", "Rejected"].includes(application.data.status) && (
                <form
                  className="grid gap-2"
                  onSubmit={uploadFile}
                  key={selected}
                >
                  <label className="form-label">
                    Document type
                    <Input
                      className="input"
                      name="documentType"
                      maxLength={100}
                      list="applicant-document-types"
                      required
                    />
                  </label>
                  <datalist id="applicant-document-types">
                    {application.data.requirements.map((item) => (
                      <option key={item.code} value={item.code}>
                        {item.name}
                      </option>
                    ))}
                  </datalist>
                  <label className="form-label">
                    File (PDF, JPEG or PNG, up to 8 MB)
                    <Input
                      name="file"
                      type="file"
                      accept=".pdf,.jpg,.jpeg,.png"
                      required
                    />
                  </label>
                  {upload.error && (
                    <p role="alert" className="text-sm text-red-600">
                      {upload.error.message}
                    </p>
                  )}
                  <Button
                    className="button secondary justify-self-start"
                    type="submit"
                    disabled={upload.isPending}
                  >
                    Upload document
                  </Button>
                </form>
              )}
              <div>
                <h3 className="font-semibold">Exams and interviews</h3>
                {application.data.appointments.length === 0 && (
                  <p className="text-sm">No appointments scheduled.</p>
                )}
                {application.data.appointments.map((item, index) => (
                  <p key={`${item.type}-${index}`} className="text-sm">
                    {item.type} · {date(item.scheduledAt)} · {item.status}
                  </p>
                ))}
              </div>
            </section>
          )}
        </div>
      )}
    </>
  );
}
