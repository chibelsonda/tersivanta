import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { FormEvent } from "react";
import { enrollmentApi } from "@/features/enrollment/enrollmentApi";
import type { EnrollmentOptions } from "@/services/api";
import { Button, Input, Textarea } from "@/shared/components/FormControls";
import { date, money } from "@/shared/utils/format";

export default function EnrollmentAmendmentPanel({
  enrollmentId,
  options,
}: {
  enrollmentId: string;
  options: EnrollmentOptions["offerings"];
}) {
  const client = useQueryClient();
  const current = useQuery({
    queryKey: ["enrollment-amendment-source", enrollmentId],
    queryFn: ({ signal }) => enrollmentApi.get(enrollmentId, signal),
  });
  const history = useQuery({
    queryKey: ["enrollment-amendments", enrollmentId],
    queryFn: ({ signal }) => enrollmentApi.amendments(enrollmentId, signal),
  });
  const save = useMutation({
    mutationFn: ({ ids, reason }: { ids: string[]; reason: string }) =>
      enrollmentApi.amend(enrollmentId, ids, reason),
    onSuccess: async () => {
      await client.invalidateQueries({
        queryKey: ["enrollment-amendment-source", enrollmentId],
      });
      await client.invalidateQueries({
        queryKey: ["enrollment-amendments", enrollmentId],
      });
      await client.invalidateQueries({
        queryKey: ["enrollment-registration", enrollmentId],
      });
    },
  });
  function update(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    save.mutate({
      ids: values.getAll("offering").map(String),
      reason: String(values.get("reason")).trim(),
    });
  }
  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Amend registration
      </summary>
      {(current.error || history.error || save.error) && (
        <p role="alert" className="text-sm text-red-600">
          {(current.error || history.error || save.error)?.message}
        </p>
      )}
      {save.isSuccess && (
        <p role="status" className="text-sm">
          Registration updated.
        </p>
      )}
      {current.data && (
        <form
          className="mt-3 space-y-3"
          onSubmit={update}
          key={current.dataUpdatedAt}
        >
          <fieldset className="grid max-h-52 gap-2 overflow-y-auto">
            <legend className="text-sm font-semibold">
              Offerings after amendment
            </legend>
            {options.map((item) => (
              <label
                key={item.publicId}
                className="flex items-center gap-2 text-sm"
              >
                <Input
                  name="offering"
                  value={item.publicId}
                  type="checkbox"
                  defaultChecked={current.data.items.some(
                    (registered) =>
                      registered.offeringPublicId === item.publicId,
                  )}
                />
                {item.subjectCode} · {item.section}
              </label>
            ))}
          </fieldset>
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
            type="submit"
            className="button secondary"
            disabled={save.isPending}
          >
            Apply amendment
          </Button>
        </form>
      )}
      {history.data?.map((item) => (
        <p key={item.publicId} className="mt-2 text-sm">
          {date(item.createdAtUtc)} · {item.previousUnits} → {item.currentUnits}{" "}
          units · {item.reason}
          {item.currentAssessment !== null &&
            ` · New assessment ${money(item.currentAssessment)}`}
        </p>
      ))}
    </details>
  );
}
