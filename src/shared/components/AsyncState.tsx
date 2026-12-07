import { CircleAlert, RefreshCw } from "lucide-react";
import type { ReactNode } from "react";
import { Button } from "@/shared/components/FormControls";

export function LoadingBlock() {
  return (
    <div className="loading-block">
      <div className="skeleton wide" />
      <div className="skeleton form-skeleton" />
    </div>
  );
}

export function ErrorBanner({
  title,
  message,
  onRetry,
}: {
  title: string;
  message: string;
  onRetry: () => void;
}) {
  return (
    <div className="connection-banner">
      <CircleAlert size={18} />
      <div>
        <strong>{title}</strong>
        <span>{message}</span>
      </div>
      <Button className="button secondary" onClick={onRetry}>
        <RefreshCw size={15} /> Retry
      </Button>
    </div>
  );
}

export function SuccessStrip({ children }: { children: ReactNode }) {
  return <div className="success-strip">{children}</div>;
}
