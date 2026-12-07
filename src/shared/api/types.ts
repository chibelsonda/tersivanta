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

export type AuthenticatedUser = {
  displayName: string;
  email: string;
  role: string;
};

export type AuthSession = {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthenticatedUser;
};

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
