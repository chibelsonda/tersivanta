using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;

namespace Tersivanta.Api.Common.Security;

public static class InstitutionAccess
{
    public const string CampusClaim = "campus_id";
    public const string DepartmentClaim = "department_id";
    public const string ClearanceOfficeClaim = "clearance_office";

    public static Guid RequireAccountPublicId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue("sub"), out var publicId)
            ? publicId : throw new UnauthorizedAccessException("Institution account is required.");

    public static async Task ValidateAccountAsync(TokenValidatedContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity
            || !Guid.TryParse(identity.FindFirst("sub")?.Value, out var publicId)
            || !Guid.TryParse(identity.FindFirst("sid")?.Value, out var sessionId)
            || !long.TryParse(identity.FindFirst("institution_id")?.Value, out var institutionId))
        {
            context.Fail("Institution account is required.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var account = await db.Users.AsNoTracking().Where(user => user.PublicId == publicId && user.InstitutionId == institutionId && user.IsActive
            && user.RefreshSessions.Any(session => session.PublicId == sessionId && session.RevokedAtUtc == null && session.ExpiresAtUtc > DateTime.UtcNow))
            .Select(user => new { user.Role, user.CampusId, user.DepartmentId, user.ClearanceOffice, user.Email, user.EmailVerifiedAtUtc, user.MfaEnabled, RequireMfa = user.Institution!.RequireMfa })
            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        if (account is null || !identity.HasClaim(ClaimTypes.Role, account.Role)
            || (account.Role == "applicant" && account.EmailVerifiedAtUtc is null)
            || (account.Role != "applicant" && account.RequireMfa && !account.MfaEnabled))
        {
            context.Fail("The institution account changed. Sign in again.");
            return;
        }

        identity.AddClaim(new Claim(ClaimTypes.Email, account.Email));
        if (account.CampusId is long campusId) identity.AddClaim(new Claim(CampusClaim, campusId.ToString()));
        if (account.DepartmentId is long departmentId) identity.AddClaim(new Claim(DepartmentClaim, departmentId.ToString()));
        if (!string.IsNullOrWhiteSpace(account.ClearanceOffice))
            identity.AddClaim(new Claim(ClearanceOfficeClaim, account.ClearanceOffice));
    }
}
