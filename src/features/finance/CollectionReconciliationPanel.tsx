import {
  Dialog,
  DialogPanel,
  DialogTitle,
  Disclosure,
  DisclosureButton,
  DisclosurePanel,
} from "@headlessui/react";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { financeApi } from "@/features/finance/financeApi";
import type {
  CollectionReconciliation,
  DailyCollections,
} from "@/services/api";
import {
  ErrorBanner,
  LoadingBlock,
  SuccessStrip,
} from "@/shared/components/AsyncState";
import { Button, Input, Textarea } from "@/shared/components/FormControls";
import { money } from "@/shared/utils/format";

const receiptTime = new Intl.DateTimeFormat("en-PH", {
  timeZone: "Asia/Manila",
  dateStyle: "medium",
  timeStyle: "short",
});

const schema = z.object({
  verifiedNet: z
    .string()
    .trim()
    .regex(
      /^-?\d{1,12}(\.\d{1,2})?$/,
      "Enter a peso amount with up to two decimal places.",
    ),
  sourceReference: z
    .string()
    .trim()
    .min(1, "Enter the reconciliation reference.")
    .max(120),
  notes: z.string().trim().max(500),
});
type Values = z.infer<typeof schema>;

function ReconciliationDetails({ entry }: { entry: CollectionReconciliation }) {
  return (
    <div className="space-y-2 text-sm">
      <p>
        {entry.recordedBy} · {receiptTime.format(new Date(entry.recordedAtUtc))}
      </p>
      <dl className="grid gap-2 sm:grid-cols-3">
        {(
          [
            ["Ledger net", entry.ledgerNet],
            ["Verified net", entry.verifiedNet],
            ["Difference", entry.difference],
          ] as const
        ).map(([label, amount]) => (
          <div key={label}>
            <dt className="text-slate-600 dark:text-slate-300">{label}</dt>
            <dd className="font-semibold tabular-nums">{money(amount)}</dd>
          </div>
        ))}
      </dl>
      <p className="break-words">Reference · {entry.sourceReference}</p>
      {entry.notes && (
        <p className="whitespace-pre-wrap break-words">{entry.notes}</p>
      )}
    </div>
  );
}

function ReconciliationHistory({
  date,
  campusPublicId,
  departmentPublicId,
}: {
  date: string;
  campusPublicId: string | null;
  departmentPublicId: string | null;
}) {
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const history = useQuery({
    queryKey: [
      "collection-reconciliations",
      date,
      campusPublicId,
      departmentPublicId,
      page,
    ],
    queryFn: ({ signal }) =>
      financeApi.reconciliationHistory(
        { date, campusPublicId, departmentPublicId, page, pageSize },
        signal,
      ),
  });

  return (
    <div className="mt-2 space-y-2">
      {history.isLoading && <LoadingBlock />}
      {history.error && (
        <ErrorBanner
          title="Reconciliation history is unavailable."
          message={history.error.message}
          onRetry={() => void history.refetch()}
        />
      )}
      {history.data?.items.map((entry) => (
        <details
          key={entry.publicId}
          className="rounded-md border border-slate-200 p-2 dark:border-slate-700"
        >
          <summary className="cursor-pointer text-sm font-medium">
            Review {entry.revision} ·{" "}
            {entry.difference === 0 ? "Matched" : "Difference recorded"}
          </summary>
          <div className="mt-2">
            <ReconciliationDetails entry={entry} />
            <p className="mt-2 text-xs text-slate-600 dark:text-slate-300">
              {entry.entryCount} entries · {money(entry.ledgerPayments)}{" "}
              payments · {money(entry.ledgerRefunds)} refunds ·{" "}
              {money(entry.ledgerReversals)} reversals
            </p>
          </div>
        </details>
      ))}
      {history.data && history.data.total > pageSize && (
        <div className="flex flex-wrap items-center justify-end gap-2 text-sm">
          <Button
            className="button secondary"
            disabled={page === 1}
            onClick={() => setPage(page - 1)}
          >
            Previous reviews
          </Button>
          <span>
            Page {page} · {history.data.total} reviews
          </span>
          <Button
            className="button secondary"
            disabled={page * pageSize >= history.data.total}
            onClick={() => setPage(page + 1)}
          >
            Next reviews
          </Button>
        </div>
      )}
    </div>
  );
}

function RecordReconciliation({
  report,
  onClose,
  onSaved,
}: {
  report: DailyCollections;
  onClose: () => void;
  onSaved: () => void;
}) {
  const client = useQueryClient();
  const [snapshot, setSnapshot] = useState(report);
  const submission = useRef<{ fingerprint: string; publicId: string } | null>(
    null,
  );
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { verifiedNet: "", sourceReference: "", notes: "" },
  });
  const latestRevision = report.latestReconciliation?.revision ?? 0;
  const expectedRevision = snapshot.latestReconciliation?.revision ?? 0;
  const changed =
    report.snapshotToken !== snapshot.snapshotToken ||
    latestRevision !== expectedRevision;
  const errors = form.formState.errors;
  const save = useMutation({
    mutationFn: financeApi.saveReconciliation,
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: ["daily-collections"] }),
        client.invalidateQueries({ queryKey: ["collection-reconciliations"] }),
      ]);
      onSaved();
    },
    onError: async () => {
      await client.invalidateQueries({ queryKey: ["daily-collections"] });
    },
  });

  function submit(values: Values) {
    if (changed || save.isPending) return;
    const verifiedNet = Number(values.verifiedNet);
    if (verifiedNet !== snapshot.net && !values.notes) {
      form.setError("notes", {
        message:
          "Explain the difference between the verified net and the ledger.",
      });
      return;
    }
    const payload = {
      date: snapshot.date,
      campusPublicId: snapshot.scope.campusPublicId,
      departmentPublicId: snapshot.scope.departmentPublicId,
      expectedRevision,
      snapshotToken: snapshot.snapshotToken,
      verifiedNet,
      sourceReference: values.sourceReference,
      notes: values.notes,
    };
    const fingerprint = JSON.stringify(payload);
    if (submission.current?.fingerprint !== fingerprint) {
      submission.current = { fingerprint, publicId: crypto.randomUUID() };
    }
    save.mutate({ ...payload, publicId: submission.current.publicId });
  }

  return (
    <Dialog
      open
      onClose={() => {
        if (!save.isPending) onClose();
      }}
      className="relative z-50"
    >
      <div className="fixed inset-0 bg-slate-950/50" aria-hidden="true" />
      <div className="fixed inset-0 grid place-items-center overflow-y-auto p-4">
        <DialogPanel className="w-full max-w-lg rounded-lg border border-slate-200 bg-white p-5 shadow-lg dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100">
          <DialogTitle className="text-lg font-semibold">
            Record collection reconciliation
          </DialogTitle>
          <p className="mb-4 mt-2 text-sm">
            Posting date {snapshot.date} · Ledger net {money(snapshot.net)}
          </p>
          {changed && (
            <div className="mb-4 space-y-2 rounded-lg border border-amber-400 p-3 text-sm">
              <p role="alert">
                The ledger or the last reconciliation has changed.
              </p>
              <Button
                className="button secondary"
                disabled={save.isPending}
                onClick={() => {
                  setSnapshot(report);
                  save.reset();
                }}
              >
                Review updated totals
              </Button>
            </div>
          )}
          {save.error && !changed && (
            <p
              role="alert"
              className="mb-3 text-sm text-red-700 dark:text-red-300"
            >
              {save.error.message}
            </p>
          )}
          <form className="space-y-3" onSubmit={form.handleSubmit(submit)}>
            <label className="form-label">
              Verified net (PHP)
              <Input
                autoComplete="off"
                inputMode="decimal"
                required
                invalid={Boolean(errors.verifiedNet)}
                aria-describedby={
                  errors.verifiedNet ? "verified-net-error" : undefined
                }
                disabled={save.isPending}
                {...form.register("verifiedNet")}
              />
            </label>
            {errors.verifiedNet && (
              <p
                id="verified-net-error"
                role="alert"
                className="text-sm text-red-700 dark:text-red-300"
              >
                {errors.verifiedNet.message}
              </p>
            )}
            <label className="form-label">
              Source reference
              <Input
                required
                maxLength={120}
                placeholder="Register report or settlement batch reference"
                invalid={Boolean(errors.sourceReference)}
                aria-describedby={
                  errors.sourceReference ? "source-reference-error" : undefined
                }
                disabled={save.isPending}
                {...form.register("sourceReference")}
              />
            </label>
            {errors.sourceReference && (
              <p
                id="source-reference-error"
                role="alert"
                className="text-sm text-red-700 dark:text-red-300"
              >
                {errors.sourceReference.message}
              </p>
            )}
            <label className="form-label">
              Notes
              <Textarea
                maxLength={500}
                rows={3}
                placeholder="Explain any difference"
                invalid={Boolean(errors.notes)}
                aria-describedby={
                  errors.notes ? "reconciliation-notes-error" : undefined
                }
                disabled={save.isPending}
                {...form.register("notes")}
              />
            </label>
            {errors.notes && (
              <p
                id="reconciliation-notes-error"
                role="alert"
                className="text-sm text-red-700 dark:text-red-300"
              >
                {errors.notes.message}
              </p>
            )}
            <div className="flex flex-wrap justify-end gap-2">
              <Button
                className="button secondary"
                type="button"
                disabled={save.isPending}
                onClick={onClose}
              >
                Cancel
              </Button>
              <Button
                className="button primary"
                type="submit"
                disabled={save.isPending || changed}
              >
                {save.isPending ? "Recording…" : "Save reconciliation"}
              </Button>
            </div>
          </form>
        </DialogPanel>
      </div>
    </Dialog>
  );
}

export default function CollectionReconciliationPanel({
  report,
}: {
  report: DailyCollections;
}) {
  const [recording, setRecording] = useState(false);
  const [saved, setSaved] = useState(false);
  const latest = report.latestReconciliation;
  return (
    <section
      aria-label="Collection reconciliation"
      className="space-y-3 rounded-lg border border-slate-200 p-4 dark:border-slate-700"
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h3 className="font-semibold">Reconciliation</h3>
          <p className="text-sm text-slate-600 dark:text-slate-300">
            {report.reconciliationNeedsReview
              ? "Ledger changed since the last review"
              : !latest
                ? "Awaiting reconciliation"
                : latest.difference === 0
                  ? "Matched"
                  : "Difference recorded"}
          </p>
        </div>
        {report.canReconcile && (
          <Button
            className="button secondary"
            onClick={() => {
              setSaved(false);
              setRecording(true);
            }}
          >
            {latest ? "Record another review" : "Record reconciliation"}
          </Button>
        )}
      </div>
      {saved && <SuccessStrip>Reconciliation recorded.</SuccessStrip>}
      {latest && (
        <>
          <ReconciliationDetails entry={latest} />
          <Disclosure>
            <DisclosureButton as={Button} className="button secondary">
              Reconciliation history
            </DisclosureButton>
            <DisclosurePanel>
              <ReconciliationHistory
                date={report.date}
                campusPublicId={report.scope.campusPublicId}
                departmentPublicId={report.scope.departmentPublicId}
              />
            </DisclosurePanel>
          </Disclosure>
        </>
      )}
      {recording && (
        <RecordReconciliation
          report={report}
          onClose={() => setRecording(false)}
          onSaved={() => {
            setRecording(false);
            setSaved(true);
          }}
        />
      )}
    </section>
  );
}
