using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Enrollments.Entities;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;
using Tersivanta.Api.Features.Scholarships.Entities;
using Tersivanta.Api.Features.Faculty.Entities;
using Tersivanta.Api.Features.Registrar.Entities;
using Tersivanta.Api.Features.Graduation.Entities;
using Tersivanta.Api.Features.Services.Entities;
using Tersivanta.Api.Features.Administration.Entities;
using Tersivanta.Api.Features.Notifications.Entities;
using Tersivanta.Api.Features.Imports.Entities;

namespace Tersivanta.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor? request = null) : DbContext(options)
{
    public DbSet<Institution> Institutions => Set<Institution>();
    private long? CampusScope => GetScope(InstitutionAccess.CampusClaim);
    private long? DepartmentScope => GetScope(InstitutionAccess.DepartmentClaim);
    private string? ClearanceOfficeScope => request?.HttpContext?.User.FindFirstValue(InstitutionAccess.ClearanceOfficeClaim);

    private long? GetScope(string claim) => long.TryParse(request?.HttpContext?.User.FindFirstValue(claim), out var id) ? id : null;

    public DbSet<Campus> Campuses => Set<Campus>();
    public DbSet<College> Colleges => Set<College>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();
    public DbSet<AcademicProgram> Programs => Set<AcademicProgram>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<SubjectPrerequisite> SubjectPrerequisites => Set<SubjectPrerequisite>();
    public DbSet<CurriculumCourse> CurriculumCourses => Set<CurriculumCourse>();
    public DbSet<CurriculumVersion> CurriculumVersions => Set<CurriculumVersion>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentMovement> StudentMovements => Set<StudentMovement>();
    public DbSet<StudentSubjectCredit> StudentSubjectCredits => Set<StudentSubjectCredit>();
    public DbSet<Applicant> Applicants => Set<Applicant>();
    public DbSet<AdmissionApplication> AdmissionApplications => Set<AdmissionApplication>();
    public DbSet<AdmissionRequirement> AdmissionRequirements => Set<AdmissionRequirement>();
    public DbSet<AdmissionQuota> AdmissionQuotas => Set<AdmissionQuota>();
    public DbSet<ApplicationRequirement> ApplicationRequirements => Set<ApplicationRequirement>();
    public DbSet<AdmissionDecision> AdmissionDecisions => Set<AdmissionDecision>();
    public DbSet<AdmissionDocument> AdmissionDocuments => Set<AdmissionDocument>();
    public DbSet<AdmissionExam> AdmissionExams => Set<AdmissionExam>();
    public DbSet<AdmissionInterview> AdmissionInterviews => Set<AdmissionInterview>();
    public DbSet<ClassOffering> ClassOfferings => Set<ClassOffering>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<EnrollmentItem> EnrollmentItems => Set<EnrollmentItem>();
    public DbSet<EnrollmentWaitlistEntry> EnrollmentWaitlist => Set<EnrollmentWaitlistEntry>();
    public DbSet<EnrollmentAmendment> EnrollmentAmendments => Set<EnrollmentAmendment>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentInstallment> AssessmentInstallments => Set<AssessmentInstallment>();
    public DbSet<TuitionFeeSchedule> TuitionFeeSchedules => Set<TuitionFeeSchedule>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<CollectionReconciliation> CollectionReconciliations => Set<CollectionReconciliation>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<IdentityToken> IdentityTokens => Set<IdentityToken>();
    public DbSet<ScholarshipProgram> ScholarshipPrograms => Set<ScholarshipProgram>();
    public DbSet<ScholarshipPolicyVersion> ScholarshipPolicies => Set<ScholarshipPolicyVersion>();
    public DbSet<ScholarshipApplication> ScholarshipApplications => Set<ScholarshipApplication>();
    public DbSet<ScholarshipAward> ScholarshipAwards => Set<ScholarshipAward>();
    public DbSet<ScholarshipAllocation> ScholarshipAllocations => Set<ScholarshipAllocation>();
    public DbSet<FacultyMember> FacultyMembers => Set<FacultyMember>();
    public DbSet<FacultyAssignment> FacultyAssignments => Set<FacultyAssignment>();
    public DbSet<GradeRecord> GradeRecords => Set<GradeRecord>();
    public DbSet<GradeCorrection> GradeCorrections => Set<GradeCorrection>();
    public DbSet<DocumentRequest> DocumentRequests => Set<DocumentRequest>();
    public DbSet<NstpRecord> NstpRecords => Set<NstpRecord>();
    public DbSet<GraduationEvaluation> GraduationEvaluations => Set<GraduationEvaluation>();
    public DbSet<GraduationApproval> GraduationApprovals => Set<GraduationApproval>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Clearance> Clearances => Set<Clearance>();
    public DbSet<ServiceAnnouncement> ServiceAnnouncements => Set<ServiceAnnouncement>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<WorkflowRolePermission> WorkflowRolePermissions => Set<WorkflowRolePermission>();
    public DbSet<WorkflowNotification> WorkflowNotifications => Set<WorkflowNotification>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkflowRolePermission>().HasKey(entry => new { entry.InstitutionId, entry.Operation, entry.Role });
        modelBuilder.Entity<WorkflowRolePermission>().HasOne(entry => entry.Institution).WithMany().OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WorkflowRolePermission>().Property(entry => entry.Operation).HasMaxLength(64);
        modelBuilder.Entity<WorkflowRolePermission>().Property(entry => entry.Role).HasMaxLength(64);
        modelBuilder.Entity<College>().HasIndex(item => new { item.InstitutionId, item.Code }).IsUnique();
        modelBuilder.Entity<Department>().HasIndex(item => new { item.InstitutionId, item.Code }).IsUnique();
        modelBuilder.Entity<College>().HasOne(item => item.Institution).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<College>().HasOne(item => item.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Department>().HasOne(item => item.Institution).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Department>().HasOne(item => item.College).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AcademicProgram>().HasOne(item => item.Department).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<User>().HasOne(item => item.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<User>().HasOne(item => item.Department).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClassOffering>().HasOne(item => item.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Campus>().HasQueryFilter(item => CampusScope == null || item.Id == CampusScope);
        modelBuilder.Entity<College>().HasQueryFilter(item => CampusScope == null || item.CampusId == CampusScope);
        modelBuilder.Entity<Department>().HasQueryFilter(item => (CampusScope == null || item.College!.CampusId == CampusScope)
            && (DepartmentScope == null || item.Id == DepartmentScope));
        modelBuilder.Entity<AcademicProgram>().HasQueryFilter(item => DepartmentScope == null || item.DepartmentId == DepartmentScope);
        modelBuilder.Entity<Student>().HasQueryFilter(item => (CampusScope == null || item.CampusId == CampusScope)
            && (DepartmentScope == null || item.Program!.DepartmentId == DepartmentScope));
        modelBuilder.Entity<AdmissionApplication>().HasQueryFilter(item => (CampusScope == null || item.CampusId == CampusScope)
            && (DepartmentScope == null || item.Program!.DepartmentId == DepartmentScope));
        modelBuilder.Entity<Classroom>().HasQueryFilter(item => CampusScope == null || item.CampusId == CampusScope);
        modelBuilder.Entity<Classroom>().HasIndex(item => new { item.CampusId, item.Code }).IsUnique();
        modelBuilder.Entity<Classroom>().HasOne(item => item.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClassOffering>().HasOne(item => item.Classroom).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClassOffering>().HasQueryFilter(item => (CampusScope == null || item.CampusId == CampusScope)
            && (DepartmentScope == null || item.Subject!.CurriculumCourses.Any(course => course.Program!.DepartmentId == DepartmentScope)));
        modelBuilder.Entity<Enrollment>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<EnrollmentItem>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Enrollments.Any(enrollment => enrollment.Id == item.EnrollmentId));
        modelBuilder.Entity<FacultyAssignment>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || ClassOfferings.Any(offering => offering.Id == item.ClassOfferingId));
        modelBuilder.Entity<EnrollmentWaitlistEntry>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Enrollments.Any(enrollment => enrollment.Id == item.EnrollmentId));
        modelBuilder.Entity<EnrollmentAmendment>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Enrollments.Any(enrollment => enrollment.Id == item.EnrollmentId));
        modelBuilder.Entity<EnrollmentWaitlistEntry>().HasIndex(item => new { item.EnrollmentId, item.ClassOfferingId }).IsUnique();
        modelBuilder.Entity<EnrollmentWaitlistEntry>().HasIndex(item => new { item.ClassOfferingId, item.Id });
        modelBuilder.Entity<EnrollmentWaitlistEntry>().HasOne(item => item.Enrollment).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EnrollmentWaitlistEntry>().HasOne(item => item.ClassOffering).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EnrollmentAmendment>().HasOne(item => item.Enrollment).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EnrollmentAmendment>().Property(item => item.PreviousAssessment).HasPrecision(14, 2);
        modelBuilder.Entity<EnrollmentAmendment>().Property(item => item.CurrentAssessment).HasPrecision(14, 2);
        modelBuilder.Entity<GradeRecord>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || (Students.Any(student => student.Id == item.StudentId) && ClassOfferings.Any(offering => offering.Id == item.ClassOfferingId)));
        modelBuilder.Entity<GradeCorrection>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || GradeRecords.Any(record => record.Id == item.GradeRecordId));
        modelBuilder.Entity<Clearance>().HasQueryFilter(item => (ClearanceOfficeScope == null || item.Office == ClearanceOfficeScope)
            && ((CampusScope == null && DepartmentScope == null) || Students.Any(student => student.Id == item.StudentId)));
        modelBuilder.Entity<Assessment>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<LedgerEntry>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<PaymentTransaction>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<ScholarshipApplication>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<ScholarshipAward>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<ScholarshipAllocation>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<DocumentRequest>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<NstpRecord>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<GraduationEvaluation>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<GraduationApproval>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<ServiceRequest>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<ServiceAnnouncement>().HasQueryFilter(item => CampusScope == null && DepartmentScope == null);

        modelBuilder.Entity<TuitionFeeSchedule>().HasQueryFilter(item => DepartmentScope == null || item.ProgramId == null || item.Program!.DepartmentId == DepartmentScope);
        modelBuilder.Entity<CurriculumCourse>().HasQueryFilter(item => DepartmentScope == null || item.Program!.DepartmentId == DepartmentScope);
        modelBuilder.Entity<AdmissionDecision>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || AdmissionApplications.Any(application => application.Id == item.AdmissionApplicationId));
        modelBuilder.Entity<AdmissionDocument>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || AdmissionApplications.Any(application => application.Id == item.AdmissionApplicationId));
        modelBuilder.Entity<AdmissionExam>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || AdmissionApplications.Any(application => application.Id == item.AdmissionApplicationId));
        modelBuilder.Entity<AdmissionInterview>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || AdmissionApplications.Any(application => application.Id == item.AdmissionApplicationId));
        modelBuilder.Entity<ApplicationRequirement>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || AdmissionApplications.Any(application => application.Id == item.AdmissionApplicationId));

        modelBuilder.Entity<Institution>().Property(item => item.GradeMaximum).HasPrecision(5, 2).HasDefaultValue(100m);
        modelBuilder.Entity<Institution>().Property(item => item.GradeMinimum).HasPrecision(5, 2);
        modelBuilder.Entity<Institution>().Property(item => item.PassingGrade).HasPrecision(5, 2).HasDefaultValue(75m)
            .HasSentinel(-1m);
        modelBuilder.Entity<Institution>().Property(item => item.MaximumEnrollmentUnits).HasPrecision(5, 2).HasDefaultValue(30m);
        modelBuilder.Entity<Institution>().Property(item => item.RequiredNstpUnits).HasPrecision(5, 2).HasDefaultValue(2m)
            .HasSentinel(-1m);
        modelBuilder.Entity<Institution>().Property(item => item.RequireGraduationClearance).HasDefaultValue(true).ValueGeneratedNever();
        modelBuilder.Entity<Institution>().Property(item => item.HonorsGrade).HasPrecision(5, 2);
        modelBuilder.Entity<ImportRun>().HasIndex(item => new { item.InstitutionId, item.Dataset, item.FileHash }).IsUnique();
        modelBuilder.Entity<ImportRun>().HasIndex(item => new { item.InstitutionId, item.CreatedAtUtc });
        modelBuilder.Entity<WorkflowNotification>().HasOne(item => item.Recipient).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<WorkflowNotification>().HasIndex(item => new { item.RecipientId, item.EventKey }).IsUnique();
        modelBuilder.Entity<WorkflowNotification>().HasIndex(item => new { item.RecipientId, item.CreatedAtUtc });
        modelBuilder.Entity<Institution>().HasIndex(x => x.PublicId).IsUnique();
        modelBuilder.Entity<Campus>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<AcademicTerm>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<AcademicProgram>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<Subject>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<SubjectPrerequisite>().HasIndex(x => new { x.SubjectId, x.PrerequisiteSubjectId }).IsUnique();
        modelBuilder.Entity<CurriculumCourse>().HasIndex(x => new { x.ProgramId, x.CurriculumVersionId, x.SubjectId }).IsUnique().AreNullsDistinct(false);
        modelBuilder.Entity<CurriculumVersion>().HasIndex(x => new { x.ProgramId, x.Label }).IsUnique();
        modelBuilder.Entity<CurriculumVersion>().HasIndex(x => x.ProgramId).IsUnique().HasFilter("\"IsCurrent\" = TRUE");
        modelBuilder.Entity<CurriculumVersion>().HasOne(x => x.Program).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CurriculumVersion>().HasQueryFilter(item => DepartmentScope == null || item.Program!.DepartmentId == DepartmentScope);
        modelBuilder.Entity<CurriculumCourse>().HasOne(x => x.CurriculumVersion).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Student>().HasOne(x => x.CurriculumVersion).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Student>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<StudentMovement>().HasOne(item => item.Student).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StudentMovement>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<StudentSubjectCredit>().HasOne(item => item.Student).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StudentSubjectCredit>().HasOne(item => item.Subject).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StudentSubjectCredit>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Students.Any(student => student.Id == item.StudentId));
        modelBuilder.Entity<StudentSubjectCredit>().HasIndex(item => new { item.StudentId, item.SubjectId }).IsUnique();
        modelBuilder.Entity<StudentSubjectCredit>().Property(item => item.Units).HasPrecision(6, 2);
        modelBuilder.Entity<Student>().HasIndex(x => x.StudentNumber).IsUnique();
        modelBuilder.Entity<Applicant>().HasIndex(x => new { x.InstitutionId, x.Email }).IsUnique();
        modelBuilder.Entity<Applicant>().HasIndex(x => x.AccountId).IsUnique();
        modelBuilder.Entity<Applicant>().HasOne(x => x.Account).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdmissionApplication>().HasIndex(x => x.ApplicationNumber).IsUnique();
        modelBuilder.Entity<AdmissionApplication>().HasIndex(x => new { x.ApplicantId, x.ProgramId, x.CampusId, x.AcademicTermId }).IsUnique();
        modelBuilder.Entity<AdmissionApplication>().HasOne(x => x.AcademicTerm).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdmissionRequirement>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<AdmissionQuota>().HasQueryFilter(quota => (CampusScope == null || quota.CampusId == CampusScope)
            && (DepartmentScope == null || quota.Program!.DepartmentId == DepartmentScope));
        modelBuilder.Entity<AdmissionQuota>().HasIndex(x => new { x.AcademicTermId, x.CampusId, x.ProgramId }).IsUnique();
        modelBuilder.Entity<AdmissionQuota>().HasOne(x => x.AcademicTerm).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdmissionQuota>().HasOne(x => x.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdmissionQuota>().HasOne(x => x.Program).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApplicationRequirement>().HasIndex(x => new { x.AdmissionApplicationId, x.AdmissionRequirementId }).IsUnique();
        modelBuilder.Entity<AdmissionDocument>().HasIndex(x => new { x.AdmissionApplicationId, x.DocumentType, x.FileName }).IsUnique();
        modelBuilder.Entity<AdmissionExam>().HasIndex(x => new { x.AdmissionApplicationId, x.ScheduledAtUtc });
        modelBuilder.Entity<AdmissionInterview>().HasIndex(x => new { x.AdmissionApplicationId, x.ScheduledAtUtc });
        modelBuilder.Entity<Enrollment>().HasIndex(x => new { x.StudentId, x.AcademicTermId }).IsUnique();
        modelBuilder.Entity<EnrollmentItem>().HasIndex(x => new { x.EnrollmentId, x.ClassOfferingId }).IsUnique();
        modelBuilder.Entity<Assessment>().HasIndex(x => new { x.StudentId, x.AcademicTermId }).IsUnique();
        modelBuilder.Entity<LedgerEntry>().HasIndex(x => x.IdempotencyKey).IsUnique();
        modelBuilder.Entity<LedgerEntry>().HasIndex(x => new { x.PostedAtUtc, x.Id });
        modelBuilder.Entity<CollectionReconciliation>().HasIndex(item => item.PublicId).IsUnique();
        modelBuilder.Entity<CollectionReconciliation>().HasIndex(item => new { item.InstitutionId, item.CampusId, item.DepartmentId, item.Date, item.Revision })
            .IsUnique().AreNullsDistinct(false);
        modelBuilder.Entity<CollectionReconciliation>().HasOne(item => item.Institution).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CollectionReconciliation>().HasOne(item => item.Campus).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CollectionReconciliation>().HasOne(item => item.Department).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CollectionReconciliation>().HasOne(item => item.RecordedBy).WithMany().HasForeignKey(item => item.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.SnapshotToken).HasMaxLength(64);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.SourceReference).HasMaxLength(120);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.Notes).HasMaxLength(500);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.LedgerPayments).HasPrecision(20, 2);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.LedgerRefunds).HasPrecision(20, 2);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.LedgerReversals).HasPrecision(20, 2);
        modelBuilder.Entity<CollectionReconciliation>().Property(item => item.VerifiedNet).HasPrecision(14, 2);
        modelBuilder.Entity<PaymentTransaction>().HasIndex(x => x.IdempotencyKey).IsUnique();
        modelBuilder.Entity<PaymentTransaction>().HasIndex(x => new { x.Provider, x.ExternalPaymentId }).IsUnique();
        modelBuilder.Entity<PaymentTransaction>().HasIndex(item => item.PublicId).IsUnique();
        modelBuilder.Entity<PaymentTransaction>().HasIndex(item => new { item.StudentId, item.AcademicTermId });
        modelBuilder.Entity<PaymentTransaction>().HasIndex(item => new { item.StudentId, item.AcademicTermId }, "IX_PaymentTransactions_OpenCheckout")
            .IsUnique()
            .HasFilter("\"HostedCheckoutLiveMode\" IS NOT NULL AND \"Status\" IN ('Creating', 'Pending')");
        modelBuilder.Entity<PaymentTransaction>().HasIndex(item => new { item.Provider, item.ProviderPaymentId }).IsUnique();
        modelBuilder.Entity<PaymentTransaction>().Property(item => item.ProviderPaymentId).HasMaxLength(120);
        modelBuilder.Entity<PaymentTransaction>().Property(item => item.HostedCheckoutKeyFingerprint).HasMaxLength(64);
        modelBuilder.Entity<PaymentTransaction>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<ScholarshipPolicyVersion>().HasIndex(item => new { item.ScholarshipProgramId, item.Version }).IsUnique();
        modelBuilder.Entity<ScholarshipPolicyVersion>().HasOne(item => item.ScholarshipProgram).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipPolicyVersion>().Property(item => item.MaximumAward).HasPrecision(14, 2);
        modelBuilder.Entity<ScholarshipPolicyVersion>().Property(item => item.QualifyingGrade).HasPrecision(5, 2);
        modelBuilder.Entity<ScholarshipApplication>().HasOne(item => item.PolicyVersion).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipProgram>().HasIndex(x => new { x.InstitutionId, x.Code }).IsUnique();
        modelBuilder.Entity<ScholarshipApplication>().HasIndex(x => new { x.StudentId, x.ScholarshipProgramId, x.AcademicTermId }).IsUnique();
        modelBuilder.Entity<ScholarshipAward>().HasIndex(x => x.ScholarshipApplicationId).IsUnique();
        modelBuilder.Entity<ScholarshipAllocation>().HasIndex(x => x.IdempotencyKey).IsUnique();
        modelBuilder.Entity<FacultyMember>().HasIndex(x => new { x.InstitutionId, x.EmployeeNumber }).IsUnique();
        modelBuilder.Entity<FacultyMember>().HasIndex(x => new { x.InstitutionId, x.Email }).IsUnique();
        modelBuilder.Entity<FacultyAssignment>().HasIndex(x => x.ClassOfferingId).IsUnique();
        modelBuilder.Entity<GradeRecord>().HasIndex(x => x.EnrollmentItemId).IsUnique();
        modelBuilder.Entity<GradeCorrection>().HasIndex(x => new { x.GradeRecordId, x.Status });
        modelBuilder.Entity<DocumentRequest>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<DocumentRequest>().HasIndex(x => new { x.InstitutionId, x.Status, x.RequestedAtUtc });
        modelBuilder.Entity<NstpRecord>().HasIndex(x => new { x.InstitutionId, x.StudentId, x.AcademicTermId, x.Component }).IsUnique();
        modelBuilder.Entity<GraduationEvaluation>().HasIndex(x => new { x.InstitutionId, x.StudentId }).IsUnique();
        modelBuilder.Entity<GraduationApproval>().HasIndex(x => new { x.InstitutionId, x.GraduationEvaluationId, x.Status });
        modelBuilder.Entity<ServiceRequest>().HasIndex(x => new { x.InstitutionId, x.Status, x.RequestedAtUtc });
        modelBuilder.Entity<Clearance>().HasIndex(x => new { x.InstitutionId, x.StudentId, x.AcademicTermId, x.Office }).IsUnique();
        modelBuilder.Entity<ServiceAnnouncement>().HasIndex(x => new { x.InstitutionId, x.Status, x.PublishedAtUtc });
        modelBuilder.Entity<AuditEvent>().HasIndex(x => new { x.InstitutionId, x.OccurredAtUtc });
        modelBuilder.Entity<TuitionFeeSchedule>().HasIndex(item => new { item.AcademicTermId, item.ProgramId })
            .IsUnique().AreNullsDistinct(false);
        modelBuilder.Entity<TuitionFeeSchedule>().HasOne(item => item.AcademicTerm).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TuitionFeeSchedule>().HasOne(item => item.Program).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TuitionFeeSchedule>().Property(item => item.TuitionPerUnit).HasPrecision(14, 2);
        modelBuilder.Entity<TuitionFeeSchedule>().Property(item => item.FixedTuition).HasPrecision(14, 2);
        modelBuilder.Entity<TuitionFeeSchedule>().Property(item => item.MiscellaneousFee).HasPrecision(14, 2);
        modelBuilder.Entity<TuitionFeeSchedule>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<Assessment>().Property(item => item.AssessedUnits).HasPrecision(6, 2);
        modelBuilder.Entity<Assessment>().Property(item => item.TuitionPerUnit).HasPrecision(14, 2);
        modelBuilder.Entity<Assessment>().Property(item => item.FixedTuition).HasPrecision(14, 2);
        modelBuilder.Entity<Assessment>().Property(item => item.MiscellaneousFee).HasPrecision(14, 2);
        modelBuilder.Entity<LedgerEntry>().HasOne(item => item.CorrectsPayment).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LedgerEntry>().HasOne(item => item.PaymentMethod).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LedgerEntry>().Property(item => item.PaymentMethodName).HasMaxLength(80);
        modelBuilder.Entity<PaymentMethod>().HasOne(item => item.Institution).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PaymentMethod>().HasIndex(item => item.PublicId).IsUnique();
        modelBuilder.Entity<PaymentMethod>().HasIndex(item => new { item.InstitutionId, item.NormalizedName }).IsUnique();
        modelBuilder.Entity<PaymentMethod>().Property(item => item.Name).HasMaxLength(80);
        modelBuilder.Entity<PaymentMethod>().Property(item => item.NormalizedName).HasMaxLength(80);
        modelBuilder.Entity<PaymentMethod>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<AssessmentInstallment>().HasOne(item => item.Assessment).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AssessmentInstallment>().HasIndex(item => new { item.AssessmentId, item.Sequence }).IsUnique();
        modelBuilder.Entity<AssessmentInstallment>().Property(item => item.Amount).HasPrecision(14, 2);
        modelBuilder.Entity<AssessmentInstallment>().HasQueryFilter(item => (CampusScope == null && DepartmentScope == null)
            || Assessments.Any(assessment => assessment.Id == item.AssessmentId));
        modelBuilder.Entity<Assessment>().Property(x => x.TotalAmount).HasPrecision(14, 2);
        modelBuilder.Entity<LedgerEntry>().Property(x => x.Amount).HasPrecision(14, 2);
        modelBuilder.Entity<PaymentTransaction>().Property(x => x.Amount).HasPrecision(14, 2);
        modelBuilder.Entity<ClassOffering>().HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClassOffering>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClassOffering>().Property(x => x.RowVersion).IsConcurrencyToken();
        modelBuilder.Entity<Enrollment>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<GradeRecord>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<GradeCorrection>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<AdmissionApplication>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<Enrollment>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Enrollment>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<EnrollmentItem>().HasOne(x => x.ClassOffering).WithMany().HasForeignKey(x => x.ClassOfferingId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Assessment>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Assessment>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LedgerEntry>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LedgerEntry>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PaymentTransaction>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PaymentTransaction>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipProgram>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipApplication>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipApplication>().HasOne(x => x.ScholarshipProgram).WithMany().HasForeignKey(x => x.ScholarshipProgramId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipApplication>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipAward>().HasOne(x => x.ScholarshipApplication).WithOne(x => x.Award).HasForeignKey<ScholarshipAward>(x => x.ScholarshipApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ScholarshipAward>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipAward>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipAllocation>().Property(x => x.Amount).HasPrecision(14, 2);
        modelBuilder.Entity<ScholarshipAllocation>().HasOne(x => x.ScholarshipAward).WithMany(x => x.Allocations).HasForeignKey(x => x.ScholarshipAwardId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ScholarshipAllocation>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScholarshipAllocation>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FacultyMember>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FacultyAssignment>().HasOne(x => x.FacultyMember).WithMany(x => x.Assignments).HasForeignKey(x => x.FacultyMemberId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FacultyAssignment>().HasOne(x => x.ClassOffering).WithMany(x => x.FacultyAssignments).HasForeignKey(x => x.ClassOfferingId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GradeRecord>().Property(x => x.Grade).HasPrecision(5, 2);
        modelBuilder.Entity<GradeRecord>().HasOne(x => x.EnrollmentItem).WithMany().HasForeignKey(x => x.EnrollmentItemId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GradeRecord>().HasOne(x => x.ClassOffering).WithMany().HasForeignKey(x => x.ClassOfferingId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GradeRecord>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GradeCorrection>().Property(x => x.ProposedGrade).HasPrecision(5, 2);
        modelBuilder.Entity<GradeCorrection>().HasOne(x => x.GradeRecord).WithMany().HasForeignKey(x => x.GradeRecordId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GradeCorrection>().HasOne(x => x.RequestedByUser).WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GradeCorrection>().HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<EnrollmentItem>().Property(x => x.RowVersion).IsConcurrencyToken();
        modelBuilder.Entity<AcademicTerm>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AcademicProgram>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Subject>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SubjectPrerequisite>().HasOne(x => x.Subject).WithMany(x => x.Prerequisites).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SubjectPrerequisite>().HasOne(x => x.PrerequisiteSubject).WithMany().HasForeignKey(x => x.PrerequisiteSubjectId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CurriculumCourse>().HasOne(x => x.Program).WithMany(x => x.CurriculumCourses).HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CurriculumCourse>().HasOne(x => x.Subject).WithMany(x => x.CurriculumCourses).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Applicant>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdmissionRequirement>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApplicationRequirement>().HasOne(x => x.AdmissionApplication).WithMany(x => x.Requirements).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ApplicationRequirement>().HasOne(x => x.AdmissionRequirement).WithMany().HasForeignKey(x => x.AdmissionRequirementId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApplicationRequirement>().HasOne(x => x.EvidenceDocument).WithMany().OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<AdmissionDecision>().HasOne(x => x.AdmissionApplication).WithMany(x => x.Decisions).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AdmissionDocument>().HasOne(x => x.AdmissionApplication).WithMany(x => x.Documents).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AdmissionExam>().Property(x => x.Score).HasPrecision(5, 2);
        modelBuilder.Entity<AdmissionExam>().HasOne(x => x.AdmissionApplication).WithMany(x => x.Exams).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AdmissionInterview>().HasOne(x => x.AdmissionApplication).WithMany(x => x.Interviews).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AdmissionApplication>().HasOne(x => x.ConvertedStudent).WithMany().HasForeignKey(x => x.ConvertedStudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<RefreshSession>().HasIndex(x => x.PublicId).IsUnique();
        modelBuilder.Entity<RefreshSession>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<RefreshSession>().HasOne(x => x.User).WithMany(x => x.RefreshSessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<IdentityToken>().HasIndex(x => x.PublicId).IsUnique();
        modelBuilder.Entity<IdentityToken>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<IdentityToken>().HasIndex(x => new { x.UserId, x.Purpose, x.CreatedAtUtc });
        modelBuilder.Entity<IdentityToken>().HasOne(x => x.User).WithMany(x => x.IdentityTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<User>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DocumentRequest>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DocumentRequest>().HasOne(x => x.IssuedByUser).WithMany().HasForeignKey(x => x.IssuedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<NstpRecord>().Property(x => x.Units).HasPrecision(5, 2);
        modelBuilder.Entity<GraduationEvaluation>().Property(x => x.WeightedAverage).HasPrecision(5, 2);
        modelBuilder.Entity<GraduationEvaluation>().Property(x => x.HonorsThreshold).HasPrecision(5, 2);
        modelBuilder.Entity<GraduationApproval>().Property<uint>("RowVersion").IsRowVersion();
        modelBuilder.Entity<GraduationEvaluation>().Property(x => x.RequiredUnits).HasPrecision(6, 2);
        modelBuilder.Entity<GraduationEvaluation>().Property(x => x.EarnedUnits).HasPrecision(6, 2);
        modelBuilder.Entity<GraduationEvaluation>().Property(x => x.NstpUnits).HasPrecision(5, 2);
        modelBuilder.Entity<NstpRecord>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<NstpRecord>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<NstpRecord>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationEvaluation>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationEvaluation>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationEvaluation>().HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationEvaluation>().HasOne(x => x.EvaluatedByUser).WithMany().HasForeignKey(x => x.EvaluatedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<GraduationApproval>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationApproval>().HasOne(x => x.GraduationEvaluation).WithMany(x => x.Approvals).HasForeignKey(x => x.GraduationEvaluationId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GraduationApproval>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationApproval>().HasOne(x => x.RequestedByUser).WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GraduationApproval>().HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceRequest>().HasOne(x => x.HandledByUser).WithMany().HasForeignKey(x => x.HandledByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Clearance>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Clearance>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Clearance>().HasOne(x => x.AcademicTerm).WithMany().HasForeignKey(x => x.AcademicTermId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Clearance>().HasOne(x => x.ClearedByUser).WithMany().HasForeignKey(x => x.ClearedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<ServiceAnnouncement>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ServiceAnnouncement>().HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<AuditEvent>().HasOne(x => x.Institution).WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AuditEvent>().HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.SetNull);
    }
}
