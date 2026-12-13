using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Notifications.Services;
using Tersivanta.Api.Features.Registrar.Entities;
using Tersivanta.Api.Features.Registrar.Requests;
using Tersivanta.Api.Features.Registrar.Responses;

namespace Tersivanta.Api.Features.Registrar.Services;

public sealed class RegistrarService(AppDbContext db, NotificationService notifications)
{
    public async Task<DocumentRequestOverviewResponse> GetDocumentRequestsAsync(ClaimsPrincipal user, string? status, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var query = AccessibleRequests(user, institutionId).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(item => item.Status == status.Trim());
        }

        var requests = await query
            .OrderBy(item => item.Status == "Requested" ? 0 : 1)
            .ThenByDescending(item => item.RequestedAtUtc)
            .Select(ToResponseExpression())
            .ToListAsync(cancellationToken);
        return new(
            requests.Count(item => item.Status == "Requested"),
            requests.Count(item => item.Status == "Issued"),
            requests);
    }

    public async Task<DocumentRequestResponse> CreateDocumentRequestAsync(ClaimsPrincipal user, CreateDocumentRequestRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var email = user.FindFirstValue(ClaimTypes.Email);
        var studentOnly = user.IsInRole("student");
        var student = await db.Students
            .Include(item => item.Program)
            .SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId
                && (!studentOnly || (email != null && item.Email.ToLower() == email)), cancellationToken)
            ?? throw new KeyNotFoundException("The student was not found in the authorized scope.");
        var documentRequest = new DocumentRequest
        {
            InstitutionId = institutionId,
            StudentId = student.Id,
            DocumentType = request.DocumentType.Trim(),
            Purpose = request.Purpose.Trim(),
        };
        db.DocumentRequests.Add(documentRequest);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(documentRequest, student);
    }

    public async Task<DocumentRequestResponse> IssueDocumentRequestAsync(ClaimsPrincipal user, Guid publicId, IssueDocumentRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var requestEntity = await db.DocumentRequests
            .Include(item => item.Student)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The document request was not found in the authorized scope.");
        if (requestEntity.Status == "Issued") return ToResponse(requestEntity, requestEntity.Student!);
        requestEntity.Status = "Issued";
        requestEntity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? requestEntity.Notes : request.Notes.Trim();
        requestEntity.IssuedAtUtc = DateTime.UtcNow;
        requestEntity.IssuedByUserId = await GetUserIdAsync(user, institutionId, cancellationToken);
        requestEntity.FileName = BuildFileName(requestEntity);
        requestEntity.ContentType = "text/html; charset=utf-8";
        requestEntity.Content = Encoding.UTF8.GetBytes(await BuildDocumentContentAsync(requestEntity, cancellationToken));
        await notifications.QueueForStudentAsync(requestEntity.StudentId, $"document:{requestEntity.PublicId}:Issued",
            "Registrar document issued", "Your requested document is available.", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(requestEntity, requestEntity.Student!);
    }

    public async Task<DocumentDownloadResponse> DownloadDocumentAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var request = await AccessibleRequests(user, institutionId).AsNoTracking()
            .SingleOrDefaultAsync(item => item.PublicId == publicId, cancellationToken)
            ?? throw new KeyNotFoundException("The document request was not found in the authorized scope.");
        if (request.Status != "Issued" || request.Content is null || string.IsNullOrWhiteSpace(request.FileName) || string.IsNullOrWhiteSpace(request.ContentType))
        {
            throw new InvalidOperationException("The document has not been issued and cannot be downloaded.");
        }

        return new(request.PublicId, request.FileName, request.ContentType, Convert.ToBase64String(request.Content));
    }

    private static DocumentRequestResponse ToResponse(DocumentRequest request, Features.Students.Entities.Student student) => new(
        request.PublicId,
        student.PublicId,
        student.StudentNumber,
        student.FirstName + " " + student.LastName,
        request.DocumentType,
        request.Purpose,
        request.Status,
        request.Notes,
        request.RequestedAtUtc,
        request.IssuedAtUtc,
        request.Content is not null);

    private static System.Linq.Expressions.Expression<Func<DocumentRequest, DocumentRequestResponse>> ToResponseExpression() =>
        request => new(
            request.PublicId,
            request.Student!.PublicId,
            request.Student.StudentNumber,
            request.Student.FirstName + " " + request.Student.LastName,
            request.DocumentType,
            request.Purpose,
            request.Status,
            request.Notes,
            request.RequestedAtUtc,
            request.IssuedAtUtc,
            request.Content != null);

    private IQueryable<DocumentRequest> AccessibleRequests(ClaimsPrincipal user, long institutionId)
    {
        var requests = db.DocumentRequests.Where(item => item.InstitutionId == institutionId);
        if (!user.IsInRole("student")) return requests;
        var email = user.FindFirstValue(ClaimTypes.Email);
        return requests.Where(item => email != null && item.Student!.Email.ToLower() == email
            && item.Student.Program!.InstitutionId == institutionId);
    }

    private static string BuildFileName(DocumentRequest request) => $"registrar-{request.PublicId:N}.html";

    private async Task<string> BuildDocumentContentAsync(DocumentRequest request, CancellationToken cancellationToken)
    {
        var student = request.Student!;
        var institution = await db.Institutions.Where(item => item.Id == request.InstitutionId)
            .Select(item => item.Name).SingleAsync(cancellationToken);
        var program = await db.Programs.Where(item => item.Id == student.ProgramId)
            .Select(item => item.Name).SingleAsync(cancellationToken);
        var issuer = await db.Users.Where(item => item.Id == request.IssuedByUserId && item.InstitutionId == request.InstitutionId)
            .Select(item => item.DisplayName).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("An authorized registrar must issue the document.");
        var title = request.DocumentType.Trim();
        var lines = new StringBuilder();
        if (title.Equals("Transcript of records", StringComparison.OrdinalIgnoreCase)
            || title.Equals("Certificate of grades", StringComparison.OrdinalIgnoreCase))
        {
            var grades = await db.GradeRecords.AsNoTracking().Where(item => item.StudentId == student.Id && item.Grade != null
                && item.Status == "Published" && item.ClassOffering!.AcademicTerm!.InstitutionId == request.InstitutionId)
                .OrderBy(item => item.ClassOffering!.AcademicTerm!.Code).ThenBy(item => item.ClassOffering!.Subject!.Code)
                .Select(item => new
                {
                    item.ClassOffering!.AcademicTerm!.Label,
                    item.ClassOffering.Subject!.Code,
                    item.ClassOffering.Subject.Title,
                    item.Grade,
                    item.EnrollmentItem!.Units
                }).ToListAsync(cancellationToken);
            if (grades.Count == 0) throw new InvalidOperationException("The student has no published grades to certify.");
            lines.Append("<table><thead><tr><th>Term</th><th>Subject</th><th>Grade</th><th>Units</th></tr></thead><tbody>");
            foreach (var row in grades)
                lines.Append($"<tr><td>{Encode(row.Label)}</td><td>{Encode(row.Code)} · {Encode(row.Title)}</td><td>{row.Grade?.ToString("0.##", CultureInfo.InvariantCulture)}</td><td>{row.Units.ToString("0.##", CultureInfo.InvariantCulture)}</td></tr>");
            lines.Append("</tbody></table>");
        }
        else if (title.Equals("Certificate of enrollment", StringComparison.OrdinalIgnoreCase)
            || title.Equals("Certificate of registration", StringComparison.OrdinalIgnoreCase))
        {
            var registration = await db.Enrollments.AsNoTracking().Where(item => item.StudentId == student.Id
                && item.Status == "Confirmed" && item.AcademicTerm!.InstitutionId == request.InstitutionId)
                .OrderByDescending(item => item.AcademicTerm!.Code)
                .Select(item => new
                {
                    item.AcademicTerm!.Label,
                    item.TotalUnits,
                    Sections = item.Items
                    .Select(section => new
                    {
                        section.ClassOffering!.Subject!.Code,
                        section.ClassOffering.Subject.Title,
                        section.ClassOffering.SectionCode,
                        section.Units
                    }).ToList()
                }).FirstOrDefaultAsync(cancellationToken)
                ?? throw new InvalidOperationException("The student has no confirmed enrollment to certify.");
            lines.Append($"<p>Confirmed enrollment for <strong>{Encode(registration.Label)}</strong>. Total units: {registration.TotalUnits.ToString("0.##", CultureInfo.InvariantCulture)}.</p>");
            if (title.Equals("Certificate of registration", StringComparison.OrdinalIgnoreCase))
            {
                lines.Append("<table><thead><tr><th>Subject</th><th>Section</th><th>Units</th></tr></thead><tbody>");
                foreach (var row in registration.Sections)
                    lines.Append($"<tr><td>{Encode(row.Code)} · {Encode(row.Title)}</td><td>{Encode(row.SectionCode)}</td><td>{row.Units.ToString("0.##", CultureInfo.InvariantCulture)}</td></tr>");
                lines.Append("</tbody></table>");
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Notes))
                throw new InvalidOperationException("Provide the registrar’s certification statement in the issuance notes.");
            lines.Append($"<p>{Encode(request.Notes)}</p>");
        }

        return $$"""
            <!doctype html><html lang="en"><head><meta charset="utf-8">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'">
            <title>{{Encode(title)}}</title>
            <style>body{font:14px/1.5 system-ui,sans-serif;max-width:850px;margin:3rem auto;padding:0 1rem;color:#121826}header{border-bottom:1px solid #536180;margin-bottom:2rem}p{margin:.5rem 0}table{width:100%;border-collapse:collapse;margin:1rem 0}td,th{text-align:left;border:1px solid #aaa;padding:.4rem}footer{margin-top:2rem}small{display:block} @media print{body{margin:0;max-width:none}thead{display:table-header-group} }</style>
            </head><body><header><strong>{{Encode(institution)}}</strong><p>Office of the Registrar</p><h1>{{Encode(title)}}</h1></header>
            <p><strong>{{Encode(student.FirstName + " " + student.LastName)}}</strong> · {{Encode(student.StudentNumber)}}</p>
            <p>{{Encode(program)}}</p><p>Purpose: {{Encode(request.Purpose)}}</p>{{lines}}
            <footer><p>Issued by {{Encode(issuer)}} on {{request.IssuedAtUtc:yyyy-MM-dd}} UTC</p><small>Document reference {{request.PublicId}}</small></footer></body></html>
            """;
    }

    private static string Encode(string input) => WebUtility.HtmlEncode(input);

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");

    private async Task<long?> GetUserIdAsync(ClaimsPrincipal user, long institutionId, CancellationToken cancellationToken)
    {
        return Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? await db.Users.Where(item => item.PublicId == publicId && item.InstitutionId == institutionId).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
    }
}
