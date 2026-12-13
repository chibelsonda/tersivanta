import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { financeApi } from "@/features/finance/financeApi";
import type {
  CheckoutAccountIdentifiers,
  HostedCheckout,
} from "@/services/api";
import { getAuthenticatedUser } from "@/shared/api/client";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input } from "@/shared/components/FormControls";
import { money } from "@/shared/utils/format";

const labels: Record<HostedCheckout["status"], string> = {
  Creating: "Checkout is being prepared",
  Pending: "Awaiting payment confirmation",
  Expired: "Checkout closed",
  Completed: "Payment recorded",
  Failed: "Checkout could not be opened",
};

type Command =
  | { type: "begin"; requestId: string; amount: number }
  | { type: "refresh" | "expire"; publicId: string }
  | { type: "recover"; publicId: string; sessionId: string };

function CheckoutControls({
  account,
  liveMode,
}: {
  account: CheckoutAccountIdentifiers;
  liveMode: boolean;
}) {
  const client = useQueryClient();
  const [amount, setAmount] = useState<string | null>(null);
  const [recoveryId, setRecoveryId] = useState("");
  const attempt = useRef<{ amount: number; requestId: string } | null>(null);
  const queryKey = [
    "checkout-account",
    account.studentPublicId,
    account.academicTermPublicId,
  ];
  const query = useQuery({
    queryKey,
    queryFn: ({ signal }) => financeApi.checkoutAccount(account, signal),
    refetchInterval: (result) =>
      result.state.data?.checkout?.status === "Pending" ? 15000 : false,
  });
  const checkout = query.data?.checkout;
  const balance = query.data?.balance ?? 0;
  const entry = amount ?? (balance >= 1 ? balance.toFixed(2) : "");
  const open =
    checkout?.status === "Creating" || checkout?.status === "Pending";
  const inMode = checkout?.liveMode === liveMode;
  const role = getAuthenticatedUser()?.role;
  const canRecover = role === "admin" || role === "accounting";
  const settledId =
    checkout?.status === "Completed" ? checkout.publicId : undefined;

  useEffect(() => {
    if (!settledId) return;
    void Promise.all([
      client.invalidateQueries({ queryKey: ["finance-overview"] }),
      client.invalidateQueries({
        queryKey: [
          "finance-account",
          account.studentPublicId,
          account.academicTermPublicId,
        ],
      }),
      client.invalidateQueries({ queryKey: ["student-portal"] }),
      client.invalidateQueries({ queryKey: ["daily-collections"] }),
    ]);
  }, [
    client,
    account.studentPublicId,
    account.academicTermPublicId,
    settledId,
  ]);

  const action = useMutation({
    mutationFn: (command: Command) =>
      command.type === "begin"
        ? financeApi.beginCheckout({
            ...account,
            requestId: command.requestId,
            amount: command.amount,
          })
        : financeApi.updateCheckout(
            command.publicId,
            command.type,
            command.type === "recover" ? command.sessionId : undefined,
          ),
    onSuccess: (result) => {
      if (result.status === "Completed" || result.status === "Expired") {
        setAmount(null);
        attempt.current = null;
      }
    },
    onSettled: () => client.invalidateQueries({ queryKey }),
  });

  function begin() {
    if (checkout?.status === "Creating") {
      action.mutate({
        type: "begin",
        requestId: checkout.publicId,
        amount: checkout.amount,
      });
      return;
    }
    const requested = Number(entry);
    if (
      attempt.current?.amount !== requested ||
      attempt.current.requestId === checkout?.publicId
    ) {
      attempt.current = { amount: requested, requestId: crypto.randomUUID() };
    }
    action.mutate({ type: "begin", ...attempt.current });
  }

  if (query.isLoading) return <LoadingBlock />;
  if (query.error)
    return (
      <ErrorBanner
        title="Checkout status is unavailable."
        message={query.error.message}
        onRetry={() => void query.refetch()}
      />
    );
  if (!checkout && balance < 1) return null;

  return (
    <section
      aria-label="PayMongo checkout"
      className="my-3 space-y-3 rounded-lg border border-slate-200 p-3 dark:border-slate-700"
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h4 className="font-semibold">PayMongo checkout</h4>
        {!liveMode && (
          <span className="text-sm text-slate-600 dark:text-slate-300">
            Sandbox
          </span>
        )}
      </div>
      {checkout && (
        <p className="text-sm" role="status">
          {labels[checkout.status]} · {money(checkout.amount)}
          {checkout.liveMode ? "" : " · Sandbox"}
        </p>
      )}
      {balance < 0 && (
        <p className="text-sm">Account credit {money(-balance)}</p>
      )}
      {open && !inMode && (
        <p className="text-sm">
          Accounting must check this session with its original PayMongo account.
        </p>
      )}
      {action.error && (
        <p className="text-sm text-red-700 dark:text-red-300" role="alert">
          {action.error.message}
        </p>
      )}
      {!action.error && checkout?.failureReason && (
        <p className="text-sm" role="alert">
          {checkout.failureReason}
        </p>
      )}
      {checkout?.status === "Pending" && inMode && (
        <div className="flex flex-wrap gap-2">
          {checkout.checkoutUrl && (
            <a
              className="button primary"
              href={checkout.checkoutUrl}
              rel="noreferrer"
            >
              Continue to PayMongo
            </a>
          )}
          <Button
            className="button secondary"
            disabled={action.isPending}
            onClick={() =>
              action.mutate({ type: "refresh", publicId: checkout.publicId })
            }
          >
            Check payment status
          </Button>
          <Button
            className="button secondary"
            disabled={action.isPending}
            onClick={() =>
              action.mutate({ type: "expire", publicId: checkout.publicId })
            }
          >
            Close checkout
          </Button>
        </div>
      )}
      {checkout?.status === "Creating" && inMode && (
        <>
          <Button
            className="button secondary"
            disabled={action.isPending}
            onClick={begin}
          >
            Retry opening checkout
          </Button>
          {canRecover && (
            <form
              className="space-y-2"
              onSubmit={(event) => {
                event.preventDefault();
                action.mutate({
                  type: "recover",
                  publicId: checkout.publicId,
                  sessionId: recoveryId.trim(),
                });
              }}
            >
              <label className="form-label">
                PayMongo session ID from the provider dashboard
                <Input
                  value={recoveryId}
                  maxLength={120}
                  placeholder="cs_…"
                  onChange={(event) => setRecoveryId(event.target.value)}
                />
              </label>
              <Button
                className="button secondary"
                type="submit"
                disabled={
                  action.isPending ||
                  !/^cs_[A-Za-z0-9_]+$/.test(recoveryId.trim())
                }
              >
                Recover checkout
              </Button>
            </form>
          )}
        </>
      )}
      {!open && balance >= 1 && (
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            begin();
          }}
        >
          <label className="form-label">
            Checkout amount (PHP)
            <Input
              type="number"
              inputMode="decimal"
              min="1"
              step="0.01"
              max={balance}
              value={entry}
              required
              onChange={(event) => setAmount(event.target.value)}
            />
          </label>
          <Button
            className="button primary"
            type="submit"
            disabled={action.isPending}
          >
            {action.isPending ? "Opening checkout…" : "Open PayMongo checkout"}
          </Button>
        </form>
      )}
    </section>
  );
}

export default function HostedCheckoutPanel(
  account: CheckoutAccountIdentifiers,
) {
  const availability = useQuery({
    queryKey: ["checkout-availability"],
    queryFn: ({ signal }) => financeApi.checkoutAvailability(signal),
  });
  if (availability.error)
    return (
      <ErrorBanner
        title="Online payment availability could not be checked."
        message={availability.error.message}
        onRetry={() => void availability.refetch()}
      />
    );
  if (!availability.data?.available) return null;
  return (
    <CheckoutControls
      key={`${account.studentPublicId}:${account.academicTermPublicId}`}
      account={account}
      liveMode={availability.data.liveMode}
    />
  );
}
