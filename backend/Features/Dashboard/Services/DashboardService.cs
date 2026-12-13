using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Dashboard.Responses;

namespace Tersivanta.Api.Features.Dashboard.Services;

public sealed class DashboardService(AppDbContext db)
{
    public async Task<DashboardSummaryResponse> GetAsync(ClaimsPrincipal user, Guid? campusPublicId, Guid? termPublicId, CancellationToken cancellationToken)
    {
        if (!long.TryParse(user.FindFirstValue("institution_id"), out var institutionId))
            throw new UnauthorizedAccessException("The session has no institution scope.");

        var campuses = await db.Campuses.AsNoTracking().Where(campus => campus.InstitutionId == institutionId)
            .OrderBy(campus => campus.Name).Select(campus => new { campus.Id, campus.PublicId, campus.Name }).ToListAsync(cancellationToken);
        var campusId = campusPublicId is null ? (long?)null : campuses.SingleOrDefault(campus => campus.PublicId == campusPublicId)?.Id
            ?? throw new KeyNotFoundException("The campus was not found in your scope.");

        var terms = await db.AcademicTerms.AsNoTracking().Where(term => term.InstitutionId == institutionId)
            .OrderByDescending(term => term.Code).ThenByDescending(term => term.Id)
            .Select(term => new { term.Id, term.PublicId, term.Label, term.IsCurrent }).ToListAsync(cancellationToken);
        var term = termPublicId is null ? terms.FirstOrDefault(item => item.IsCurrent) ?? terms.FirstOrDefault()
            : terms.SingleOrDefault(item => item.PublicId == termPublicId)
                ?? throw new KeyNotFoundException("The academic term was not found in your scope.");
        var termId = term?.Id;
        var recentTerms = terms.Skip(term is null ? 0 : terms.IndexOf(term)).Take(6).Reverse().ToArray();
        var recentTermIds = recentTerms.Select(item => item.Id).ToArray();
        var institutionName = await db.Institutions.Where(item => item.Id == institutionId)
            .Select(item => item.Name).SingleAsync(cancellationToken);

        var students = db.Students.AsNoTracking().Where(item => item.Program!.InstitutionId == institutionId
            && (campusId == null || item.CampusId == campusId));
        var enrollments = db.Enrollments.AsNoTracking().Where(item => item.AcademicTerm!.InstitutionId == institutionId
            && (campusId == null || item.Student!.CampusId == campusId));
        var termEnrollments = enrollments.Where(item => item.AcademicTermId == termId);
        var operations = user.IsInRole("admin") || user.IsInRole("registrar");
        var trend = new List<DashboardTrendResponse>();
        var metrics = new List<DashboardMetricResponse>();
        var queue = new List<DashboardWorkQueueItemResponse>();
        if (operations || user.IsInRole("scheduler"))
        {
            var enrolled = await enrollments.Where(item => recentTermIds.Contains(item.AcademicTermId) && item.Status == "Confirmed")
                .GroupBy(item => item.AcademicTermId).Select(group => new { TermId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.TermId, item => item.Count, cancellationToken);
            trend.AddRange(recentTerms.Select(item => new DashboardTrendResponse(item.Label, enrolled.GetValueOrDefault(item.Id))));
            metrics.Add(new("enrolled", "Officially enrolled", termId is long selected ? enrolled.GetValueOrDefault(selected) : 0, term?.Label ?? "", "blue"));
            var pending = await termEnrollments.CountAsync(item => item.Status == "Draft" || item.Status == "Submitted" || item.Status == "Approved", cancellationToken);
            metrics.Add(new("pending-enrollment", "Pending enrollments", pending, term?.Label ?? "", "amber"));
            if (operations) queue.Add(new("Pending enrollments", "Drafts and approvals", pending, "/app/enrollment"));
            if (campusId is null)
            {
                var openSeats = await db.ClassOfferings.Where(item => item.AcademicTermId == termId && item.AcademicTerm!.InstitutionId == institutionId)
                    .SumAsync(item => item.Capacity - item.ReservedSeats, cancellationToken);
                metrics.Add(new("open-seats", "Open class seats", openSeats, term?.Label ?? "", "slate"));
            }
        }

        if (operations || user.IsInRole("admission_officer") || user.IsInRole("student_services"))
            metrics.Add(new("students", "Active students", await students.CountAsync(item => item.Status == "Active", cancellationToken), "", "blue"));

        if (operations || user.IsInRole("admission_officer"))
        {
            var applications = db.AdmissionApplications.Where(item => item.Program!.InstitutionId == institutionId
                && (campusId == null || item.CampusId == campusId));
            var applicationCount = await applications.CountAsync(cancellationToken);
            var pendingCount = await applications.CountAsync(item => item.Status == "For review", cancellationToken);
            metrics.Add(new("applications", "Admission applications", applicationCount, "All admission cycles", "green"));
            metrics.Add(new("pending-admission", "Pending admission reviews", pendingCount, "All admission cycles", "amber"));
            queue.Add(new("Admission applications", "Awaiting review", pendingCount, "/app/admissions"));
        }

        if (operations || user.IsInRole("accounting"))
        {
            var assessed = await db.Assessments.Where(item => item.AcademicTermId == termId && students.Any(student => student.Id == item.StudentId))
                .SumAsync(item => item.TotalAmount, cancellationToken);
            var ledger = db.LedgerEntries.Where(item => item.AcademicTermId == termId && students.Any(student => student.Id == item.StudentId));
            var netLedger = await ledger.SumAsync(item => item.Amount, cancellationToken);
            var payments = await ledger.Where(item => item.EntryType == "Payment" || item.EntryType == "Refund" || item.EntryType == "Reversal")
                .SumAsync(item => item.Amount, cancellationToken);
            metrics.Add(new("assessed", "Tuition assessed", assessed, term?.Label ?? "", "blue", "PHP"));
            metrics.Add(new("collections", "Net collections", -payments, term?.Label ?? "", "green", "PHP"));
            metrics.Add(new("outstanding", "Outstanding balance", assessed + netLedger, term?.Label ?? "", "amber", "PHP"));
        }

        if (operations || user.IsInRole("scholarship_officer"))
        {
            var beneficiaries = await db.ScholarshipAwards.Where(item => item.AcademicTermId == termId && item.Status == "Active"
                && students.Any(student => student.Id == item.StudentId)).Select(item => item.StudentId).Distinct().CountAsync(cancellationToken);
            metrics.Add(new("aid", "Scholarship beneficiaries", beneficiaries, term?.Label ?? "", "green"));
        }

        if (operations)
        {
            var pendingDocuments = await db.DocumentRequests.CountAsync(item => item.InstitutionId == institutionId
                && item.Status != "Issued" && students.Any(student => student.Id == item.StudentId), cancellationToken);
            metrics.Add(new("documents", "Pending document requests", pendingDocuments, "", "slate"));
            queue.Add(new("Registrar requests", "Pending document issuance", pendingDocuments, "/app/registrar"));
        }

        return new(
            institutionName, campuses.SingleOrDefault(campus => campus.Id == campusId)?.Name ?? "All campuses",
            term?.Label ?? "No academic term", metrics, trend, queue,
            campuses.Select(campus => new DashboardFilterOption(campus.PublicId, campus.Name)).ToArray(),
            terms.Select(item => new DashboardFilterOption(item.PublicId, item.Label)).ToArray(), term?.PublicId);
    }
}
