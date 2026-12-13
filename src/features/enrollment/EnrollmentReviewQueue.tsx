import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { enrollmentApi } from "@/features/enrollment/enrollmentApi";
import type { EnrollmentReview } from "@/services/api";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button } from "@/shared/components/FormControls";

export default function EnrollmentReviewQueue({
  onOpen,
  busy,
}: {
  onOpen: (entry: EnrollmentReview) => void;
  busy: boolean;
}) {
  const [page, setPage] = useState(1);
  const queue = useQuery({
    queryKey: ["enrollment-review", page],
    queryFn: ({ signal }) => enrollmentApi.review(page, signal),
  });
  const total = queue.data?.total ?? 0;
  return (
    <section
      className="panel mb-5 space-y-3 p-4"
      aria-label="Pending enrollment review"
    >
      <h2 className="text-base font-semibold">Pending enrollment review</h2>
      {queue.isLoading && <LoadingBlock />}
      {queue.error && (
        <ErrorBanner
          title="Pending enrollments are unavailable."
          message={queue.error.message}
          onRetry={() => void queue.refetch()}
        />
      )}
      {queue.isSuccess && total === 0 && (
        <p className="text-sm">No enrollments are waiting for your review.</p>
      )}
      {(queue.data?.items.length ?? 0) > 0 && (
        <ul className="divide-y divide-slate-200 dark:divide-slate-700">
          {queue.data?.items.map((entry) => (
            <li
              key={entry.publicId}
              className="flex flex-wrap items-center justify-between gap-2 py-2"
            >
              <div className="text-sm">
                <strong>{entry.studentName}</strong>
                <p>
                  {entry.studentNumber} ·{" "}
                  {entry.status === "Approved"
                    ? "Awaiting confirmation"
                    : "Awaiting approval"}
                </p>
              </div>
              <Button
                className="button secondary"
                disabled={busy}
                aria-label={`Review enrollment for ${entry.studentName}`}
                onClick={() => onOpen(entry)}
              >
                Review
              </Button>
            </li>
          ))}
        </ul>
      )}
      {queue.data && (page > 1 || total > 10) && (
        <div className="flex flex-wrap items-center justify-end gap-2 text-sm">
          <Button
            className="button secondary"
            disabled={page === 1}
            onClick={() => setPage(page - 1)}
          >
            Previous
          </Button>
          <span>
            Page {page} of {Math.max(page, Math.ceil(total / 10))}
          </span>
          <Button
            className="button secondary"
            disabled={page * 10 >= total}
            onClick={() => setPage(page + 1)}
          >
            Next
          </Button>
        </div>
      )}
    </section>
  );
}
