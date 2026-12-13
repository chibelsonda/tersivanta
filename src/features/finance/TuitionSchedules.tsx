import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { financeApi } from "@/features/finance/financeApi";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { money } from "@/shared/utils/format";

export default function TuitionSchedules({ term }: { term: string }) {
  const [programPublicId, setProgram] = useState("");
  const client = useQueryClient();
  const programs = useQuery({
    queryKey: ["tuition-programs"],
    queryFn: ({ signal }) => financeApi.tuitionPrograms(signal),
  });
  const list = useQuery({
    queryKey: ["tuition-schedules", term],
    queryFn: ({ signal }) => financeApi.tuition(term, signal),
  });
  const save = useMutation({
    mutationFn: (payload: Parameters<typeof financeApi.saveTuition>[1]) =>
      financeApi.saveTuition(term, payload),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ["tuition-schedules", term] });
    },
  });
  const schedule = list.data?.find(
    (item) => (item.programPublicId ?? "") === programPublicId,
  );

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    save.mutate({
      programPublicId: programPublicId || null,
      tuitionPerUnit: Number(values.get("tuitionPerUnit")),
      fixedTuition: Number(values.get("fixedTuition")),
      miscellaneousFee: Number(values.get("miscellaneousFee")),
    });
  }

  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Tuition schedules
      </summary>
      {(programs.error || list.error || save.error) && (
        <p role="alert" className="mt-2 text-sm text-red-600">
          {(programs.error || list.error || save.error)?.message}
        </p>
      )}
      {list.data?.map((item) => (
        <p key={item.publicId} className="mt-2 text-sm">
          {item.program ?? "Term default"} · {money(item.tuitionPerUnit)} per
          unit · {money(item.fixedTuition)} fixed ·{" "}
          {money(item.miscellaneousFee)} miscellaneous
        </p>
      ))}
      <form
        className="mt-3 flex flex-wrap items-end gap-3"
        onSubmit={submit}
        key={`${programPublicId}-${list.dataUpdatedAt}`}
      >
        <label className="form-label">
          Program
          <Select
            className="input"
            value={programPublicId}
            onChange={(event) => setProgram(event.target.value)}
          >
            <option value="">Term default</option>
            {programs.data?.map((item) => (
              <option key={item.publicId} value={item.publicId}>
                {item.label}
              </option>
            ))}
          </Select>
        </label>
        {(
          [
            ["tuitionPerUnit", "Tuition per unit"],
            ["fixedTuition", "Fixed tuition"],
            ["miscellaneousFee", "Miscellaneous fee"],
          ] as const
        ).map(([field, label]) => (
          <label className="form-label" key={field}>
            {label}
            <Input
              className="input max-w-32"
              name={field}
              type="number"
              min="0"
              step="0.01"
              defaultValue={schedule?.[field] ?? 0}
              required
            />
          </label>
        ))}
        <Button
          className="button primary"
          type="submit"
          disabled={save.isPending || list.isPending}
        >
          Save schedule
        </Button>
      </form>
    </details>
  );
}
