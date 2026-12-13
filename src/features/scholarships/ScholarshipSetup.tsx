import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { scholarshipsApi } from "@/features/scholarships/scholarshipsApi";
import type { ScholarshipProgram } from "@/services/api";
import { getAuthenticatedUser } from "@/shared/api/client";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";

export default function ScholarshipSetup({
  term,
  programs,
}: {
  term: string;
  programs: ScholarshipProgram[];
}) {
  const client = useQueryClient();
  const [programId, setProgramId] = useState("");
  const program = programs.find((item) => item.publicId === programId);
  const candidates = useQuery({
    queryKey: ["scholarship-candidates"],
    queryFn: ({ signal }) => scholarshipsApi.candidates(signal),
  });
  const policies = useQuery({
    queryKey: ["scholarship-policies", programId],
    queryFn: ({ signal }) => scholarshipsApi.policies(programId, signal),
    enabled: Boolean(programId),
  });
  const latest = policies.data?.[0];
  const canEdit = ["admin", "scholarship_officer"].includes(
    getAuthenticatedUser()?.role ?? "",
  );
  const save = useMutation({
    mutationFn: (action: () => Promise<unknown>) => action(),
    async onSuccess() {
      await client.invalidateQueries({ queryKey: ["scholarship-overview"] });
      await client.invalidateQueries({ queryKey: ["scholarship-policies"] });
    },
  });
  function apply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    save.mutate(() =>
      scholarshipsApi.createScholarshipApplication({
        studentPublicId: String(form.get("student")),
        scholarshipProgramPublicId: String(form.get("program")),
        academicTermPublicId: term,
        isRenewal: form.has("renewal"),
        notes: String(form.get("notes") ?? "").trim(),
      }),
    );
  }
  function update(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const qualifying = String(form.get("qualifyingGrade") ?? "");
    save.mutate(() =>
      scholarshipsApi.savePolicy({
        programPublicId: programId || null,
        code: String(form.get("code")),
        name: String(form.get("name")),
        description: String(form.get("description") ?? ""),
        maximumAward: Number(form.get("maximumAward")),
        allowStacking: form.has("stacking"),
        coversTuition: form.has("tuition"),
        coversStipend: form.has("stipend"),
        allowRenewal: form.has("renewal"),
        qualifyingGrade: qualifying ? Number(qualifying) : null,
      }),
    );
  }
  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Applications and policy versions
      </summary>
      {(save.error || candidates.error || policies.error) && (
        <p className="text-sm text-red-600" role="alert">
          {(save.error || candidates.error || policies.error)?.message}
        </p>
      )}
      {save.isSuccess && (
        <p className="text-sm" role="status">
          Scholarship changes saved.
        </p>
      )}
      <div className="mt-4 grid gap-4 lg:grid-cols-2">
        <form className="space-y-2" onSubmit={apply}>
          <h2 className="font-semibold">Submit scholarship application</h2>
          <label className="form-label">
            Student
            <Select className="input" name="student" required>
              <option value="">Select confirmed student</option>
              {candidates.data?.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Scholarship
            <Select className="input" name="program" required>
              <option value="">Select scholarship</option>
              {programs.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.name}
                </option>
              ))}
            </Select>
          </label>
          <label className="block text-sm">
            <Input type="checkbox" name="renewal" /> Renewal
          </label>
          <label className="form-label">
            Notes
            <Textarea name="notes" className="input" maxLength={500} />
          </label>
          <Button
            type="submit"
            className="button secondary"
            disabled={save.isPending}
          >
            Submit application
          </Button>
        </form>
        {canEdit && (
          <section className="space-y-2">
            <h2 className="font-semibold">Configure scholarship policy</h2>
            <label className="form-label">
              Program
              <Select
                className="input"
                value={programId}
                onChange={(event) => setProgramId(event.target.value)}
              >
                <option value="">New program</option>
                {programs.map((item) => (
                  <option key={item.publicId} value={item.publicId}>
                    {item.name}
                  </option>
                ))}
              </Select>
            </label>
            {latest && (
              <p className="text-sm">Current policy version {latest.version}</p>
            )}
            <form
              className="grid gap-2"
              key={`${programId}-${policies.dataUpdatedAt}`}
              onSubmit={update}
            >
              <label className="form-label">
                Code
                <Input
                  className="input"
                  name="code"
                  maxLength={24}
                  defaultValue={program?.code}
                  readOnly={Boolean(program)}
                  required
                />
              </label>
              <label className="form-label">
                Program name
                <Input
                  className="input"
                  name="name"
                  maxLength={160}
                  defaultValue={program?.name}
                  required
                />
              </label>
              <label className="form-label">
                Benefit description
                <Input
                  className="input"
                  name="description"
                  maxLength={500}
                  defaultValue={program?.benefitDescription}
                />
              </label>
              <label className="form-label">
                Maximum award
                <Input
                  className="input"
                  type="number"
                  step="0.01"
                  min="0.01"
                  name="maximumAward"
                  defaultValue={latest?.maximumAward ?? program?.maxAward}
                  required
                />
              </label>
              <label className="form-label">
                Qualifying average (optional)
                <Input
                  className="input"
                  type="number"
                  step="0.01"
                  min="0"
                  max="100"
                  name="qualifyingGrade"
                  defaultValue={latest?.qualifyingGrade ?? ""}
                />
              </label>
              <div className="flex flex-wrap gap-3 text-sm">
                <label>
                  <Input
                    type="checkbox"
                    name="tuition"
                    defaultChecked={latest?.coversTuition ?? true}
                  />{" "}
                  Tuition
                </label>
                <label>
                  <Input
                    type="checkbox"
                    name="stipend"
                    defaultChecked={latest?.coversStipend ?? false}
                  />{" "}
                  Stipend
                </label>
                <label>
                  <Input
                    type="checkbox"
                    name="renewal"
                    defaultChecked={latest?.allowRenewal ?? false}
                  />{" "}
                  Renewal
                </label>
                <label>
                  <Input
                    type="checkbox"
                    name="stacking"
                    defaultChecked={
                      latest?.allowStacking ?? program?.allowStacking ?? false
                    }
                  />{" "}
                  Stacking
                </label>
              </div>
              <Button
                type="submit"
                className="button primary justify-self-start"
                disabled={
                  save.isPending || (Boolean(programId) && policies.isPending)
                }
              >
                Save new version
              </Button>
            </form>
          </section>
        )}
      </div>
    </details>
  );
}
