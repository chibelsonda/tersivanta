import AcademicHistoryPanel from "@/features/students/AcademicHistoryPanel";
import { getAuthenticatedUser } from "@/shared/api/client";
import {
  ArrowLeft,
  BookOpen,
  CheckCircle2,
  ClipboardList,
  GraduationCap,
  UserRound,
} from "lucide-react";
import type { ReactNode } from "react";
import { Link, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { studentsApi } from "@/features/students/studentsApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";
import { date, initials } from "@/shared/utils/format";

export default function StudentProfilePage() {
  const { publicId = "" } = useParams();
  const query = useQuery({
    queryKey: ["student", publicId],
    queryFn: () => studentsApi.student(publicId),
    enabled: Boolean(publicId),
  });
  const student = query.data;
  const canManage = ["admin", "registrar"].includes(
    getAuthenticatedUser()?.role ?? "",
  );
  return (
    <>
      <PageHeading
        eyebrow="STUDENT 360"
        title={student?.name ?? "Student profile"}
        description="A connected view of identity, admission history and official enrollment records."
        actions={
          student && (
            <span className="workflow-state">
              <span className="live-dot" />
              {student.status}
            </span>
          )
        }
      />
      {
        <Link to="/app/students" className="back-link">
          <ArrowLeft size={14} /> Student directory
        </Link>
      }
      {query.isError ? (
        <ErrorBanner
          title="Student profile is unavailable."
          message="Connect the institution API or verify that this record is in your authorized scope."
          onRetry={() => query.refetch()}
        />
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : (
        student && (
          <section className="student-profile-layout">
            <div className="student-profile-main">
              <section className="panel student-identity-card">
                <div className="student-identity-heading">
                  <span className="avatar profile-avatar">
                    {initials(student.name)}
                  </span>
                  <div>
                    <p className="eyebrow">OFFICIAL STUDENT RECORD</p>
                    <h2>{student.name}</h2>
                    <p>
                      {student.studentNumber} · {student.email}
                    </p>
                  </div>
                  <span className="status">{student.status}</span>
                </div>
                <div className="detail-grid">
                  <div>
                    <span>Program</span>
                    <strong>{student.program}</strong>
                  </div>
                  <div>
                    <span>Year level</span>
                    <strong>{student.yearLevel}</strong>
                  </div>
                  <div>
                    <span>Campus</span>
                    <strong>{student.campus}</strong>
                  </div>
                  <div>
                    <span>Email</span>
                    <strong>{student.email}</strong>
                  </div>
                </div>
              </section>
              <History
                title="Admission history"
                eyebrow="CONNECTED RECORDS"
                icon={<ClipboardList size={18} />}
                rows={student.admissionHistory.map((record) => ({
                  key: record.publicId,
                  icon: <GraduationCap size={16} />,
                  title: record.applicationNumber,
                  detail: `${record.program} · Submitted ${date(record.submittedAt)}`,
                  meta: record.latestDecision ?? record.status,
                  submeta: record.status,
                }))}
                empty="No converted admission record is linked to this student yet."
                emptyIcon={<ClipboardList size={20} />}
              />
              <History
                title="Enrollment history"
                eyebrow="ACADEMIC PROGRESS"
                icon={<BookOpen size={18} />}
                rows={student.enrollmentHistory.map((record) => ({
                  key: record.publicId,
                  icon: <BookOpen size={16} />,
                  title: record.academicTerm,
                  detail: `${record.itemCount} class${record.itemCount === 1 ? "" : "es"} registered`,
                  meta: `${record.totalUnits} units`,
                  submeta: record.status,
                }))}
                empty="No enrollment history is available for this student."
                emptyIcon={<BookOpen size={20} />}
              />
              {canManage && (
                <AcademicHistoryPanel studentId={student.publicId} />
              )}
            </div>
            <aside className="panel student-profile-aside">
              <div className="panel-heading">
                <div>
                  <p className="eyebrow">RECORD SUMMARY</p>
                  <h2>At a glance</h2>
                </div>
                <UserRound size={18} />
              </div>
              <div className="profile-summary">
                <div>
                  <span>Student number</span>
                  <strong>{student.studentNumber}</strong>
                </div>
                <div>
                  <span>Current program</span>
                  <strong>{student.program}</strong>
                </div>
                <div>
                  <span>Admissions linked</span>
                  <strong>{student.admissionHistory.length}</strong>
                </div>
                <div>
                  <span>Enrollments recorded</span>
                  <strong>{student.enrollmentHistory.length}</strong>
                </div>
              </div>
              <div className="profile-note">
                <CheckCircle2 size={17} />
                <span>
                  This profile is read from institution-scoped authoritative
                  records.
                </span>
              </div>
            </aside>
          </section>
        )
      )}
    </>
  );
}

function History({
  title,
  eyebrow,
  icon,
  rows,
  empty,
  emptyIcon,
}: {
  title: string;
  eyebrow: string;
  icon: ReactNode;
  rows: {
    key: string;
    icon: ReactNode;
    title: string;
    detail: string;
    meta: string;
    submeta: string;
  }[];
  empty: string;
  emptyIcon: ReactNode;
}) {
  return (
    <section className="panel profile-history-card">
      <div className="panel-heading">
        <div>
          <p className="eyebrow">{eyebrow}</p>
          <h2>{title}</h2>
        </div>
        {icon}
      </div>
      {rows.length ? (
        <div className="profile-history-list">
          {rows.map((row) => (
            <div key={row.key} className="profile-history-row">
              <span className="history-icon">{row.icon}</span>
              <div>
                <strong>{row.title}</strong>
                <small>{row.detail}</small>
              </div>
              <span className="history-meta">
                <b>{row.meta}</b>
                <small>{row.submeta}</small>
              </span>
            </div>
          ))}
        </div>
      ) : (
        <div className="profile-empty">
          {emptyIcon}
          <span>{empty}</span>
        </div>
      )}
    </section>
  );
}
