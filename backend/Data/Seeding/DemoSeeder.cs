using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Enrollments.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Tersivanta.Api.Features.Students.Entities;
using Tersivanta.Api.Features.Scholarships.Entities;
using Tersivanta.Api.Features.Faculty.Entities;
using Tersivanta.Api.Features.Finance.Entities;

namespace Tersivanta.Api.Data.Seeding;

public static class DemoSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Institutions.AnyAsync())
        {
            if (!await db.Users.AnyAsync())
            {
                var existingInstitution = await db.Institutions.OrderBy(x => x.Id).FirstAsync();
                var existingUser = new User { InstitutionId = existingInstitution.Id, Email = "registrar@northbridge.edu.ph", DisplayName = "Andrea Morales", Role = "registrar", PasswordHash = "pending", EmailVerifiedAtUtc = DateTime.UtcNow };
                existingUser.PasswordHash = new PasswordHasher<User>().HashPassword(existingUser, "ChangeMe!2026");
                db.Users.Add(existingUser);
                await db.SaveChangesAsync();
            }
            var existingInstitutionId = await db.Institutions.OrderBy(x => x.Id).Select(x => x.Id).FirstAsync();
            await EnsureAdministratorAsync(db, existingInstitutionId);
            await EnsureAdmissionRequirementsAsync(db, existingInstitutionId);
            await EnsureOfferingSchedulesAsync(db, existingInstitutionId);
            await EnsureFacultyAsync(db, existingInstitutionId);
            await EnsureScholarshipProgramsAsync(db, existingInstitutionId);
            await EnsureCurriculumAsync(db, existingInstitutionId);
            await EnsureTuitionAsync(db, existingInstitutionId);
            return;
        }
        var institution = new Institution { Name = "Northbridge University", Type = "Private University", AllowApplicantRegistration = true, AllowSelfEnrollment = true };
        db.Institutions.Add(institution);
        await db.SaveChangesAsync();

        var campus = new Campus { Name = "Main Campus", Code = "MAIN", InstitutionId = institution.Id };
        var term = new AcademicTerm { Code = "AY2026-27-1", Label = "1st Semester · AY 2026–2027", InstitutionId = institution.Id, IsCurrent = true };
        var program = new AcademicProgram { Name = "Information Technology", Code = "BSIT", InstitutionId = institution.Id };
        var subjects = new[]
        {
            new Subject { Code = "IT 101", Title = "Introduction to Computing", Units = 3, InstitutionId = institution.Id },
            new Subject { Code = "GE 103", Title = "The Contemporary World", Units = 3, InstitutionId = institution.Id },
            new Subject { Code = "MATH 111", Title = "Mathematics in the Modern World", Units = 3, InstitutionId = institution.Id },
        };
        db.Campuses.Add(campus);
        db.AcademicTerms.Add(term);
        db.Programs.Add(program);
        db.Subjects.AddRange(subjects);
        await db.SaveChangesAsync();
        var offerings = subjects.Select((subject, index) => new ClassOffering
        {
            CampusId = campus.Id,
            AcademicTermId = term.Id,
            SubjectId = subject.Id,
            SectionCode = $"BSIT-1A-{index + 1}",
            Capacity = 40,
            ReservedSeats = 12 + index,
            MeetingDays = index switch { 0 => "MWF", 1 => "TTH", _ => "MWF" },
            StartTime = index switch { 0 => new TimeSpan(8, 0, 0), 1 => new TimeSpan(10, 0, 0), _ => new TimeSpan(13, 0, 0) },
            EndTime = index switch { 0 => new TimeSpan(9, 0, 0), 1 => new TimeSpan(11, 30, 0), _ => new TimeSpan(14, 0, 0) },
            RoomCode = $"ROOM-{index + 101}",
            InstructorName = index switch { 0 => "Dr. Elena Cruz", 1 => "Prof. Marco Lim", _ => "Prof. Sofia Reyes" },
        }).ToArray();
        db.ClassOfferings.AddRange(offerings);
        var students = new[]
        {
            new Student { CampusId = campus.Id, ProgramId = program.Id, StudentNumber = "2026-000184", FirstName = "Mikaela", LastName = "Santos", Email = "mikaela.santos@example.test", YearLevel = "1st year" },
            new Student { CampusId = campus.Id, ProgramId = program.Id, StudentNumber = "2025-000077", FirstName = "Rafael", LastName = "Dela Cruz", Email = "rafael.delacruz@example.test", YearLevel = "2nd year" },
            new Student { CampusId = campus.Id, ProgramId = program.Id, StudentNumber = "2024-000041", FirstName = "Arianna", LastName = "Villanueva", Email = "arianna.villanueva@example.test", YearLevel = "3rd year" },
        };
        db.Students.AddRange(students);
        var applicants = new[]
        {
            new Applicant { InstitutionId = institution.Id, FirstName = "Katrina", LastName = "Reyes", Email = "katrina.reyes@example.test" },
            new Applicant { InstitutionId = institution.Id, FirstName = "Noel", LastName = "Garcia", Email = "noel.garcia@example.test" },
        };
        db.Applicants.AddRange(applicants);
        await db.SaveChangesAsync();
        var passwordHasher = new PasswordHasher<User>();
        var user = new User { InstitutionId = institution.Id, Email = "registrar@northbridge.edu.ph", DisplayName = "Andrea Morales", Role = "registrar", PasswordHash = "pending", EmailVerifiedAtUtc = DateTime.UtcNow };
        user.PasswordHash = passwordHasher.HashPassword(user, "ChangeMe!2026");
        db.Users.Add(user);
        db.AdmissionApplications.AddRange(
            new AdmissionApplication { ApplicantId = applicants[0].Id, ProgramId = program.Id, CampusId = campus.Id, ApplicationNumber = "APP-2026-0018", Type = "Freshman", Status = "For review" },
            new AdmissionApplication { ApplicantId = applicants[1].Id, ProgramId = program.Id, CampusId = campus.Id, ApplicationNumber = "APP-2026-0019", Type = "Transferee", Status = "For review" });
        db.Enrollments.Add(new Enrollment { StudentId = students[0].Id, AcademicTermId = term.Id, Status = "Confirmed", TotalUnits = 9 });
        await db.SaveChangesAsync();
        await EnsureAdministratorAsync(db, institution.Id);
        await EnsureAdmissionRequirementsAsync(db, institution.Id);
        await EnsureFacultyAsync(db, institution.Id);
        await EnsureScholarshipProgramsAsync(db, institution.Id);
        await EnsureCurriculumAsync(db, institution.Id);
        await EnsureTuitionAsync(db, institution.Id);
    }

    private static async Task EnsureAdministratorAsync(AppDbContext db, long institutionId)
    {
        if (await db.Users.AnyAsync(user => user.InstitutionId == institutionId && user.Email == "admin@northbridge.edu.ph"))
        {
            return;
        }

        var administrator = new User
        {
            InstitutionId = institutionId,
            Email = "admin@northbridge.edu.ph",
            DisplayName = "Northbridge Administrator",
            Role = "admin",
            PasswordHash = "pending",
            EmailVerifiedAtUtc = DateTime.UtcNow,
        };
        administrator.PasswordHash = new PasswordHasher<User>().HashPassword(administrator, "ChangeMe!2026");
        db.Users.Add(administrator);
        await db.SaveChangesAsync();
    }

    private static async Task EnsureAdmissionRequirementsAsync(AppDbContext db, long institutionId)
    {
        var definitions = new[]
        {
            (Code: "PSA-BIRTH", Name: "PSA birth certificate"),
            (Code: "SF9", Name: "SF9 / report card"),
            (Code: "GOOD-MORAL", Name: "Good moral character certificate"),
        };
        var requirements = await db.AdmissionRequirements.Where(requirement => requirement.InstitutionId == institutionId).ToListAsync();
        foreach (var definition in definitions.Where(definition => requirements.All(requirement => requirement.Code != definition.Code)))
        {
            var requirement = new AdmissionRequirement { InstitutionId = institutionId, Code = definition.Code, Name = definition.Name };
            db.AdmissionRequirements.Add(requirement);
            requirements.Add(requirement);
        }
        await db.SaveChangesAsync();

        var applications = await db.AdmissionApplications.Where(application => application.Program!.InstitutionId == institutionId
            && application.AcademicTermId == null && application.Status == "For review" && !application.Requirements.Any())
            .Include(application => application.Requirements).ToListAsync();
        foreach (var application in applications)
        {
            foreach (var requirement in requirements.Where(requirement => requirement.IsActive
                && (requirement.ApplicantType is null || requirement.ApplicantType == application.Type)))
            {
                application.Requirements.Add(new ApplicationRequirement
                {
                    AdmissionRequirementId = requirement.Id,
                    Code = requirement.Code,
                    Name = requirement.Name,
                    IsRequired = requirement.IsRequired,
                });
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task EnsureOfferingSchedulesAsync(AppDbContext db, long institutionId)
    {
        var offerings = await db.ClassOfferings
            .Where(offering => offering.AcademicTerm!.InstitutionId == institutionId && offering.AcademicTerm.IsCurrent)
            .OrderBy(offering => offering.SectionCode)
            .ToListAsync();

        foreach (var (offering, index) in offerings.Select((offering, index) => (offering, index)))
        {
            if (!string.IsNullOrWhiteSpace(offering.MeetingDays))
            {
                continue;
            }

            offering.MeetingDays = index % 2 == 0 ? "MWF" : "TTH";
            offering.StartTime = index % 2 == 0 ? new TimeSpan(8 + index, 0, 0) : new TimeSpan(10, 0, 0);
            offering.EndTime = index % 2 == 0 ? new TimeSpan(9 + index, 0, 0) : new TimeSpan(11, 30, 0);
            offering.RoomCode = $"ROOM-{index + 101}";
            offering.InstructorName = $"Faculty {index + 1}";
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureScholarshipProgramsAsync(AppDbContext db, long institutionId)
    {
        var programs = await db.ScholarshipPrograms.Where(program => program.InstitutionId == institutionId).ToListAsync();
        if (programs.Count == 0)
        {
            programs.Add(new ScholarshipProgram
            {
                InstitutionId = institutionId,
                Code = "NB-MERIT",
                Name = "Northbridge Merit Grant",
                BenefitDescription = "Academic merit assistance for currently enrolled students.",
                MaxAward = 25000,
                AllowStacking = false,
            });
            programs.Add(new ScholarshipProgram
            {
                InstitutionId = institutionId,
                Code = "NB-NEED",
                Name = "Northbridge Access Grant",
                BenefitDescription = "Need-based support for tuition and approved student charges.",
                MaxAward = 15000,
                AllowStacking = false,
            });
            db.ScholarshipPrograms.AddRange(programs);
            await db.SaveChangesAsync();
        }

        var term = await db.AcademicTerms.FirstOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent);
        var student = await db.Students.OrderBy(item => item.Id).FirstOrDefaultAsync(item => item.Program!.InstitutionId == institutionId);
        if (term is null || student is null || !await db.Enrollments.AnyAsync(item => item.StudentId == student.Id && item.AcademicTermId == term.Id && item.Status == "Confirmed"))
        {
            return;
        }

        var program = programs[0];
        if (!await db.ScholarshipApplications.AnyAsync(item => item.StudentId == student.Id && item.ScholarshipProgramId == program.Id && item.AcademicTermId == term.Id))
        {
            db.ScholarshipApplications.Add(new ScholarshipApplication { StudentId = student.Id, ScholarshipProgramId = program.Id, AcademicTermId = term.Id, Notes = "Demo application awaiting scholarship review." });
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureTuitionAsync(AppDbContext db, long institutionId)
    {
        var term = await db.AcademicTerms.FirstOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent);
        if (term is null || await db.TuitionFeeSchedules.AnyAsync(item => item.AcademicTermId == term.Id && item.ProgramId == null)) return;
        db.TuitionFeeSchedules.Add(new TuitionFeeSchedule { AcademicTermId = term.Id, TuitionPerUnit = 1500, MiscellaneousFee = 2500 });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureCurriculumAsync(AppDbContext db, long institutionId)
    {
        var program = await db.Programs.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code).FirstOrDefaultAsync();
        var subjects = await db.Subjects.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code).ToListAsync();
        if (program is null || subjects.Count == 0 || await db.CurriculumCourses.AnyAsync(item => item.ProgramId == program.Id))
        {
            return;
        }

        var version = new CurriculumVersion { ProgramId = program.Id, Label = "Demonstration curriculum", IsCurrent = true, PublishedAtUtc = DateTime.UtcNow };
        db.CurriculumVersions.Add(version);
        var students = await db.Students.Where(item => item.ProgramId == program.Id && item.CurriculumVersionId == null).ToListAsync();
        foreach (var student in students) student.CurriculumVersion = version;
        db.CurriculumCourses.AddRange(subjects.Select((subject, index) => new CurriculumCourse
        {
            ProgramId = program.Id,
            CurriculumVersion = version,
            SubjectId = subject.Id,
            YearLevel = index == 0 ? "1st year" : "2nd year",
            Semester = index == 1 ? 2 : 1,
            IsRequired = true,
            Sequence = index + 1,
        }));
        if (subjects.Count > 1)
        {
            db.SubjectPrerequisites.Add(new SubjectPrerequisite { SubjectId = subjects[1].Id, PrerequisiteSubjectId = subjects[0].Id });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureFacultyAsync(AppDbContext db, long institutionId)
    {
        var faculty = await db.FacultyMembers.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Id).ToListAsync();
        if (faculty.Count == 0)
        {
            faculty.AddRange([
                new FacultyMember { InstitutionId = institutionId, EmployeeNumber = "FAC-001", FirstName = "Elena", LastName = "Cruz", Email = "elena.cruz@northbridge.edu.ph", Department = "Information Technology" },
                new FacultyMember { InstitutionId = institutionId, EmployeeNumber = "FAC-002", FirstName = "Marco", LastName = "Lim", Email = "marco.lim@northbridge.edu.ph", Department = "General Education" },
                new FacultyMember { InstitutionId = institutionId, EmployeeNumber = "FAC-003", FirstName = "Sofia", LastName = "Reyes", Email = "sofia.reyes@northbridge.edu.ph", Department = "Mathematics" },
            ]);
            db.FacultyMembers.AddRange(faculty);
            await db.SaveChangesAsync();
        }

        var offerings = await db.ClassOfferings
            .Where(item => item.AcademicTerm!.InstitutionId == institutionId && item.AcademicTerm.IsCurrent)
            .Include(item => item.Subject)
            .OrderBy(item => item.SectionCode)
            .ToListAsync();
        foreach (var (offering, index) in offerings.Select((offering, index) => (offering, index)))
        {
            if (!await db.FacultyAssignments.AnyAsync(item => item.ClassOfferingId == offering.Id))
            {
                db.FacultyAssignments.Add(new FacultyAssignment { ClassOfferingId = offering.Id, FacultyMemberId = faculty[index % faculty.Count].Id });
            }
        }

        var term = await db.AcademicTerms.FirstOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent);
        var enrollment = term is null
            ? null
            : await db.Enrollments
                .Include(item => item.Items)
                .Where(item => item.AcademicTermId == term.Id && item.Status == "Confirmed" && item.Student!.Program!.InstitutionId == institutionId)
                .OrderBy(item => item.Id)
                .FirstOrDefaultAsync();
        if (enrollment is not null)
        {
            foreach (var offering in offerings.Where(offering => enrollment.Items.All(item => item.ClassOfferingId != offering.Id)))
            {
                enrollment.Items.Add(new EnrollmentItem { ClassOfferingId = offering.Id, Units = offering.Subject?.Units ?? 0 });
            }

            if (enrollment.Items.Count > 0)
            {
                enrollment.TotalUnits = enrollment.Items.Sum(item => item.Units);
            }
        }

        await db.SaveChangesAsync();
    }
}
