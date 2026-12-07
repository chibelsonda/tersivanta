import {
  ArrowRight,
  BookOpen,
  CalendarDays,
  FileText,
  GraduationCap,
  Headphones,
  LayoutDashboard,
  WalletCards,
} from "lucide-react";
import { Link } from "react-router-dom";
import { getAuthenticatedUser } from "@/shared/api/client";
import { PageHeading } from "@/shared/components/PageHeading";

type PortalCard = {
  label: string;
  description: string;
  route: string;
  icon: typeof LayoutDashboard;
};

const portalCards: Record<string, PortalCard[]> = {
  student: [
    {
      label: "Enrollment",
      description: "Review your current term and enrollment choices.",
      route: "/app/enrollment",
      icon: GraduationCap,
    },
    {
      label: "Account balance",
      description: "Review assessments, payments and outstanding charges.",
      route: "/app/finance",
      icon: WalletCards,
    },
    {
      label: "Student services",
      description: "Track requests, clearances and campus announcements.",
      route: "/app/services",
      icon: Headphones,
    },
    {
      label: "Graduation readiness",
      description: "Review academic progress and graduation requirements.",
      route: "/app/graduation",
      icon: FileText,
    },
  ],
  faculty: [
    {
      label: "Teaching and grading",
      description: "Open assigned classes, gradebooks and correction requests.",
      route: "/app/faculty",
      icon: BookOpen,
    },
    {
      label: "Teaching schedule",
      description: "Review published class meeting times and rooms.",
      route: "/app/scheduling",
      icon: CalendarDays,
    },
    {
      label: "Academic catalog",
      description: "Reference subjects, programs and curriculum structure.",
      route: "/app/academics",
      icon: GraduationCap,
    },
  ],
  applicant: [
    {
      label: "Application status",
      description: "Review the institution-scoped admissions workflow.",
      route: "/app/admissions",
      icon: FileText,
    },
    {
      label: "Student services",
      description: "Find service announcements and request support.",
      route: "/app/services",
      icon: Headphones,
    },
  ],
  operations: [
    {
      label: "Institution dashboard",
      description: "Monitor scoped institutional metrics and work queues.",
      route: "/app",
      icon: LayoutDashboard,
    },
    {
      label: "Enrollment operations",
      description: "Review drafts, approvals and current-term enrollment.",
      route: "/app/enrollment",
      icon: GraduationCap,
    },
    {
      label: "Reports",
      description: "Open institution-scoped operational reporting.",
      route: "/app/reports",
      icon: FileText,
    },
  ],
};

function portalKey(role: string | undefined) {
  const normalizedRole = role?.toLowerCase();
  return normalizedRole && normalizedRole in portalCards
    ? normalizedRole
    : "operations";
}

export default function PortalPage() {
  const user = getAuthenticatedUser();
  const key = portalKey(user?.role);
  const cards = portalCards[key];
  const label = key === "operations" ? "Operations workspace" : `${key} portal`;

  return (
    <>
      <PageHeading
        eyebrow="ROLE-AWARE PORTAL"
        title={`Welcome, ${user?.displayName ?? "workspace user"}.`}
        description="Your entry points are derived from the authenticated role and institution scope."
      />
      <div className="mb-6 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <p className="text-xs font-semibold uppercase tracking-[0.18em] text-indigo-600 dark:text-indigo-300">
          {label}
        </p>
        <p className="mt-2 text-sm text-slate-600 dark:text-slate-300">
          Signed in as <strong>{user?.email ?? "authenticated account"}</strong>
          . Role changes are managed by institution administrators.
        </p>
      </div>
      <section
        className="grid gap-4 md:grid-cols-2 xl:grid-cols-3"
        aria-label="Portal entry points"
      >
        {cards.map((card) => {
          const Icon = card.icon;
          return (
            <Link
              key={card.route}
              to={card.route}
              className="group rounded-2xl border border-slate-200 bg-white p-5 shadow-sm transition hover:-translate-y-0.5 hover:border-indigo-300 hover:shadow-md dark:border-slate-800 dark:bg-slate-900 dark:hover:border-indigo-700"
            >
              <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-300">
                <Icon size={20} />
              </span>
              <div className="mt-5 flex items-start justify-between gap-4">
                <div>
                  <h2 className="font-semibold text-slate-900 dark:text-slate-100">
                    {card.label}
                  </h2>
                  <p className="mt-2 text-sm leading-6 text-slate-500 dark:text-slate-400">
                    {card.description}
                  </p>
                </div>
                <ArrowRight
                  className="mt-1 shrink-0 text-slate-400 transition group-hover:translate-x-1 group-hover:text-indigo-500"
                  size={18}
                />
              </div>
            </Link>
          );
        })}
      </section>
    </>
  );
}
