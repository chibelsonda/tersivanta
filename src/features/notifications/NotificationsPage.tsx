import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { request, requestBlob } from "@/shared/api/client";
import type { WorkflowNotification } from "@/services/api";
import { Button } from "@/shared/components/FormControls";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";
import { date } from "@/shared/utils/format";

export default function NotificationsPage() {
  const client = useQueryClient();
  const notices = useQuery({
    queryKey: ["inbox"],
    queryFn: ({ signal }) =>
      request<WorkflowNotification[]>("/notifications", { signal }),
  });
  const read = useMutation({
    mutationFn: (id: string) =>
      requestBlob(`/notifications/${id}/read`, { method: "POST" }),
    async onSuccess() {
      await client.invalidateQueries({ queryKey: ["inbox"] });
    },
  });
  return (
    <>
      <PageHeading
        eyebrow="YOUR ACCOUNT"
        title="Notifications"
        description="Updates from your institutional workflows."
      />
      {notices.isPending && <LoadingBlock />}
      {notices.isError && (
        <ErrorBanner
          title="Notifications unavailable"
          message={notices.error.message}
          onRetry={() => notices.refetch()}
        />
      )}
      {read.error && (
        <p className="text-sm text-red-600" role="alert">
          {read.error.message}
        </p>
      )}
      {notices.data?.length === 0 && (
        <p className="empty-state">You have no notifications.</p>
      )}
      {notices.data && notices.data.length > 0 && (
        <ul className="panel divide-y divide-slate-200 dark:divide-slate-700">
          {notices.data.map((item) => (
            <li
              key={item.publicId}
              className="flex flex-wrap items-center justify-between gap-2 px-4 py-3 text-sm"
            >
              <div>
                <h2 className="font-semibold">{item.title}</h2>
                <p>{item.message}</p>
                <small>{date(item.createdAtUtc)}</small>
              </div>
              {!item.readAtUtc && (
                <Button
                  className="button secondary"
                  disabled={read.isPending}
                  onClick={() => read.mutate(item.publicId)}
                >
                  Mark as read
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
