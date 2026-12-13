import { lazy, Suspense } from "react";
import { Link } from "react-router-dom";
import { canOpenWorkspace } from "@/app/workspaceAccess";
import { getAuthenticatedUser } from "@/shared/api/client";
import { LoadingBlock } from "@/shared/components/AsyncState";
import { PageHeading } from "@/shared/components/PageHeading";

const ApplicantPortal = lazy(
  () => import("@/features/portals/ApplicantPortalPage"),
);
const StudentPortal = lazy(
  () => import("@/features/portals/StudentPortalPage"),
);

const workspaces = [
  { label: "Institution dashboard", path: "/app" },
  { label: "Teaching and grading", path: "/app/faculty" },
  { label: "Class schedules", path: "/app/scheduling" },
  { label: "Enrollments", path: "/app/enrollment" },
  { label: "Admissions", path: "/app/admissions" },
  { label: "Finance", path: "/app/finance" },
  { label: "Academic catalog", path: "/app/academics" },
  { label: "Scholarships", path: "/app/scholarships" },
  { label: "Student services", path: "/app/services" },
  { label: "Reports", path: "/app/reports" },
];

export default function PortalPage() {
  const user = getAuthenticatedUser();
  if (user?.role === "applicant" || user?.role === "student") {
    return (
      <Suspense fallback={<LoadingBlock />}>
        {user.role === "applicant" ? <ApplicantPortal /> : <StudentPortal />}
      </Suspense>
    );
  }

  return (
    <>
      <PageHeading
        eyebrow="WORKSPACE"
        title={
          user?.role === "faculty" ? "Faculty portal" : "Institution portal"
        }
        description={user?.displayName ?? "Institution operations"}
      />
      <div className="flex flex-wrap gap-3">
        {workspaces
          .filter((item) => canOpenWorkspace(user?.role, item.path))
          .map((item) => (
            <Link className="button secondary" key={item.path} to={item.path}>
              {item.label}
            </Link>
          ))}
      </div>
    </>
  );
}
