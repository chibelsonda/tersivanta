import { useQuery } from "@tanstack/react-query";
import { useParams } from "react-router-dom";
import { financeApi } from "@/features/finance/financeApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button } from "@/shared/components/FormControls";
import { date, money } from "@/shared/utils/format";

export default function PaymentReceiptPage() {
  const { publicId = "" } = useParams();
  const query = useQuery({
    queryKey: ["payment-receipt", publicId],
    queryFn: ({ signal }) => financeApi.receipt(publicId, signal),
  });
  if (query.isPending) return <LoadingBlock />;
  if (query.isError)
    return (
      <ErrorBanner
        title="Payment record unavailable"
        message={query.error.message}
        onRetry={() => query.refetch()}
      />
    );
  const receipt = query.data;

  return (
    <section className="grid max-w-3xl gap-4" id="registration-print">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <p className="text-sm">{receipt.institution}</p>
          <h1 className="text-xl font-semibold">Payment acknowledgment</h1>
        </div>
        <Button
          className="button secondary print:hidden"
          onClick={() => window.print()}
        >
          Print
        </Button>
      </div>
      <dl className="grid grid-cols-2 gap-3 text-sm">
        <div>
          <dt>Student</dt>
          <dd>
            <strong>
              {receipt.student} · {receipt.studentNumber}
            </strong>
          </dd>
        </div>
        <div>
          <dt>Academic term</dt>
          <dd>{receipt.term}</dd>
        </div>
        <div>
          <dt>Recorded on</dt>
          <dd>{date(receipt.postedAt)}</dd>
        </div>
        <div>
          <dt>Amount paid</dt>
          <dd>
            <strong>{money(receipt.amount)}</strong>
          </dd>
        </div>
        <div>
          <dt>Payment reference</dt>
          <dd>{receipt.reference}</dd>
        </div>
        {receipt.paymentMethod && (
          <div>
            <dt>Payment method</dt>
            <dd>{receipt.paymentMethod}</dd>
          </div>
        )}
      </dl>
      <p className="text-xs">Ledger reference {receipt.publicId}</p>
    </section>
  );
}
