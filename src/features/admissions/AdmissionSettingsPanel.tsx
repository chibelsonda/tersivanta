import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { admissionsApi } from "@/features/admissions/admissionsApi";
import type {
  AdmissionQuota,
  AdmissionRequirementSettings,
  AdmissionSettings,
} from "@/services/api";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";

const applicantTypes = [
  "Freshman",
  "Transferee",
  "Returning",
  "Graduate",
] as const;
const requirementSchema = z.object({
  code: z
    .string()
    .trim()
    .max(32)
    .regex(
      /^[A-Za-z0-9][A-Za-z0-9_-]*$/,
      "Use up to 32 letters, numbers, hyphens or underscores.",
    ),
  name: z.string().trim().min(1, "Enter the document name.").max(100),
  applicantType: z.union([z.literal(""), z.enum(applicantTypes)]),
  isRequired: z.boolean(),
  isActive: z.boolean(),
});
const quotaSchema = z.object({
  campusPublicId: z.uuid("Select a campus."),
  programPublicId: z.uuid("Select a program."),
  seatLimit: z
    .string()
    .trim()
    .refine(
      (value) =>
        value === "" || (/^\d+$/.test(value) && Number(value) <= 100000),
      "Enter a whole number from 0 to 100,000, or leave blank for no limit.",
    ),
});

export function AdmissionSettingsPanel() {
  const client = useQueryClient();
  const [term, setTerm] = useState("");
  const [selectedRequirement, setSelectedRequirement] =
    useState<AdmissionRequirementSettings | null>(null);
  const [selectedQuota, setSelectedQuota] = useState<AdmissionQuota | null>(
    null,
  );
  const [editingRequirement, setEditingRequirement] = useState(false);
  const [editingQuota, setEditingQuota] = useState(false);
  const settings = useQuery({
    queryKey: ["admission-settings", term],
    queryFn: ({ signal }) => admissionsApi.settings(term, signal),
  });

  function refresh() {
    return client.invalidateQueries({ queryKey: ["admission-settings"] });
  }

  if (settings.isPending) return <LoadingBlock />;
  if (settings.isError)
    return (
      <ErrorBanner
        title="Admission settings unavailable"
        message={settings.error.message}
        onRetry={() => settings.refetch()}
      />
    );
  const data = settings.data;
  const currentTerm = term || data.currentTermPublicId || "";

  return (
    <section
      className="panel mb-5 grid gap-6 p-4 lg:grid-cols-2"
      aria-label="Admission settings"
    >
      <div>
        <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
          <h2 className="font-semibold">Application requirements</h2>
          <Button
            className="button secondary compact"
            onClick={() => {
              setSelectedRequirement(null);
              setEditingRequirement(true);
            }}
          >
            Add requirement
          </Button>
        </div>
        <p className="mb-3 text-sm text-slate-600 dark:text-slate-300">
          Edits apply to new applications. Each submitted application keeps its
          original checklist.
        </p>
        <ul className="divide-y divide-slate-200 dark:divide-slate-700">
          {data.requirements.map((requirement) => (
            <li
              className="flex items-center justify-between gap-3 py-2 text-sm"
              key={requirement.publicId}
            >
              <div>
                <strong>{requirement.name}</strong>
                <p className="text-xs text-slate-600 dark:text-slate-300">
                  {requirement.code} ·{" "}
                  {requirement.applicantType ?? "All applicants"} ·{" "}
                  {requirement.isRequired ? "Required" : "Optional"} ·{" "}
                  {requirement.isActive ? "Active" : "Retired"}
                </p>
              </div>
              <Button
                className="button secondary compact"
                onClick={() => {
                  setSelectedRequirement(requirement);
                  setEditingRequirement(true);
                }}
              >
                Edit
              </Button>
            </li>
          ))}
        </ul>
        {data.requirements.length === 0 && (
          <p className="text-sm">No requirements configured.</p>
        )}
        {editingRequirement && (
          <RequirementForm
            key={selectedRequirement?.publicId ?? "new"}
            requirement={selectedRequirement}
            onClose={() => setEditingRequirement(false)}
            onSave={refresh}
          />
        )}
      </div>
      <div>
        <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
          <h2 className="font-semibold">Program quotas</h2>
          <Button
            className="button secondary compact"
            disabled={!currentTerm}
            onClick={() => {
              setSelectedQuota(null);
              setEditingQuota(true);
            }}
          >
            Set quota
          </Button>
        </div>
        <label className="form-label">
          Academic term
          <Select
            className="input"
            value={currentTerm}
            onChange={(event) => {
              setTerm(event.target.value);
              setEditingQuota(false);
            }}
          >
            <option value="">Select a term</option>
            {data.terms.map((item) => (
              <option key={item.publicId} value={item.publicId}>
                {item.label}
              </option>
            ))}
          </Select>
        </label>
        <ul className="mt-3 divide-y divide-slate-200 dark:divide-slate-700">
          {data.quotas.map((quota) => (
            <li
              className="flex items-center justify-between gap-3 py-2 text-sm"
              key={`${quota.programPublicId}-${quota.campusPublicId}`}
            >
              <div>
                <strong>
                  {
                    data.programs.find(
                      (item) => item.publicId === quota.programPublicId,
                    )?.label
                  }
                </strong>
                <p className="text-xs text-slate-600 dark:text-slate-300">
                  {
                    data.campuses.find(
                      (item) => item.publicId === quota.campusPublicId,
                    )?.label
                  }{" "}
                  · {quota.accepted} seats reserved ·{" "}
                  {quota.seatLimit === null
                    ? "Unlimited"
                    : `Limit ${quota.seatLimit}`}
                </p>
              </div>
              <Button
                className="button secondary compact"
                onClick={() => {
                  setSelectedQuota(quota);
                  setEditingQuota(true);
                }}
              >
                Edit
              </Button>
            </li>
          ))}
        </ul>
        {data.quotas.length === 0 && (
          <p className="mt-2 text-sm">
            No quotas are configured for this term.
          </p>
        )}
        {editingQuota && (
          <QuotaForm
            key={
              selectedQuota
                ? `${selectedQuota.campusPublicId}-${selectedQuota.programPublicId}`
                : "new"
            }
            term={currentTerm}
            quota={selectedQuota}
            settings={data}
            onClose={() => setEditingQuota(false)}
            onSave={refresh}
          />
        )}
      </div>
    </section>
  );
}

function RequirementForm({
  requirement,
  onClose,
  onSave,
}: {
  requirement: AdmissionRequirementSettings | null;
  onClose: () => void;
  onSave: () => Promise<void>;
}) {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.infer<typeof requirementSchema>>({
    resolver: zodResolver(requirementSchema),
    defaultValues: {
      code: requirement?.code ?? "",
      name: requirement?.name ?? "",
      applicantType:
        (requirement?.applicantType as z.infer<
          typeof requirementSchema
        >["applicantType"]) ?? "",
      isRequired: requirement?.isRequired ?? true,
      isActive: requirement?.isActive ?? true,
    },
  });
  const save = useMutation({
    mutationFn: admissionsApi.saveRequirement,
    onSuccess: async () => {
      await onSave();
      onClose();
    },
  });
  return (
    <form
      className="mt-3 grid gap-3 rounded border border-slate-200 p-3 dark:border-slate-700"
      onSubmit={handleSubmit((values) =>
        save.mutate({
          ...values,
          publicId: requirement?.publicId,
          applicantType: values.applicantType || null,
        }),
      )}
    >
      <label className="form-label">
        Requirement code
        <Input
          className="input"
          {...register("code")}
          readOnly={Boolean(requirement)}
        />
        {errors.code && (
          <small role="alert" className="text-red-600">
            {errors.code.message}
          </small>
        )}
      </label>
      <label className="form-label">
        Document name
        <Input className="input" {...register("name")} />
        {errors.name && (
          <small role="alert" className="text-red-600">
            {errors.name.message}
          </small>
        )}
      </label>
      <label className="form-label">
        Applicant type
        <Select className="input" {...register("applicantType")}>
          <option value="">All applicants</option>
          {applicantTypes.map((type) => (
            <option key={type}>{type}</option>
          ))}
        </Select>
      </label>
      <div className="flex flex-wrap gap-4 text-sm">
        <label className="flex items-center gap-2">
          <Input type="checkbox" {...register("isRequired")} /> Required
        </label>
        <label className="flex items-center gap-2">
          <Input type="checkbox" {...register("isActive")} /> Active
        </label>
      </div>
      {save.error && (
        <p role="alert" className="text-sm text-red-600">
          {save.error.message}
        </p>
      )}
      <div className="flex justify-end gap-2">
        <Button
          type="button"
          className="button secondary compact"
          onClick={onClose}
          disabled={save.isPending}
        >
          Cancel
        </Button>
        <Button
          type="submit"
          className="button primary compact"
          disabled={save.isPending}
        >
          Save requirement
        </Button>
      </div>
    </form>
  );
}

function QuotaForm({
  term,
  quota,
  settings,
  onClose,
  onSave,
}: {
  term: string;
  quota: AdmissionQuota | null;
  settings: AdmissionSettings;
  onClose: () => void;
  onSave: () => Promise<void>;
}) {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.infer<typeof quotaSchema>>({
    resolver: zodResolver(quotaSchema),
    defaultValues: {
      campusPublicId: quota?.campusPublicId ?? "",
      programPublicId: quota?.programPublicId ?? "",
      seatLimit: quota?.seatLimit == null ? "" : String(quota.seatLimit),
    },
  });
  const save = useMutation({
    mutationFn: admissionsApi.saveQuota,
    onSuccess: async () => {
      await onSave();
      onClose();
    },
  });
  return (
    <form
      className="mt-3 grid gap-3 rounded border border-slate-200 p-3 dark:border-slate-700"
      onSubmit={handleSubmit((values) =>
        save.mutate({
          campusPublicId: quota?.campusPublicId ?? values.campusPublicId,
          programPublicId: quota?.programPublicId ?? values.programPublicId,
          termPublicId: term,
          seatLimit: values.seatLimit === "" ? null : Number(values.seatLimit),
        }),
      )}
    >
      {quota ? (
        <p className="text-sm font-medium">
          {
            settings.campuses.find(
              (item) => item.publicId === quota.campusPublicId,
            )?.label
          }
          {" · "}
          {
            settings.programs.find(
              (item) => item.publicId === quota.programPublicId,
            )?.label
          }
        </p>
      ) : (
        (
          [
            ["campusPublicId", "Campus", settings.campuses],
            ["programPublicId", "Program", settings.programs],
          ] as const
        ).map(([field, label, options]) => (
          <label className="form-label" key={field}>
            {label}
            <Select className="input" aria-label={label} {...register(field)}>
              <option value="">Select {label.toLowerCase()}</option>
              {options.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
            {errors[field] && (
              <small role="alert" className="text-red-600">
                {errors[field]?.message}
              </small>
            )}
          </label>
        ))
      )}
      <label className="form-label">
        Seat limit
        <Input
          className="input"
          type="number"
          min={0}
          max={100000}
          aria-label="Seat limit"
          {...register("seatLimit")}
        />
        <small>
          Leave blank for no limit. Enter 0 to pause new acceptances.
        </small>
        {errors.seatLimit && (
          <small role="alert" className="text-red-600">
            {errors.seatLimit.message}
          </small>
        )}
      </label>
      {save.error && (
        <p role="alert" className="text-sm text-red-600">
          {save.error.message}
        </p>
      )}
      <div className="flex justify-end gap-2">
        <Button
          type="button"
          className="button secondary compact"
          onClick={onClose}
          disabled={save.isPending}
        >
          Cancel
        </Button>
        <Button
          type="submit"
          className="button primary compact"
          disabled={save.isPending}
        >
          Save quota
        </Button>
      </div>
    </form>
  );
}
