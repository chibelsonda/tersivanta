using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Registrar.Entities;
using Tersivanta.Api.Features.Registrar.Requests;
using Tersivanta.Api.Features.Registrar.Responses;

namespace Tersivanta.Api.Features.Registrar.Services;

public sealed class RegistrarService(AppDbContext db)
{
    public async Task<DocumentRequestOverviewResponse> GetDocumentRequestsAsync(ClaimsPrincipal user, string? status, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var query = db.DocumentRequests
            .AsNoTracking()
            .Include(item => item.Student)
            .Where(item => item.InstitutionId == institutionId);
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
        var student = await db.Students
            .Include(item => item.Program)
            .SingleOrDefaultAsync(item => item.PublicId == request.StudentPublicId && item.Program!.InstitutionId == institutionId, cancellationToken)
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
        requestEntity.ContentType = "text/plain; charset=utf-8";
        requestEntity.Content = Encoding.UTF8.GetBytes(BuildDocumentContent(requestEntity, requestEntity.Student!));
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(requestEntity, requestEntity.Student!);
    }

    public async Task<DocumentDownloadResponse> DownloadDocumentAsync(ClaimsPrincipal user, Guid publicId, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var request = await db.DocumentRequests.AsNoTracking()
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.InstitutionId == institutionId, cancellationToken)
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

    private static string BuildFileName(DocumentRequest request) => $"{request.DocumentType.Replace(' ', '-').ToLowerInvariant()}-{request.PublicId:N}.txt";

    private static string BuildDocumentContent(DocumentRequest request, Features.Students.Entities.Student student) => $"TERSIVANTA\nOFFICIAL REGISTRAR DOCUMENT\n\nDocument: {request.DocumentType}\nStudent: {student.FirstName} {student.LastName}\nStudent number: {student.StudentNumber}\nPurpose: {request.Purpose}\nIssued at (UTC): {request.IssuedAtUtc:O}\nVerification ID: {request.PublicId}\n\nThis document was generated by the Tersivanta registrar workflow.";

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
