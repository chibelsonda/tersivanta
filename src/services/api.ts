export type ApiError = {
  title?: string;
  detail?: string;
  message?: string;
  status?: number;
  errors?: unknown;
};

export type IdentityActionResponse = {
  message: string;
  developmentToken?: string | null;
};

const apiBase = import.meta.env.VITE_API_BASE_URL ?? "/api/v1";
export const authTokenKey = "tersivanta_access_token";
export const refreshTokenKey = "tersivanta_refresh_token";

type AuthSession = {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  user: { displayName: string; email: string; role: string };
};

async function refreshSession(): Promise<boolean> {
  const refreshToken = sessionStorage.getItem(refreshTokenKey);
  if (!refreshToken) {
    return false;
  }

  const response = await fetch(`${apiBase}/auth/refresh`, {
    method: "POST",
    headers: { Accept: "application/json", "Content-Type": "application/json" },
    body: JSON.stringify({ refreshToken }),
  }).catch(() => null);
  if (!response?.ok) {
    sessionStorage.removeItem(authTokenKey);
    sessionStorage.removeItem(refreshTokenKey);
    return false;
  }

  const payload = (await response.json()) as
    { data?: AuthSession } | AuthSession;
  const session: AuthSession | undefined =
    "data" in payload ? payload.data : (payload as AuthSession);
  if (!session?.accessToken || !session.refreshToken) {
    sessionStorage.removeItem(authTokenKey);
    sessionStorage.removeItem(refreshTokenKey);
    return false;
  }

  sessionStorage.setItem(authTokenKey, session.accessToken);
  sessionStorage.setItem(refreshTokenKey, session.refreshToken);
  return true;
}

async function request<T>(
  path: string,
  init?: RequestInit,
  allowRefresh = true,
): Promise<T> {
  const response = await fetch(`${apiBase}${path}`, {
    ...init,
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      ...(sessionStorage.getItem(authTokenKey)
        ? { Authorization: `Bearer ${sessionStorage.getItem(authTokenKey)}` }
        : {}),
      ...(init?.headers ?? {}),
    },
  });
  if (response.status === 401 && allowRefresh && !path.startsWith("/auth/")) {
    if (await refreshSession()) {
      return request<T>(path, init, false);
    }
    if (typeof window !== "undefined") {
      window.location.assign("/auth/login");
    }
  }
  if (!response.ok) {
    const problem = (await response.json().catch(() => ({}))) as ApiError;
    throw Object.assign(
      new Error(
        problem.detail ??
          problem.message ??
          problem.title ??
          `Request failed (${response.status})`,
      ),
      problem,
    );
  }
  const payload = await response.json();
  return payload && typeof payload === "object" && "success" in payload
    ? (payload.data as T)
    : (payload as T);
}

export type Dashboard = {
  institutionName: string;
  campusName: string;
  academicTerm: string;
  metrics: {
    key: string;
    label: string;
    value: number;
    trend: string;
    tone: "blue" | "green" | "amber" | "slate";
  }[];
  enrollmentTrend: { label: string; value: number }[];
  workQueue: { label: string; detail: string; count: number; route: string }[];
};
export type Student = {
  publicId: string;
  studentNumber: string;
  name: string;
  program: string;
  yearLevel: string;
  status: string;
  campus: string;
  email: string;
};
export type StudentDetail = Student & {
  admissionHistory: {
    publicId: string;
    applicationNumber: string;
    program: string;
    status: string;
    submittedAt: string;
    latestDecision: string | null;
  }[];
  enrollmentHistory: {
    publicId: string;
    academicTerm: string;
    status: string;
    totalUnits: number;
    itemCount: number;
  }[];
};
export type Admission = {
  publicId: string;
  applicantName: string;
  applicationNumber: string;
  program: string;
  type: string;
  submittedAt: string;
  status: string;
};
export type AdmissionDetail = Admission & {
  email: string;
  phone: string;
  campus: string;
  converted: boolean;
  requirements: {
    publicId: string;
    code: string;
    name: string;
    isRequired: boolean;
    status: string;
    verifiedAt: string | null;
  }[];
  documents: {
    publicId: string;
    documentType: string;
    fileName: string;
    status: string;
    notes: string;
    submittedAtUtc: string;
    verifiedAtUtc: string | null;
  }[];
  exams: {
    publicId: string;
    examType: string;
    scheduledAtUtc: string;
    status: string;
    score: number | null;
    notes: string;
    completedAtUtc: string | null;
  }[];
  interviews: {
    publicId: string;
    interviewer: string;
    scheduledAtUtc: string;
    status: string;
    rating: number | null;
    notes: string;
    completedAtUtc: string | null;
  }[];
};
export type EnrollmentOptions = {
  term: { publicId: string; label: string } | null;
  students: {
    publicId: string;
    studentNumber: string;
    name: string;
    program: string;
  }[];
  offerings: {
    publicId: string;
    section: string;
    subjectCode: string;
    subjectTitle: string;
    units: number;
    capacity: number;
    availableSeats: number;
    meetingDays: string;
    startTime: string | null;
    endTime: string | null;
    roomCode: string;
    instructorName: string;
  }[];
};
export type ScheduledOffering = {
  publicId: string;
  subjectCode: string;
  subjectTitle: string;
  section: string;
  units: number;
  capacity: number;
  availableSeats: number;
  meetingDays: string;
  startTime: string | null;
  endTime: string | null;
  roomCode: string;
  instructorName: string;
};
export type SchedulingOverview = {
  term: { publicId: string; label: string } | null;
  offerings: ScheduledOffering[];
};
export type FinanceAccount = {
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  program: string;
  totalUnits: number;
  assessed: number;
  paid: number;
  outstanding: number;
  status: string;
};
export type FinanceOverview = {
  term: { publicId: string; label: string } | null;
  totals: { assessed: number; paid: number; outstanding: number };
  accounts: FinanceAccount[];
};
export type FinanceAccountDetail = {
  assessment: {
    publicId: string;
    studentName: string;
    studentNumber: string;
    academicTerm: string;
    totalUnits: number;
    totalAmount: number;
    paid: number;
    outstanding: number;
    status: string;
  } | null;
  ledgerEntries: {
    publicId: string;
    postedAt: string;
    entryType: string;
    description: string;
    reference: string;
    amount: number;
  }[];
  paymentTransactions: {
    publicId: string;
    provider: string;
    externalPaymentId: string;
    amount: number;
    currency: string;
    status: string;
    failureReason: string | null;
    createdAt: string;
    completedAt: string | null;
  }[];
};
export type ScholarshipProgram = {
  publicId: string;
  code: string;
  name: string;
  benefitDescription: string;
  maxAward: number;
  allowStacking: boolean;
};
export type ScholarshipApplication = {
  publicId: string;
  studentName: string;
  studentNumber: string;
  program: string;
  scholarshipProgram: string;
  status: string;
  awardAmount: number | null;
  allocatedAmount: number;
  remainingAmount: number;
  decisionReason: string | null;
  appliedAt: string;
  hasConfirmedEnrollment: boolean;
};
export type ScholarshipOverview = {
  term: { publicId: string; label: string } | null;
  programs: ScholarshipProgram[];
  applications: ScholarshipApplication[];
};
export type FacultyOption = {
  publicId: string;
  employeeNumber: string;
  displayName: string;
  department: string;
  assignedUnits: number;
  workloadLimitUnits: number;
};
export type GradebookStudent = {
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  gradePublicId: string | null;
  grade: number | null;
  status: string;
  remarks: string;
};
export type GradingOffering = {
  publicId: string;
  subjectCode: string;
  subjectTitle: string;
  section: string;
  facultyPublicId: string | null;
  facultyName: string;
  gradeStatus: string;
  students: GradebookStudent[];
};
export type GradingOverview = {
  term: { publicId: string; label: string } | null;
  faculty: FacultyOption[];
  offerings: GradingOffering[];
  corrections: GradeCorrection[];
};
export type GradeCorrection = {
  publicId: string;
  offeringPublicId: string;
  studentPublicId: string;
  studentName: string;
  subjectCode: string;
  currentGrade: number;
  proposedGrade: number;
  proposedRemarks: string;
  reason: string;
  status: string;
  requestedAt: string;
  decisionReason: string | null;
};
export type Enrollment = {
  publicId: string;
  status: string;
  student: string;
  studentNumber: string;
  academicTerm: string;
  totalUnits: number;
  items: {
    publicId: string;
    offeringPublicId: string;
    section: string | null;
    units: number;
  }[];
};
export type EnrollmentValidation = {
  enrollmentPublicId: string;
  isValid: boolean;
  totalUnits: number;
  issues: { code: string; message: string }[];
};
export type AcademicCatalog = {
  institution: { publicId: string; name: string; type: string };
  campuses: { publicId: string; name: string; code: string }[];
  terms: {
    publicId: string;
    label: string;
    code: string;
    isCurrent: boolean;
  }[];
  programs: {
    publicId: string;
    code: string;
    name: string;
    degree: string;
    requiredUnits: number;
  }[];
  subjects: { publicId: string; code: string; title: string; units: number }[];
  curriculum: {
    publicId: string;
    programPublicId: string;
    subjectPublicId: string;
    subjectCode: string;
    subjectTitle: string;
    units: number;
    yearLevel: string;
    semester: number;
    isRequired: boolean;
    sequence: number;
  }[];
  prerequisites: {
    publicId: string;
    subjectPublicId: string;
    prerequisiteSubjectPublicId: string;
    subjectCode: string;
    prerequisiteSubjectCode: string;
  }[];
};
export type DocumentRequest = {
  publicId: string;
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  documentType: string;
  purpose: string;
  status: string;
  notes: string;
  requestedAtUtc: string;
  issuedAtUtc: string | null;
  downloadAvailable: boolean;
};
export type DocumentDownload = {
  publicId: string;
  fileName: string;
  contentType: string;
  contentBase64: string;
};
export type DocumentRequestOverview = {
  requestedCount: number;
  issuedCount: number;
  requests: DocumentRequest[];
};
export type NstpRecord = {
  publicId: string;
  studentPublicId: string;
  academicTermPublicId: string;
  academicTerm: string;
  component: string;
  units: number;
  status: string;
  notes: string;
  completedAtUtc: string | null;
};
export type GraduationEvaluation = {
  publicId: string;
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  program: string;
  status: string;
  requiredUnits: number;
  earnedUnits: number;
  nstpUnits: number;
  deficiencies: string[];
  evaluatedAtUtc: string;
};
export type GraduationStudent = {
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  program: string;
  yearLevel: string;
  nstpRecords: NstpRecord[];
  evaluation: GraduationEvaluation | null;
  approval: {
    publicId: string;
    status: string;
    notes: string;
    decisionReason: string | null;
    requestedAtUtc: string;
    reviewedAtUtc: string | null;
  } | null;
};
export type GraduationOverview = {
  currentTerm: string | null;
  students: GraduationStudent[];
};
export type ServiceStudent = {
  publicId: string;
  studentNumber: string;
  studentName: string;
};
export type ServiceRequest = {
  publicId: string;
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  serviceType: string;
  description: string;
  status: string;
  notes: string;
  requestedAtUtc: string;
  resolvedAtUtc: string | null;
};
export type Clearance = {
  publicId: string;
  studentPublicId: string;
  studentNumber: string;
  studentName: string;
  academicTermPublicId: string;
  academicTerm: string;
  office: string;
  status: string;
  notes: string;
  requestedAtUtc: string;
  clearedAtUtc: string | null;
};
export type ServiceAnnouncement = {
  publicId: string;
  title: string;
  message: string;
  audience: string;
  status: string;
  publishedAtUtc: string | null;
  expiresAtUtc: string | null;
};
export type ServiceOverview = {
  currentTerm: string | null;
  students: ServiceStudent[];
  requests: ServiceRequest[];
  clearances: Clearance[];
  announcements: ServiceAnnouncement[];
};
export type ReportsOverview = {
  selectedTerm: { publicId: string; label: string; isCurrent: boolean };
  terms: { publicId: string; label: string; isCurrent: boolean }[];
  metrics: { key: string; label: string; value: number; format: string }[];
  enrollmentByProgram: { label: string; count: number; units: number }[];
  admissionsByStatus: { status: string; count: number }[];
  publishedGrades: number;
  totalGrades: number;
};
export type AdministrationOverview = {
  roles: string[];
  users: {
    publicId: string;
    displayName: string;
    email: string;
    role: string;
    isActive: boolean;
    mfaEnabled: boolean;
  }[];
  auditEvents: {
    publicId: string;
    action: string;
    entityType: string;
    entityPublicId: string | null;
    details: string;
    actor: string;
    occurredAtUtc: string;
  }[];
  mfaPolicy: { required: boolean; activeUsersWithoutMfa: number };
};

export const api = {
  login: (email: string, password: string, mfaCode?: string) =>
    request<AuthSession>("/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password, mfaCode: mfaCode || undefined }),
    }),
  requestPasswordReset: (email: string) =>
    request<IdentityActionResponse>("/auth/password-reset/request", {
      method: "POST",
      body: JSON.stringify({ email }),
    }),
  resetPassword: (token: string, newPassword: string) =>
    request<IdentityActionResponse>("/auth/password-reset/confirm", {
      method: "POST",
      body: JSON.stringify({ token, newPassword }),
    }),
  mfaStatus: () => request<{ enabled: boolean }>("/auth/mfa/status"),
  setupMfa: () =>
    request<{ secret: string; otpauthUri: string; enabled: boolean }>(
      "/auth/mfa/setup",
      { method: "POST" },
    ),
  enableMfa: (code: string) =>
    request<IdentityActionResponse>("/auth/mfa/enable", {
      method: "POST",
      body: JSON.stringify({ code }),
    }),
  disableMfa: (code: string) =>
    request<IdentityActionResponse>("/auth/mfa/disable", {
      method: "POST",
      body: JSON.stringify({ code }),
    }),
  resendEmailVerification: (email: string) =>
    request<IdentityActionResponse>("/auth/email-verification/resend", {
      method: "POST",
      body: JSON.stringify({ email }),
    }),
  verifyEmail: (token: string) =>
    request<IdentityActionResponse>("/auth/email-verification/confirm", {
      method: "POST",
      body: JSON.stringify({ token }),
    }),
  revokeRefreshSession: async () => {
    const refreshToken = sessionStorage.getItem(refreshTokenKey);
    if (refreshToken) {
      await fetch(`${apiBase}/auth/revoke`, {
        method: "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ refreshToken }),
      }).catch(() => undefined);
    }
    sessionStorage.removeItem(authTokenKey);
    sessionStorage.removeItem(refreshTokenKey);
  },
  dashboard: () => request<Dashboard>("/dashboard"),
  students: (search = "") =>
    request<{ items: Student[]; total: number }>(
      `/students?search=${encodeURIComponent(search)}&pageSize=25`,
    ),
  student: (publicId: string) =>
    request<StudentDetail>(`/students/${publicId}`),
  admissions: () =>
    request<{ items: Admission[]; total: number }>("/admissions?pageSize=25"),
  admission: (publicId: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}`),
  verifyAdmissionRequirement: (publicId: string, requirementPublicId: string) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/requirements/${requirementPublicId}/verify`,
      { method: "POST" },
    ),
  decideAdmission: (publicId: string, decision: string, reason?: string) =>
    request<AdmissionDetail>(`/admissions/${publicId}/decision`, {
      method: "POST",
      body: JSON.stringify({ decision, reason }),
    }),
  createAdmissionDocument: (
    publicId: string,
    payload: { documentType: string; fileName: string; notes?: string },
  ) =>
    request<AdmissionDetail>(`/admissions/${publicId}/documents`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  updateAdmissionDocument: (
    publicId: string,
    documentPublicId: string,
    payload: { status: string; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/documents/${documentPublicId}/status`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  scheduleAdmissionExam: (
    publicId: string,
    payload: { examType: string; scheduledAtUtc: string },
  ) =>
    request<AdmissionDetail>(`/admissions/${publicId}/exams`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  recordAdmissionExamResult: (
    publicId: string,
    examPublicId: string,
    payload: { status: string; score?: number; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/exams/${examPublicId}/result`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  scheduleAdmissionInterview: (
    publicId: string,
    payload: { interviewer: string; scheduledAtUtc: string },
  ) =>
    request<AdmissionDetail>(`/admissions/${publicId}/interviews`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  recordAdmissionInterviewResult: (
    publicId: string,
    interviewPublicId: string,
    payload: { status: string; rating?: number; notes?: string },
  ) =>
    request<AdmissionDetail>(
      `/admissions/${publicId}/interviews/${interviewPublicId}/result`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  enrollmentOptions: () => request<EnrollmentOptions>("/enrollments/options"),
  createEnrollment: (studentPublicId: string, academicTermPublicId: string) =>
    request<Enrollment>("/enrollments", {
      method: "POST",
      body: JSON.stringify({ studentPublicId, academicTermPublicId }),
    }),
  addEnrollmentItem: (enrollmentPublicId: string, offeringPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/items`, {
      method: "POST",
      body: JSON.stringify({ offeringPublicId }),
    }),
  removeEnrollmentItem: (enrollmentPublicId: string, itemPublicId: string) =>
    request<Enrollment>(
      `/enrollments/${enrollmentPublicId}/items/${itemPublicId}`,
      { method: "DELETE" },
    ),
  validateEnrollment: (enrollmentPublicId: string) =>
    request<EnrollmentValidation>(
      `/enrollments/${enrollmentPublicId}/validate`,
      { method: "POST" },
    ),
  submitEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/submit`, {
      method: "POST",
    }),
  approveEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/approve`, {
      method: "POST",
    }),
  confirmEnrollment: (enrollmentPublicId: string) =>
    request<Enrollment>(`/enrollments/${enrollmentPublicId}/confirm`, {
      method: "POST",
    }),
  academicCatalog: () => request<AcademicCatalog>("/academics/catalog"),
  addCurriculumCourse: (payload: {
    programPublicId: string;
    subjectPublicId: string;
    yearLevel: string;
    semester: number;
    isRequired: boolean;
    sequence?: number;
  }) =>
    request<AcademicCatalog>("/academics/catalog/curriculum", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  removeCurriculumCourse: (publicId: string) =>
    request<AcademicCatalog>(`/academics/catalog/curriculum/${publicId}`, {
      method: "DELETE",
    }),
  addSubjectPrerequisite: (
    subjectPublicId: string,
    prerequisiteSubjectPublicId: string,
  ) =>
    request<AcademicCatalog>("/academics/catalog/prerequisites", {
      method: "POST",
      body: JSON.stringify({ subjectPublicId, prerequisiteSubjectPublicId }),
    }),
  removeSubjectPrerequisite: (publicId: string) =>
    request<AcademicCatalog>(`/academics/catalog/prerequisites/${publicId}`, {
      method: "DELETE",
    }),
  registrarDocumentRequests: () =>
    request<DocumentRequestOverview>("/registrar/document-requests"),
  createDocumentRequest: (payload: {
    studentPublicId: string;
    documentType: string;
    purpose: string;
  }) =>
    request<DocumentRequest>("/registrar/document-requests", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  issueDocumentRequest: (publicId: string, notes?: string) =>
    request<DocumentRequest>(`/registrar/document-requests/${publicId}/issue`, {
      method: "POST",
      body: JSON.stringify({ notes }),
    }),
  downloadDocumentRequest: (publicId: string) =>
    request<DocumentDownload>(
      `/registrar/document-requests/${publicId}/download`,
    ),
  graduationOverview: () => request<GraduationOverview>("/graduation/overview"),
  upsertNstp: (
    studentPublicId: string,
    payload: {
      component: string;
      units: number;
      status: string;
      notes?: string;
    },
  ) =>
    request<NstpRecord>(`/graduation/students/${studentPublicId}/nstp`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  evaluateGraduation: (studentPublicId: string) =>
    request<GraduationEvaluation>(
      `/graduation/students/${studentPublicId}/evaluate`,
      { method: "POST" },
    ),
  requestGraduationApproval: (studentPublicId: string, notes?: string) =>
    request<GraduationStudent["approval"]>(
      `/graduation/students/${studentPublicId}/approval`,
      { method: "POST", body: JSON.stringify({ notes }) },
    ),
  decideGraduationApproval: (
    publicId: string,
    payload: { decision: "Approved" | "Rejected"; reason?: string },
  ) =>
    request<NonNullable<GraduationStudent["approval"]>>(
      `/graduation/approvals/${publicId}/decision`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  servicesOverview: () => request<ServiceOverview>("/services/overview"),
  createServiceRequest: (payload: {
    studentPublicId: string;
    serviceType: string;
    description: string;
  }) =>
    request<ServiceRequest>("/services/requests", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  updateServiceRequest: (
    publicId: string,
    payload: { status: string; notes?: string },
  ) =>
    request<ServiceRequest>(`/services/requests/${publicId}/status`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  createClearance: (payload: {
    studentPublicId: string;
    office: string;
    notes?: string;
  }) =>
    request<Clearance>("/services/clearances", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  clearClearance: (publicId: string, notes?: string) =>
    request<Clearance>(`/services/clearances/${publicId}/clear`, {
      method: "POST",
      body: JSON.stringify({ notes }),
    }),
  createServiceAnnouncement: (payload: {
    title: string;
    message: string;
    audience: string;
    expiresAtUtc?: string;
  }) =>
    request<ServiceAnnouncement>("/services/announcements", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  publishServiceAnnouncement: (publicId: string) =>
    request<ServiceAnnouncement>(
      `/services/announcements/${publicId}/publish`,
      {
        method: "POST",
      },
    ),
  reportsOverview: (termPublicId?: string) =>
    request<ReportsOverview>(
      `/reports/overview${termPublicId ? `?termPublicId=${encodeURIComponent(termPublicId)}` : ""}`,
    ),
  exportEnrollmentReport: async (termPublicId?: string) => {
    const response = await fetch(
      `${apiBase}/reports/enrollment.csv${termPublicId ? `?termPublicId=${encodeURIComponent(termPublicId)}` : ""}`,
      {
        headers: {
          Accept: "text/csv",
          ...(sessionStorage.getItem(authTokenKey)
            ? {
                Authorization: `Bearer ${sessionStorage.getItem(authTokenKey)}`,
              }
            : {}),
        },
      },
    );
    if (!response.ok) {
      throw new Error(`Report export failed (${response.status})`);
    }
    const blob = await response.blob();
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "tersivanta-enrollment-report.csv";
    anchor.click();
    URL.revokeObjectURL(url);
  },
  administrationOverview: () =>
    request<AdministrationOverview>("/administration/overview"),
  updateUserAccess: (
    publicId: string,
    payload: { role: string; isActive: boolean },
  ) =>
    request<AdministrationOverview["users"][number]>(
      `/administration/users/${publicId}/access`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  provisionUsers: (csv: string) =>
    request<{
      created: {
        publicId: string;
        displayName: string;
        email: string;
        role: string;
        isActive: boolean;
      }[];
      skipped: string[];
    }>("/administration/users/provision", {
      method: "POST",
      body: JSON.stringify({ csv }),
    }),
  updateMfaPolicy: (required: boolean) =>
    request<AdministrationOverview["mfaPolicy"]>(
      "/administration/security/mfa-policy",
      {
        method: "POST",
        body: JSON.stringify({ required }),
      },
    ),
  schedulingOfferings: () =>
    request<SchedulingOverview>("/scheduling/offerings"),
  updateOfferingSchedule: (
    publicId: string,
    schedule: {
      meetingDays: string;
      startTime: string;
      endTime: string;
      roomCode: string;
      instructorName: string;
    },
  ) =>
    request<ScheduledOffering>(`/scheduling/offerings/${publicId}/schedule`, {
      method: "POST",
      body: JSON.stringify(schedule),
    }),
  financeOverview: () => request<FinanceOverview>("/finance/overview"),
  financeAccount: (studentPublicId: string, termPublicId: string) =>
    request<FinanceAccountDetail>(
      `/finance/students/${studentPublicId}/accounts/${termPublicId}`,
    ),
  generateAssessment: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    tuitionPerUnit: number;
    miscellaneousFee: number;
  }) =>
    request<FinanceAccountDetail>("/finance/assessments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  postPayment: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    amount: number;
    reference: string;
    idempotencyKey: string;
  }) =>
    request<FinanceAccountDetail>("/finance/payments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  createPaymentIntent: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    amount: number;
    provider: string;
    externalPaymentId: string;
    idempotencyKey: string;
  }) =>
    request<FinanceAccountDetail>("/finance/payment-intents", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  scholarshipOverview: () =>
    request<ScholarshipOverview>("/scholarships/overview"),
  createScholarshipApplication: (payload: {
    studentPublicId: string;
    scholarshipProgramPublicId: string;
    academicTermPublicId: string;
    notes?: string;
  }) =>
    request<ScholarshipApplication>("/scholarships/applications", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  decideScholarshipApplication: (
    publicId: string,
    payload: {
      decision: "Approved" | "Rejected";
      awardAmount?: number;
      reason?: string;
    },
  ) =>
    request<ScholarshipApplication>(
      `/scholarships/applications/${publicId}/decision`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  allocateScholarship: (
    publicId: string,
    payload: {
      amount: number;
      allocationType: "Tuition" | "Stipend";
      reference: string;
      idempotencyKey: string;
    },
  ) =>
    request<ScholarshipApplication>(
      `/scholarships/applications/${publicId}/allocations`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  gradingOverview: () => request<GradingOverview>("/faculty/grading/overview"),
  assignFaculty: (offeringPublicId: string, facultyPublicId: string) =>
    request<GradingOverview>(
      `/faculty/offerings/${offeringPublicId}/assignment`,
      { method: "POST", body: JSON.stringify({ facultyPublicId }) },
    ),
  saveGrade: (
    offeringPublicId: string,
    studentPublicId: string,
    payload: { grade: number; remarks?: string },
  ) =>
    request<{
      publicId: string;
      studentPublicId: string;
      grade: number;
      status: string;
      remarks: string;
    }>(
      `/faculty/offerings/${offeringPublicId}/students/${studentPublicId}/grade`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  submitGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/submit`,
      { method: "POST" },
    ),
  approveGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/approve`,
      { method: "POST" },
    ),
  publishGrades: (offeringPublicId: string) =>
    request<{ offeringPublicId: string; status: string }>(
      `/faculty/offerings/${offeringPublicId}/publish`,
      { method: "POST" },
    ),
  createGradeCorrection: (
    offeringPublicId: string,
    studentPublicId: string,
    payload: {
      proposedGrade: number;
      proposedRemarks?: string;
      reason: string;
    },
  ) =>
    request<GradeCorrection>(
      `/faculty/offerings/${offeringPublicId}/students/${studentPublicId}/grade-corrections`,
      { method: "POST", body: JSON.stringify(payload) },
    ),
  decideGradeCorrection: (
    publicId: string,
    payload: { decision: "Approved" | "Rejected"; reason?: string },
  ) =>
    request<GradeCorrection>(
      `/faculty/grade-corrections/${publicId}/decision`,
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
    ),
};
