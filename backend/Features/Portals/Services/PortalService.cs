using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Admissions.Responses;
using Tersivanta.Api.Features.Portals.Requests;
using Tersivanta.Api.Features.Finance.Services;
using Tersivanta.Api.Features.Portals.Responses;

namespace Tersivanta.Api.Features.Portals.Services;

public sealed class PortalService(AppDbContext db, InstallmentService installments)
{
    public async Task<StudentPortalResponse> GetStudentAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var email = user.FindFirstValue(ClaimTypes.Email);
        var student = await db.Students.AsNoTracking().Where(item => item.Program!.InstitutionId == institutionId
            && email != null && item.Email.ToLower() == email)
            .Select(item => new
            {
                item.Id,
                item.PublicId,
                item.StudentNumber,
                item.FirstName,
                item.LastName,
                item.YearLevel,
                Program = item.Program!.Name,
                Campus = item.Campus!.Name,
                SelfEnrollment = item.Program.Institution!.AllowSelfEnrollment
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("This account is not linked to a student record.");
        var enrollments = await db.Enrollments.AsNoTracking().Where(item => item.StudentId == student.Id && item.AcademicTerm!.InstitutionId == institutionId)
            .OrderByDescending(item => item.AcademicTerm!.Code).Take(12)
            .Select(item => new StudentPortalEnrollment(item.PublicId, item.AcademicTerm!.Label, item.Status, item.TotalUnits,
                item.Items.OrderBy(row => row.ClassOffering!.Subject!.Code)
                    .Select(row => new StudentPortalClass(row.ClassOffering!.Subject!.Code, row.ClassOffering.SectionCode,
                        row.ClassOffering.MeetingDays, row.ClassOffering.StartTime, row.ClassOffering.EndTime, row.ClassOffering.RoomCode)).ToList()))
            .ToListAsync(cancellationToken);
        var grades = await db.GradeRecords.AsNoTracking().Where(item => item.StudentId == student.Id && item.Status == "Published"
            && item.Grade != null && item.ClassOffering!.AcademicTerm!.InstitutionId == institutionId)
            .OrderByDescending(item => item.ClassOffering!.AcademicTerm!.Code).ThenBy(item => item.ClassOffering!.Subject!.Code).Take(200)
            .Select(item => new StudentPortalGrade(item.ClassOffering!.Subject!.Code, item.ClassOffering.AcademicTerm!.Label, item.Grade!.Value, item.Remarks))
            .ToListAsync(cancellationToken);
        var assessments = await db.Assessments.AsNoTracking().Where(item => item.StudentId == student.Id && item.AcademicTerm!.InstitutionId == institutionId)
            .OrderByDescending(item => item.AcademicTerm!.Code).Take(12)
            .Select(item => new { item.Id, item.AcademicTerm!.Label, item.TotalAmount, item.AcademicTermId, TermPublicId = item.AcademicTerm.PublicId })
            .ToListAsync(cancellationToken);
        var statements = new List<StudentPortalStatement>();
        foreach (var assessment in assessments)
        {
            var termLedger = db.LedgerEntries.Where(row => row.StudentId == student.Id && row.AcademicTermId == assessment.AcademicTermId);
            var netLedger = await termLedger.SumAsync(row => row.Amount, cancellationToken);
            var entries = await termLedger.OrderByDescending(row => row.PostedAtUtc).Take(100)
                .Select(row => new StudentPortalEntry(row.PublicId, row.PostedAtUtc, row.EntryType, row.Description, row.Amount)).ToListAsync(cancellationToken);
            statements.Add(new(assessment.TermPublicId, assessment.Label, assessment.TotalAmount, assessment.TotalAmount + netLedger, entries,
                await installments.GetAsync(assessment.Id, -netLedger, cancellationToken)));
        }
        var notices = await db.ServiceAnnouncements.AsNoTracking().Where(item => item.InstitutionId == institutionId && item.Status == "Published"
            && (item.Audience == "All students" || item.Audience == "Institution-wide") && (item.ExpiresAtUtc == null || item.ExpiresAtUtc > DateTime.UtcNow))
            .OrderByDescending(item => item.PublishedAtUtc).Take(20)
            .Select(item => new StudentPortalNotice(item.Title, item.Message, item.PublishedAtUtc)).ToListAsync(cancellationToken);
        var clearances = await db.Clearances.AsNoTracking().Where(item => item.StudentId == student.Id && item.InstitutionId == institutionId)
            .OrderByDescending(item => item.RequestedAtUtc).Take(30)
            .Select(item => new StudentPortalStatus(item.Office + " · " + item.AcademicTerm!.Label, item.Status)).ToListAsync(cancellationToken);
        var documents = await db.DocumentRequests.AsNoTracking().Where(item => item.StudentId == student.Id && item.InstitutionId == institutionId)
            .OrderByDescending(item => item.RequestedAtUtc).Take(30)
            .Select(item => new StudentPortalStatus(item.DocumentType, item.Status)).ToListAsync(cancellationToken);
        var scholarships = await db.ScholarshipApplications.AsNoTracking().Where(item => item.StudentId == student.Id && item.AcademicTerm!.InstitutionId == institutionId)
            .OrderByDescending(item => item.CreatedAtUtc).Take(30)
            .Select(item => new StudentPortalStatus(item.ScholarshipProgram!.Name + " · " + item.AcademicTerm!.Label, item.Status)).ToListAsync(cancellationToken);
        return new(student.PublicId, student.StudentNumber, student.FirstName + " " + student.LastName, student.Program, student.Campus,
            student.YearLevel, student.SelfEnrollment, enrollments, grades, statements, notices, clearances, documents, scholarships);
    }

    public async Task<ApplicantPortalResponse> GetApplicantAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var owner = await ApplicantIdAsync(user, institutionId, cancellationToken);
        var institution = await db.Institutions.AsNoTracking().SingleAsync(item => item.Id == institutionId, cancellationToken);
        var campuses = await db.Campuses.AsNoTracking().Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Name)
            .Select(item => new PortalOption(item.PublicId, item.Name)).ToListAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code)
            .Select(item => new PortalOption(item.PublicId, item.Code + " · " + item.Name)).ToListAsync(cancellationToken);
        var applications = await db.AdmissionApplications.AsNoTracking().Where(item => item.ApplicantId == owner && item.Program!.InstitutionId == institutionId)
            .OrderByDescending(item => item.SubmittedAtUtc).Take(30)
            .Select(item => new AdmissionListItemResponse(item.PublicId, item.Applicant!.FirstName + " " + item.Applicant.LastName,
                item.ApplicationNumber, item.Program!.Code + " · " + item.Program.Name, item.Type, item.SubmittedAtUtc, item.Status)).ToListAsync(cancellationToken);
        return new(institution.Name, campuses, programs, applications,
            institution.AllowApplicantRegistration && await db.AcademicTerms.AnyAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken));
    }

    public async Task<Guid> SubmitApplicationAsync(ClaimsPrincipal user, SubmitApplicationRequest request, CancellationToken cancellationToken)
    {
        var institutionId = GetInstitution(user);
        var owner = await ApplicantIdAsync(user, institutionId, cancellationToken);
        var term = await db.AcademicTerms.FirstOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent && item.Institution!.AllowApplicantRegistration, cancellationToken)
            ?? throw new InvalidOperationException("Applications are closed.");
        var program = await db.Programs.SingleOrDefaultAsync(item => item.PublicId == request.ProgramPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The program was not found.");
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var existing = await db.AdmissionApplications.SingleOrDefaultAsync(item => item.ApplicantId == owner && item.ProgramId == program.Id
            && item.CampusId == campus.Id && item.AcademicTermId == term.Id, cancellationToken);
        if (existing is not null) return existing.PublicId;

        var requirements = await db.AdmissionRequirements.AsNoTracking().Where(item => item.InstitutionId == institutionId
                && item.IsActive && (item.ApplicantType == null || item.ApplicantType == request.Type))
            .Select(item => new ApplicationRequirement
            {
                AdmissionRequirementId = item.Id,
                Code = item.Code,
                Name = item.Name,
                IsRequired = item.IsRequired,
            }).ToListAsync(cancellationToken);
        var application = new AdmissionApplication
        {
            ApplicantId = owner,
            ProgramId = program.Id,
            CampusId = campus.Id,
            AcademicTermId = term.Id,
            Type = request.Type,
            ApplicationNumber = $"APP-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}",
            Requirements = requirements,
        };
        db.AdmissionApplications.Add(application);
        await db.SaveChangesAsync(cancellationToken);
        return application.PublicId;
    }

    private async Task<long> ApplicantIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken)
    {
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId);
        return await db.Applicants.Where(item => item.InstitutionId == institutionId && item.Account!.PublicId == publicId)
            .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("This account is not linked to an applicant record.");
    }

    private static long GetInstitution(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
