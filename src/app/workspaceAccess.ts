const staff = [
  "admin",
  "registrar",
  "admission_officer",
  "faculty",
  "scheduler",
  "accounting",
  "scholarship_officer",
  "student_services",
];
const managers = ["admin", "registrar"];

const workspaceRoles: Record<string, string[]> = {
  "/app": staff,
  "/app/portal": [...staff, "student", "applicant"],
  "/app/notifications": [...staff, "student", "applicant"],
  "/app/students": [...managers, "admission_officer", "student_services"],
  "/app/admissions": [...managers, "admission_officer"],
  "/app/enrollment": [...managers, "student"],
  "/app/academics": [...managers, "scheduler", "faculty"],
  "/app/scheduling": [...managers, "scheduler", "faculty"],
  "/app/faculty": [...managers, "faculty"],
  "/app/finance": [...managers, "accounting"],
  "/app/scholarships": [...managers, "scholarship_officer"],
  "/app/registrar": managers,
  "/app/graduation": managers,
  "/app/services": [...managers, "student_services"],
  "/app/reports": managers,
  "/app/settings": ["admin"],
};

export function canOpenWorkspace(role: string | undefined, path: string) {
  return Boolean(role && workspaceRoles[path]?.includes(role));
}
