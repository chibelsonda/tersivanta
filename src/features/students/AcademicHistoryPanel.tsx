import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { FormEvent } from "react";
import { studentsApi } from "@/features/students/studentsApi";
import {
  Button,
  Input,
  Select,
  Textarea,
} from "@/shared/components/FormControls";
import { date } from "@/shared/utils/format";

export default function AcademicHistoryPanel({
  studentId,
}: {
  studentId: string;
}) {
  const client = useQueryClient();
  const history = useQuery({
    queryKey: ["student-academic-history", studentId],
    queryFn: ({ signal }) => studentsApi.academicHistory(studentId, signal),
  });
  const options = useQuery({
    queryKey: ["student-directory-options"],
    queryFn: ({ signal }) => studentsApi.options(signal),
  });
  const update = useMutation({
    mutationFn: (action: () => Promise<unknown>) => action(),
    async onSuccess() {
      await client.invalidateQueries({ queryKey: ["student", studentId] });
      await client.invalidateQueries({
        queryKey: ["student-academic-history", studentId],
      });
      await client.invalidateQueries({ queryKey: ["student-directory"] });
    },
  });
  function submit(
    event: FormEvent<HTMLFormElement>,
    type: "transfer" | "credit",
  ) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    update.mutate(() =>
      type === "transfer"
        ? studentsApi.transfer(studentId, {
            campusPublicId: String(form.get("campus")),
            programPublicId: String(form.get("program")),
            reason: String(form.get("reason")).trim(),
          })
        : studentsApi.credit(studentId, {
            subjectPublicId: String(form.get("subject")),
            origin: String(form.get("origin")).trim(),
            reference: String(form.get("reference")).trim(),
          }),
    );
  }
  return (
    <section className="panel space-y-3 p-4">
      <h2 className="font-semibold">Transfers and subject credits</h2>
      {(update.error || history.error || options.error) && (
        <p role="alert" className="text-sm text-red-600">
          {(update.error || history.error || options.error)?.message}
        </p>
      )}
      {update.isSuccess && (
        <p role="status" className="text-sm">
          Academic record updated.
        </p>
      )}
      {history.data?.movements.map((item) => (
        <p key={item.publicId} className="text-sm">
          {date(item.effectiveAt)} · {item.previousProgram},{" "}
          {item.previousCampus} → {item.program}, {item.campus} · {item.reason}
        </p>
      ))}
      {history.data?.credits.map((item) => (
        <p key={item.publicId} className="text-sm">
          {item.code} · {item.title} · {item.units} units · {item.origin} (
          {item.reference})
        </p>
      ))}
      <div className="grid gap-4 md:grid-cols-2">
        <form
          className="grid gap-2"
          onSubmit={(event) => submit(event, "transfer")}
        >
          <h3 className="text-sm font-semibold">Change campus or program</h3>
          <label className="form-label">
            Campus
            <Select className="input" name="campus" required>
              <option value="">Select campus</option>
              {options.data?.campuses.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Program
            <Select className="input" name="program" required>
              <option value="">Select program</option>
              {options.data?.programs.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Reason
            <Textarea
              className="input"
              name="reason"
              maxLength={500}
              required
            />
          </label>
          <Button
            className="button secondary justify-self-start"
            type="submit"
            disabled={update.isPending}
          >
            Record transfer
          </Button>
        </form>
        <form
          className="grid gap-2"
          onSubmit={(event) => submit(event, "credit")}
        >
          <h3 className="text-sm font-semibold">Credit prior studies</h3>
          <label className="form-label">
            Equivalent subject
            <Select className="input" name="subject" required>
              <option value="">Select subject</option>
              {history.data?.subjects.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Originating institution or course
            <Input className="input" name="origin" maxLength={160} required />
          </label>
          <label className="form-label">
            Evaluation reference
            <Input
              className="input"
              name="reference"
              maxLength={160}
              required
            />
          </label>
          <Button
            className="button secondary justify-self-start"
            type="submit"
            disabled={update.isPending}
          >
            Record credit
          </Button>
        </form>
      </div>
    </section>
  );
}
