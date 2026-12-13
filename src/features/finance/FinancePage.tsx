import { Link } from "react-router-dom";
import DailyCollectionsPanel from "@/features/finance/DailyCollectionsPanel";
import HostedCheckoutPanel from "@/features/finance/HostedCheckoutPanel";
import PaymentMethodsPanel from "@/features/finance/PaymentMethodsPanel";
import InstallmentPlan from "@/features/finance/InstallmentPlan";
import TuitionSchedules from "@/features/finance/TuitionSchedules";
import { getAuthenticatedUser } from "@/shared/api/client";
import { useState } from "react";
import { Banknote, Check, FileText, WalletCards } from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { FinanceAccount } from "@/services/api";
import { financeApi } from "@/features/finance/financeApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { date, money } from "@/shared/utils/format";

export default function FinancePage() {
  const client = useQueryClient();
  const query = useQuery({
    queryKey: ["finance-overview"],
    queryFn: financeApi.financeOverview,
  });
  const [selectedId, setSelectedId] = useState("");
  const [paymentMethodId, setPaymentMethodId] = useState("");
  const role = getAuthenticatedUser()?.role;
  const canManage = role === "admin" || role === "accounting";
  const [correction, setCorrection] = useState<{
    payment: string;
    action: "refund" | "reverse";
    reason: string;
    amount: string;
    key: string;
  }>();
  const [amount, setAmount] = useState("");
  const [reference, setReference] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const selected = query.data?.accounts.find(
    (account) => account.studentPublicId === selectedId,
  );
  const detail = useQuery({
    queryKey: ["finance-account", selectedId, query.data?.term?.publicId],
    queryFn: () =>
      financeApi.financeAccount(selectedId, query.data!.term!.publicId),
    enabled: Boolean(selectedId && query.data?.term?.publicId),
  });
  const paymentMethods = useQuery({
    queryKey: ["finance-payment-methods", "active"],
    queryFn: ({ signal }) => financeApi.paymentMethods(signal),
    enabled: Boolean(selectedId),
  });
  const retiredMethod =
    paymentMethodId &&
    paymentMethods.data &&
    !paymentMethods.data.some((method) => method.publicId === paymentMethodId);
  function select(account: FinanceAccount) {
    setSelectedId(account.studentPublicId);
    setAmount(account.outstanding > 0 ? account.outstanding.toFixed(2) : "");
    setReference("");
    setPaymentMethodId("");
    setCorrection(undefined);
    setError("");
    setSuccess("");
  }
  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    setSuccess("");
    try {
      await action();
      await Promise.all([
        client.invalidateQueries({ queryKey: ["finance-overview"] }),
        client.invalidateQueries({ queryKey: ["daily-collections"] }),
        client.invalidateQueries({
          queryKey: ["checkout-account", selectedId],
        }),
        selectedId &&
          client.invalidateQueries({
            queryKey: ["finance-account", selectedId],
          }),
      ]);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "The finance action could not be completed.",
      );
    } finally {
      setBusy(false);
    }
  }
  return (
    <>
      <PageHeading
        eyebrow="FINANCE"
        title="Student finance"
        description="Generate assessments from official enrollment and post payments with an idempotent ledger."
        actions={
          query.data?.term && (
            <span className="workflow-state">
              <span className="live-dot" />
              {query.data.term.label}
            </span>
          )
        }
      />
      {canManage && query.data?.term && (
        <TuitionSchedules term={query.data.term.publicId} />
      )}
      {canManage && <DailyCollectionsPanel />}
      {role === "admin" && <PaymentMethodsPanel />}
      {query.isError ? (
        <ErrorBanner
          title="Finance data is unavailable."
          message="Connect the institution API to load scoped student accounts."
          onRetry={() => query.refetch()}
        />
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : (
        query.data && (
          <>
            <>
              {success && (
                <div className="success-strip">
                  <Check size={16} /> {success}
                </div>
              )}
              {error && (
                <ErrorBanner
                  title="Finance action could not be completed."
                  message={error}
                  onRetry={() => setError("")}
                />
              )}
            </>
            <div className="finance-summary">
              <div>
                <span>Assessed</span>
                <strong>{money(query.data.totals.assessed)}</strong>
              </div>
              <div>
                <span>Paid</span>
                <strong className="positive-value">
                  {money(query.data.totals.paid)}
                </strong>
              </div>
              <div>
                <span>Outstanding</span>
                <strong className="warning-value">
                  {money(query.data.totals.outstanding)}
                </strong>
              </div>
              <div>
                <span>Accounts</span>
                <strong>{query.data.accounts.length}</strong>
              </div>
            </div>
            <section className="finance-layout">
              <div className="table-card finance-table">
                <div className="schedule-table-heading">
                  <div>
                    <p className="eyebrow">STUDENT ACCOUNTS</p>
                    <h2>{query.data.accounts.length} accounts</h2>
                  </div>
                  <span className="toolbar-count">
                    Select an account to assess or post payment
                  </span>
                </div>
                <table>
                  <thead>
                    <tr>
                      <th>Student</th>
                      <th>Units</th>
                      <th>Assessed</th>
                      <th>Paid</th>
                      <th>Outstanding</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {query.data.accounts.map((account) => (
                      <tr
                        key={account.studentPublicId}
                        className={
                          selectedId === account.studentPublicId
                            ? "selected-row"
                            : ""
                        }
                        onClick={() => select(account)}
                      >
                        <td>
                          <strong>{account.studentName}</strong>
                          <small>
                            {account.studentNumber} · {account.program}
                          </small>
                        </td>
                        <td>{account.totalUnits}</td>
                        <td>{money(account.assessed)}</td>
                        <td className="positive-value">
                          {money(account.paid)}
                        </td>
                        <td className="warning-value">
                          {money(account.outstanding)}
                        </td>
                        <td>
                          <span
                            className={`status ${account.status !== "Paid" && account.status !== "Not assessed" ? "pending" : ""}`}
                          >
                            {account.status}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <aside className="panel finance-editor">
                <div className="panel-heading">
                  <div>
                    <p className="eyebrow">ACCOUNT ACTIONS</p>
                    <h2>{selected?.studentName ?? "Select a student"}</h2>
                  </div>
                  <WalletCards size={18} />
                </div>
                {selected ? (
                  <>
                    <p className="editor-subject">
                      {selected.studentNumber} · {selected.program}
                    </p>
                    <div className="finance-account-callout">
                      <span>Outstanding balance</span>
                      <strong>{money(selected.outstanding)}</strong>
                    </div>
                    <div className="finance-section">
                      <p className="eyebrow">GENERATE ASSESSMENT</p>
                      <p className="text-sm">
                        Uses the saved program or term tuition schedule.
                      </p>
                      <Button
                        className="button secondary full"
                        disabled={busy || selected.totalUnits === 0}
                        onClick={() =>
                          run(async () => {
                            await financeApi.generateAssessment({
                              studentPublicId: selected.studentPublicId,
                              academicTermPublicId: query.data!.term!.publicId,
                            });
                            setSuccess(
                              "Assessment generated from confirmed enrollment units.",
                            );
                          })
                        }
                      >
                        <FileText size={15} /> Generate assessment
                      </Button>
                    </div>
                    <div className="finance-section">
                      <p className="eyebrow">POST PAYMENT</p>
                      <label className="form-label compact-label">
                        Amount
                        <Input
                          value={amount}
                          type="number"
                          min="0.01"
                          max={selected.outstanding}
                          step="0.01"
                          onChange={(event) => setAmount(event.target.value)}
                        />
                      </label>
                      <label className="form-label compact-label">
                        Reference
                        <Input
                          value={reference}
                          placeholder="OR-2026-0001"
                          maxLength={80}
                          onChange={(event) => setReference(event.target.value)}
                        />
                      </label>
                      {paymentMethods.error && (
                        <ErrorBanner
                          title="Payment methods are unavailable."
                          message={paymentMethods.error.message}
                          onRetry={() => void paymentMethods.refetch()}
                        />
                      )}
                      {((paymentMethods.data?.length ?? 0) > 0 ||
                        paymentMethodId) && (
                        <label className="form-label compact-label">
                          Payment method
                          <Select
                            aria-label="Payment method"
                            value={paymentMethodId}
                            onChange={(event) =>
                              setPaymentMethodId(event.target.value)
                            }
                          >
                            <option value="">Unspecified</option>
                            {retiredMethod && (
                              <option value={paymentMethodId} disabled>
                                Retired method
                              </option>
                            )}
                            {paymentMethods.data?.map((method) => (
                              <option
                                key={method.publicId}
                                value={method.publicId}
                              >
                                {method.name}
                              </option>
                            ))}
                          </Select>
                        </label>
                      )}
                      <Button
                        className="button primary full"
                        disabled={
                          busy ||
                          selected.outstanding <= 0 ||
                          !reference ||
                          Boolean(retiredMethod)
                        }
                        onClick={() =>
                          run(async () => {
                            await financeApi.postPayment({
                              studentPublicId: selected.studentPublicId,
                              academicTermPublicId: query.data!.term!.publicId,
                              amount: Number(amount),
                              reference,
                              idempotencyKey: `payment-${reference.trim()}`,
                              paymentMethodPublicId:
                                paymentMethodId || undefined,
                            });
                            setSuccess("Payment posted to the student ledger.");
                          })
                        }
                      >
                        <Banknote size={15} /> Post payment
                      </Button>
                    </div>
                    {detail.data?.assessment && query.data.term && (
                      <HostedCheckoutPanel
                        studentPublicId={selected.studentPublicId}
                        academicTermPublicId={query.data.term.publicId}
                      />
                    )}
                    {detail.data?.assessment && (
                      <InstallmentPlan
                        key={detail.data.assessment.publicId}
                        assessmentId={detail.data.assessment.publicId}
                        canManage={canManage}
                        installments={detail.data.installments}
                      />
                    )}
                    {detail.data?.ledgerEntries.length ? (
                      <div className="finance-ledger">
                        <p className="eyebrow">RECENT LEDGER</p>
                        {detail.data.ledgerEntries.slice(0, 4).map((entry) => (
                          <div key={entry.publicId}>
                            <span>
                              <strong>{entry.entryType}</strong>
                              <small>
                                {entry.reference || entry.description} ·{" "}
                                {date(entry.postedAt)}
                                {entry.paymentMethod &&
                                  ` · ${entry.paymentMethod}`}
                              </small>
                            </span>
                            <b
                              className={
                                entry.amount < 0 ? "positive-value" : ""
                              }
                            >
                              {money(Math.abs(entry.amount))}
                            </b>
                            {entry.entryType === "Payment" && (
                              <Link
                                className="button secondary compact"
                                to={`/app/payment-receipts/${entry.publicId}`}
                              >
                                Receipt
                              </Link>
                            )}
                            {canManage &&
                              entry.entryType === "Payment" &&
                              entry.hostedProviderPayment && (
                                <span className="text-xs text-slate-600 dark:text-slate-300">
                                  Provider refund required
                                </span>
                              )}
                            {canManage &&
                              entry.entryType === "Payment" &&
                              !entry.hostedProviderPayment && (
                                <Button
                                  className="button secondary compact"
                                  onClick={() =>
                                    setCorrection({
                                      payment: entry.publicId,
                                      action: "refund",
                                      reason: "",
                                      amount: "",
                                      key: crypto.randomUUID(),
                                    })
                                  }
                                >
                                  Correct payment
                                </Button>
                              )}
                          </div>
                        ))}
                      </div>
                    ) : null}
                    {correction && (
                      <form
                        className="finance-section"
                        onSubmit={(event) => {
                          event.preventDefault();
                          void run(async () => {
                            await financeApi.correctPayment(
                              correction.payment,
                              correction.action,
                              {
                                amount:
                                  correction.action === "refund"
                                    ? Number(correction.amount)
                                    : undefined,
                                reason: correction.reason,
                                idempotencyKey: correction.key,
                              },
                            );
                            setCorrection(undefined);
                            setSuccess("Payment correction posted.");
                          });
                        }}
                      >
                        <p className="eyebrow">PAYMENT CORRECTION</p>
                        <label className="form-label compact-label">
                          Action
                          <Select
                            value={correction.action}
                            onChange={(event) =>
                              setCorrection({
                                ...correction,
                                action:
                                  event.target.value === "reverse"
                                    ? "reverse"
                                    : "refund",
                              })
                            }
                          >
                            <option value="refund">Record a refund</option>
                            <option value="reverse">Reverse payment</option>
                          </Select>
                        </label>
                        {correction.action === "refund" && (
                          <label className="form-label compact-label">
                            Refund amount
                            <Input
                              type="number"
                              min="0.01"
                              step="0.01"
                              required
                              value={correction.amount}
                              onChange={(event) =>
                                setCorrection({
                                  ...correction,
                                  amount: event.target.value,
                                })
                              }
                            />
                          </label>
                        )}
                        <label className="form-label compact-label">
                          Reason
                          <Input
                            required
                            maxLength={400}
                            value={correction.reason}
                            onChange={(event) =>
                              setCorrection({
                                ...correction,
                                reason: event.target.value,
                              })
                            }
                          />
                        </label>
                        <Button
                          className="button secondary"
                          type="button"
                          disabled={busy}
                          onClick={() => setCorrection(undefined)}
                        >
                          Cancel
                        </Button>
                        <Button
                          className="button primary"
                          type="submit"
                          disabled={busy}
                        >
                          Post correction
                        </Button>
                      </form>
                    )}
                    {detail.data?.paymentTransactions.length ? (
                      <div className="finance-ledger">
                        <p className="eyebrow">INTEGRATED PAYMENTS</p>
                        {detail.data.paymentTransactions
                          .slice(0, 4)
                          .map((item) => (
                            <div key={item.publicId}>
                              <span>
                                <strong>{item.status}</strong>
                                <small>
                                  {item.provider === "paymongo-hosted"
                                    ? "PayMongo"
                                    : item.provider}{" "}
                                  · {item.externalPaymentId}
                                </small>
                              </span>
                              <b>{money(item.amount)}</b>
                            </div>
                          ))}
                      </div>
                    ) : null}
                  </>
                ) : (
                  <div className="profile-empty">
                    <WalletCards size={20} />
                    <span>
                      Choose a student account to view finance actions.
                    </span>
                  </div>
                )}
              </aside>
            </section>
          </>
        )
      )}
    </>
  );
}
