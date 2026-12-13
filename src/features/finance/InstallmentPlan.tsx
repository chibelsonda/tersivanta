import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import type { AssessmentInstallment } from "@/services/api";
import { financeApi } from "@/features/finance/financeApi";
import { Button, Input } from "@/shared/components/FormControls";
import { money } from "@/shared/utils/format";

export default function InstallmentPlan({
  assessmentId,
  installments,
  canManage,
}: {
  assessmentId: string;
  installments: AssessmentInstallment[];
  canManage: boolean;
}) {
  const client = useQueryClient();
  const [draft, setDraft] = useState<{ dueOn: string; amount: string }[]>();
  const save = useMutation({
    mutationFn: (items: { dueOn: string; amount: number }[]) =>
      financeApi.saveInstallments(assessmentId, items),
    async onSuccess() {
      setDraft(undefined);
      await client.invalidateQueries({ queryKey: ["finance-account"] });
    },
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (draft)
      save.mutate(
        draft.map((item) => ({
          dueOn: item.dueOn,
          amount: Number(item.amount),
        })),
      );
  }

  return (
    <details className="finance-section">
      <summary className="cursor-pointer font-semibold">
        Payment schedule
      </summary>
      {installments.length === 0 && (
        <p className="text-sm">No installments scheduled.</p>
      )}
      {installments.map((item) => (
        <p className="text-sm" key={item.sequence}>
          {item.dueOn} · {money(item.amount)} due · {money(item.outstanding)}{" "}
          remaining
        </p>
      ))}
      {save.error && (
        <p className="text-sm text-red-600" role="alert">
          {save.error.message}
        </p>
      )}
      {canManage && !draft && (
        <Button
          className="button secondary"
          onClick={() =>
            setDraft(
              installments.length
                ? installments.map((item) => ({
                    dueOn: item.dueOn,
                    amount: String(item.amount),
                  }))
                : [{ dueOn: "", amount: "" }],
            )
          }
        >
          Edit installments
        </Button>
      )}
      {draft && (
        <form className="grid gap-2" onSubmit={submit}>
          {draft.map((item, index) => (
            <div className="flex flex-wrap items-center gap-2" key={index}>
              <Input
                className="input max-w-40"
                type="date"
                aria-label={`Installment ${index + 1} date`}
                required
                value={item.dueOn}
                onChange={(event) =>
                  setDraft(
                    draft.map((entry, position) =>
                      position === index
                        ? { ...entry, dueOn: event.target.value }
                        : entry,
                    ),
                  )
                }
              />
              <Input
                className="input max-w-32"
                type="number"
                step="0.01"
                min="0.01"
                aria-label={`Installment ${index + 1} amount`}
                required
                value={item.amount}
                onChange={(event) =>
                  setDraft(
                    draft.map((entry, position) =>
                      position === index
                        ? { ...entry, amount: event.target.value }
                        : entry,
                    ),
                  )
                }
              />
              <Button
                type="button"
                className="button secondary"
                onClick={() =>
                  setDraft(draft.filter((_, position) => position !== index))
                }
              >
                Remove
              </Button>
            </div>
          ))}
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              className="button secondary"
              disabled={draft.length >= 12}
              onClick={() => setDraft([...draft, { dueOn: "", amount: "" }])}
            >
              Add installment
            </Button>
            <Button
              type="button"
              className="button secondary"
              onClick={() => setDraft(undefined)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              className="button primary"
              disabled={save.isPending}
            >
              {draft.length ? "Save schedule" : "Clear schedule"}
            </Button>
          </div>
        </form>
      )}
    </details>
  );
}
