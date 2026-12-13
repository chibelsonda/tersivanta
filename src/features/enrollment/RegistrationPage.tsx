import { useQuery } from "@tanstack/react-query";
import { useParams } from "react-router-dom";
import { enrollmentApi } from "@/features/enrollment/enrollmentApi";
import { getAuthenticatedUser } from "@/shared/api/client";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button } from "@/shared/components/FormControls";

export default function RegistrationPage() {
  const { publicId = "" } = useParams();
  const query = useQuery({
    queryKey: ["enrollment-registration", publicId],
    queryFn: ({ signal }) => enrollmentApi.get(publicId, signal),
  });
  const enrollment = query.data;
  if (query.isPending) return <LoadingBlock />;
  if (query.isError)
    return (
      <ErrorBanner
        title="Registration certificate unavailable"
        message={query.error.message}
        onRetry={() => query.refetch()}
      />
    );
  if (!enrollment || enrollment.status !== "Confirmed")
    return (
      <p className="empty-state">
        A certificate is available only for confirmed registrations.
      </p>
    );

  return (
    <section className="grid max-w-3xl gap-4" id="registration-print">
      <div className="flex items-center justify-between gap-3">
        <div>
          <p className="text-sm">{getAuthenticatedUser()?.institutionName}</p>
          <h1 className="text-xl font-semibold">Certificate of Registration</h1>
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
            <strong>{enrollment.student}</strong>
          </dd>
        </div>
        <div>
          <dt>Student number</dt>
          <dd>
            <strong>{enrollment.studentNumber}</strong>
          </dd>
        </div>
        <div>
          <dt>Academic term</dt>
          <dd>
            <strong>{enrollment.academicTerm}</strong>
          </dd>
        </div>
        <div>
          <dt>Total units</dt>
          <dd>
            <strong>{enrollment.totalUnits}</strong>
          </dd>
        </div>
      </dl>
      <div className="table-card">
        <table>
          <thead>
            <tr>
              <th>Subject</th>
              <th>Section</th>
              <th>Units</th>
            </tr>
          </thead>
          <tbody>
            {enrollment.items.map((item) => (
              <tr key={item.publicId}>
                <td>{item.subjectCode ?? "—"}</td>
                <td>{item.section}</td>
                <td>{item.units}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-xs">Registration reference {enrollment.publicId}</p>
    </section>
  );
}
