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
  institutionName?: string;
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
    currency?: "PHP" | null;
  }[];
  enrollmentTrend: { label: string; value: number }[];
  campuses: { publicId: string; label: string }[];
  terms: { publicId: string; label: string }[];
  selectedTermPublicId: string | null;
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
  recommendedAtUtc: string | null;
};
export type AdmissionDetail = Admission & {
  email: string;
  phone: string;
  campus: string;
  converted: boolean;
  studentPublicId: string | null;
  academicTerm: string | null;
  recommendedByCurrentUser: boolean;
  decisions: {
    decision: string;
    reason: string | null;
    decidedAtUtc: string;
  }[];
  requirements: {
    publicId: string;
    code: string;
    name: string;
    isRequired: boolean;
    status: string;
    verifiedAt: string | null;
    verificationNote: string | null;
  }[];
  documents: {
    publicId: string;
    documentType: string;
    fileName: string;
    status: string;
    notes: string;
    submittedAtUtc: string;
    verifiedAtUtc: string | null;
    hasContent: boolean;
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
export type AdmissionRequirementSettings = {
  publicId: string;
  code: string;
  name: string;
  isRequired: boolean;
  isActive: boolean;
  applicantType: string | null;
};
export type AdmissionQuota = {
  termPublicId: string;
  campusPublicId: string;
  programPublicId: string;
  seatLimit: number | null;
  accepted: number;
};
export type AdmissionSettings = {
  requirements: AdmissionRequirementSettings[];
  terms: PortalOption[];
  campuses: PortalOption[];
  programs: PortalOption[];
  quotas: AdmissionQuota[];
  currentTermPublicId: string | null;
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
export type DailyCollectionEntry = {
  publicId: string;
  postedAtUtc: string;
  studentNumber: string;
  term: string;
  entryType: "Payment" | "Refund" | "Reversal";
  reference: string;
  amount: number;
  paymentMethod: string | null;
};
export type PaymentMethod = {
  publicId: string;
  name: string;
  isActive: boolean;
};
export type HostedCheckout = {
  publicId: string;
  amount: number;
  currency: string;
  status: "Creating" | "Pending" | "Expired" | "Completed" | "Failed";
  liveMode: boolean;
  checkoutUrl: string | null;
  completedAtUtc: string | null;
  failureReason: string | null;
};
export type CheckoutAvailability = { available: boolean; liveMode: boolean };
export type CheckoutAccount = {
  balance: number;
  checkout: HostedCheckout | null;
};
export type CheckoutAccountIdentifiers = {
  studentPublicId: string;
  academicTermPublicId: string;
};

export type DailyCollections = {
  date: string;
  total: number;
  payments: number;
  refunds: number;
  reversals: number;
  net: number;
  items: DailyCollectionEntry[];
  snapshotToken: string;
  scope: {
    campusPublicId: string | null;
    departmentPublicId: string | null;
    campusRestricted: boolean;
    departmentRestricted: boolean;
    campuses: { publicId: string; name: string }[];
    departments: { publicId: string; name: string }[];
  };
  latestReconciliation: CollectionReconciliation | null;
  reconciliationNeedsReview: boolean;
  canReconcile: boolean;
};
export type CollectionReconciliation = {
  publicId: string;
  revision: number;
  recordedBy: string;
  recordedAtUtc: string;
  entryCount: number;
  ledgerPayments: number;
  ledgerRefunds: number;
  ledgerReversals: number;
  ledgerNet: number;
  verifiedNet: number;
  difference: number;
  sourceReference: string;
  notes: string | null;
};
export type SaveCollectionReconciliation = {
  publicId: string;
  campusPublicId: string | null;
  departmentPublicId: string | null;
  date: string;
  expectedRevision: number;
  snapshotToken: string;
  verifiedNet: number;
  sourceReference: string;
  notes: string;
};
export type FinanceAccountDetail = {
  installments: AssessmentInstallment[];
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
    paymentMethod: string | null;
    hostedProviderPayment: boolean;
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
  approvedByCurrentUser: boolean;
  items: {
    publicId: string;
    offeringPublicId: string;
    section: string | null;
    units: number;
    subjectCode?: string | null;
  }[];
};

export type WorkflowRules = {
  requireAdmissionRecommendation: boolean;
  requireIndependentEnrollmentConfirmation: boolean;
};

export type WorkflowOperation =
  | "admissions.recommend"
  | "admissions.decide"
  | "enrollments.approve"
  | "enrollments.confirm"
  | "grading.approve"
  | "grading.publish"
  | "grading.decide_correction"
  | "graduation.decide"
  | "scholarships.decide"
  | "scholarships.allocate";

export type WorkflowPermission = {
  operation: WorkflowOperation;
  label: string;
  role: "registrar" | "admission_officer" | "scholarship_officer";
  allowed: boolean;
};

export type WorkflowConfiguration = {
  rules: WorkflowRules;
  permissions: WorkflowPermission[];
};

export type WorkflowAccess = {
  rules: WorkflowRules;
  operations: WorkflowOperation[];
  canManage: boolean;
};
export type EnrollmentValidation = {
  enrollmentPublicId: string;
  isValid: boolean;
  totalUnits: number;
  issues: { code: string; message: string }[];
  estimate?: {
    units: number;
    tuition: number;
    miscellaneousFee: number;
    total: number;
  } | null;
};
export type EnrollmentReview = {
  publicId: string;
  studentPublicId: string;
  studentName: string;
  studentNumber: string;
  status: "Submitted" | "Approved";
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
    curriculumVersionPublicId: string | null;
  }[];
  curriculumVersions: {
    publicId: string;
    programPublicId: string;
    label: string;
    isCurrent: boolean;
    publishedAtUtc: string | null;
  }[];
  prerequisites: {
    publicId: string;
    subjectPublicId: string;
    prerequisiteSubjectPublicId: string;
    subjectCode: string;
    prerequisiteSubjectCode: string;
    isCorequisite: boolean;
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
  weightedAverage: number | null;
  honorsEligible: boolean;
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
  campuses: { publicId: string; name: string }[];
  departments: { publicId: string; name: string }[];
  users: {
    publicId: string;
    displayName: string;
    email: string;
    role: string;
    isActive: boolean;
    mfaEnabled: boolean;
    campusPublicId: string | null;
    departmentPublicId: string | null;
    clearanceOffice: string | null;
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

export type StudentDirectoryFilters = {
  search: string;
  status: string;
  campusPublicId: string;
  programPublicId: string;
  sort: string;
  page: number;
};

export type StudentDirectoryOptions = {
  campuses: { publicId: string; label: string }[];
  programs: { publicId: string; label: string }[];
  statuses: string[];
};

export type PortalOption = { publicId: string; label: string };
export type ApplicantRegistration = {
  institutionPublicId: string;
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  phone?: string;
};
export type ApplicantPortal = {
  institution: string;
  campuses: PortalOption[];
  programs: PortalOption[];
  applications: {
    publicId: string;
    applicationNumber: string;
    status: string;
    program: string;
  }[];
  canApply: boolean;
};
export type ApplicantApplication = {
  publicId: string;
  applicationNumber: string;
  status: string;
  requirements: {
    code: string;
    name: string;
    required: boolean;
    status: string;
  }[];
  canActivateStudent: boolean;
  requiresAuthenticatorSetup: boolean;
  requiresAuthenticatorCode: boolean;
  decisionReason: string | null;
  documents: {
    publicId: string;
    name: string;
    status: string;
    hasContent: boolean;
  }[];
  appointments: { type: string; scheduledAt: string; status: string }[];
};
export type StudentPortal = {
  publicId: string;
  studentNumber: string;
  name: string;
  program: string;
  campus: string;
  yearLevel: string;
  selfEnrollment: boolean;
  enrollments: {
    publicId: string;
    term: string;
    status: string;
    units: number;
    classes: {
      subject: string;
      section: string;
      days: string;
      start: string | null;
      end: string | null;
      room: string;
    }[];
  }[];
  grades: { subject: string; term: string; grade: number; remarks: string }[];
  statements: {
    academicTermPublicId: string;
    term: string;
    assessed: number;
    balance: number;
    installments: AssessmentInstallment[];
    entries: {
      publicId: string;
      date: string;
      type: string;
      description: string;
      amount: number;
    }[];
  }[];
  notices: { title: string; message: string; publishedAt: string | null }[];
  clearances: { label: string; status: string }[];
  documentRequests: { label: string; status: string }[];
  scholarships: { label: string; status: string }[];
};

export type TuitionSchedule = {
  publicId: string;
  programPublicId: string | null;
  program: string | null;
  tuitionPerUnit: number;
  fixedTuition: number;
  miscellaneousFee: number;
};

export type InstitutionOrganization = {
  units: {
    publicId: string;
    type: string;
    code: string;
    name: string;
    parentPublicId: string | null;
  }[];
  programs: {
    publicId: string;
    name: string;
    departmentPublicId: string | null;
  }[];
};
export type InstitutionAcademicPolicy = {
  gradeMinimum: number;
  gradeMaximum: number;
  passingGrade: number;
  lowerGradesAreBetter: boolean;
  maximumUnits: number;
  requiredNstpUnits: number;
  requireGraduationClearance: boolean;
  honorsGrade: number | null;
};
export type InstitutionPortalPolicy = {
  allowApplicantRegistration: boolean;
  allowSelfEnrollment: boolean;
};

export type ReportDataset = {
  columns: string[];
  rows: string[][];
  total: number;
};
export type ReportDatasetFilters = {
  termPublicId: string;
  campusPublicId: string;
  departmentPublicId: string;
  programPublicId: string;
  from: string;
  to: string;
  page: number;
};
export type ReportFilterOptions = {
  campuses: PortalOption[];
  departments: PortalOption[];
  programs: PortalOption[];
};

export type SchedulingOptions = {
  campuses: PortalOption[];
  subjects: PortalOption[];
  rooms: {
    publicId: string;
    campusPublicId: string;
    code: string;
    capacity: number;
    isLaboratory: boolean;
  }[];
};
export type EnrollmentWaitlist = {
  offeringPublicId: string;
  position: number;
  section: string;
};
export type EnrollmentAmendment = {
  publicId: string;
  reason: string;
  previousUnits: number;
  currentUnits: number;
  previousAssessment: number | null;
  currentAssessment: number | null;
  createdAtUtc: string;
};

export type WorkflowNotification = {
  publicId: string;
  title: string;
  message: string;
  createdAtUtc: string;
  readAtUtc: string | null;
};

export type ImportTemplate = { dataset: string; columns: string[] };
export type ImportResult = {
  rowCount: number;
  errors: { row: number; message: string }[];
  sample: string[][];
  importedRows: number;
};
export type ImportHistoryEntry = {
  publicId: string;
  dataset: string;
  importedRows: number;
  importedAtUtc: string;
};
export type StudentAcademicHistory = {
  movements: {
    publicId: string;
    previousCampus: string;
    previousProgram: string;
    campus: string;
    program: string;
    reason: string;
    effectiveAt: string;
  }[];
  credits: {
    publicId: string;
    code: string;
    title: string;
    origin: string;
    reference: string;
    units: number;
    creditedAt: string;
  }[];
  subjects: PortalOption[];
};

export type AssessmentInstallment = {
  sequence: number;
  dueOn: string;
  amount: number;
  outstanding: number;
};
export type PaymentReceipt = {
  publicId: string;
  institution: string;
  student: string;
  studentNumber: string;
  term: string;
  reference: string;
  amount: number;
  postedAt: string;
  paymentMethod: string | null;
};

export type ScholarshipPolicy = {
  publicId: string;
  version: number;
  maximumAward: number;
  allowStacking: boolean;
  coversTuition: boolean;
  coversStipend: boolean;
  allowRenewal: boolean;
  qualifyingGrade: number | null;
};
