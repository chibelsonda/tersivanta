import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import HostedCheckoutPanel from "@/features/finance/HostedCheckoutPanel";
import { portalApi } from "@/features/portals/portalApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";
import { money } from "@/shared/utils/format";

export default function StudentPortalPage() {
  const query = useQuery({
    queryKey: ["student-portal"],
    queryFn: portalApi.student,
  });
  const student = query.data;
  return (
    <>
      <PageHeading
        eyebrow="STUDENT PORTAL"
        title={student?.name ?? "My student record"}
        description={
          student
            ? `${student.studentNumber} · ${student.program} · ${student.yearLevel} · ${student.campus}`
            : "View your academic and financial records."
        }
        actions={
          student?.selfEnrollment && (
            <Link className="button primary" to="/app/enrollment">
              Self-enrollment
            </Link>
          )
        }
      />
      {query.isPending && <LoadingBlock />}
      {query.isError && (
        <ErrorBanner
          title="Student record unavailable"
          message={query.error.message}
          onRetry={() => query.refetch()}
        />
      )}
      {student && (
        <div className="grid gap-4 lg:grid-cols-2">
          <section className="panel space-y-3 p-4">
            <h2 className="font-semibold">Enrollment and class schedule</h2>
            {student.enrollments.length === 0 && (
              <p className="text-sm">No enrollment records.</p>
            )}
            {student.enrollments.map((item) => (
              <div
                key={item.publicId}
                className="border-t border-slate-200 pt-3 text-sm dark:border-slate-700"
              >
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <strong>
                    {item.term} · {item.status} · {item.units} units
                  </strong>
                  {item.status === "Confirmed" && (
                    <Link
                      className="button secondary"
                      to={`/app/enrollment/${item.publicId}/registration`}
                    >
                      Registration certificate
                    </Link>
                  )}
                </div>
                {item.classes.map((section, index) => (
                  <p key={`${section.section}-${index}`}>
                    {section.subject} · {section.section} · {section.days}{" "}
                    {section.start?.slice(0, 5)}–{section.end?.slice(0, 5)} ·{" "}
                    {section.room}
                  </p>
                ))}
              </div>
            ))}
          </section>
          <section className="panel space-y-2 p-4">
            <h2 className="font-semibold">Published grades</h2>
            {student.grades.length === 0 && (
              <p className="text-sm">No grades have been published.</p>
            )}
            {student.grades.map((grade, index) => (
              <p
                className="text-sm"
                key={`${grade.term}-${grade.subject}-${index}`}
              >
                {grade.term} · {grade.subject} · {grade.grade}
                {grade.remarks ? ` · ${grade.remarks}` : ""}
              </p>
            ))}
          </section>
          <section className="panel space-y-3 p-4">
            <h2 className="font-semibold">Assessments and payments</h2>
            {student.statements.length === 0 && (
              <p className="text-sm">No assessments posted.</p>
            )}
            {student.statements.map((item) => (
              <div key={item.academicTermPublicId} className="text-sm">
                <h3 className="font-semibold">{item.term}</h3>
                <p>
                  Assessed {money(item.assessed)} ·{" "}
                  {item.balance < 0 ? "Account credit" : "Balance"}{" "}
                  {money(Math.abs(item.balance))}
                </p>
                {item.installments.map((installment) => (
                  <p key={installment.sequence}>
                    Due {installment.dueOn} · {money(installment.outstanding)}{" "}
                    outstanding
                  </p>
                ))}
                {item.entries.map((entry, index) => (
                  <p key={index}>
                    {entry.type} · {entry.description} · {money(entry.amount)}{" "}
                    {entry.type === "Payment" && (
                      <Link
                        className="row-action"
                        to={`/app/payment-receipts/${entry.publicId}`}
                      >
                        Receipt
                      </Link>
                    )}
                  </p>
                ))}
                <HostedCheckoutPanel
                  studentPublicId={student.publicId}
                  academicTermPublicId={item.academicTermPublicId}
                />
              </div>
            ))}
          </section>
          <section className="panel space-y-3 p-4">
            {(
              [
                ["Clearances", student.clearances],
                ["Document requests", student.documentRequests],
                ["Scholarships", student.scholarships],
              ] as const
            ).map(([heading, items]) => (
              <div key={heading}>
                <h2 className="font-semibold">{heading}</h2>
                {items.length === 0 && <p className="text-sm">No records.</p>}
                {items.map((item, index) => (
                  <p key={index} className="text-sm">
                    {item.label} · {item.status}
                  </p>
                ))}
              </div>
            ))}
          </section>
          <section className="panel space-y-2 p-4">
            <h2 className="font-semibold">Announcements</h2>
            {student.notices.length === 0 && (
              <p className="text-sm">No current announcements.</p>
            )}
            {student.notices.map((item, index) => (
              <article key={index}>
                <h3 className="text-sm font-semibold">{item.title}</h3>
                <p className="whitespace-pre-wrap text-sm">{item.message}</p>
              </article>
            ))}
          </section>
        </div>
      )}
    </>
  );
}
