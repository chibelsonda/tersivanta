using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Responses;

namespace Tersivanta.Api.Features.Finance.Services;

public sealed class PaymentMethodService(AppDbContext db)
{
    public async Task<IReadOnlyList<PaymentMethodResponse>> ListAsync(
        ClaimsPrincipal user, bool includeInactive, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        return await db.PaymentMethods.AsNoTracking().Where(item => item.InstitutionId == institutionId && (includeInactive || item.IsActive))
            .OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Select(item => new PaymentMethodResponse(item.PublicId, item.Name, item.IsActive)).ToListAsync(cancellationToken);
    }

    public async Task<PaymentMethodResponse> SaveAsync(ClaimsPrincipal user, SavePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitution(user);
        var name = request.Name.Trim();
        var normalizedName = name.ToUpperInvariant();
        var method = request.PublicId is Guid publicId
            ? await db.PaymentMethods.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.PublicId == publicId, cancellationToken)
                ?? throw new KeyNotFoundException("The payment method was not found.")
            : new PaymentMethod { InstitutionId = institutionId, Name = name, NormalizedName = normalizedName };
        if (await db.PaymentMethods.AnyAsync(item => item.InstitutionId == institutionId && item.NormalizedName == normalizedName
                && item.PublicId != method.PublicId, cancellationToken))
            throw new InvalidOperationException("A payment method with this name already exists.");
        method.Name = name;
        method.NormalizedName = normalizedName;
        method.IsActive = request.IsActive!.Value;
        if (request.PublicId is null) db.PaymentMethods.Add(method);
        await db.SaveChangesAsync(cancellationToken);
        return new(method.PublicId, method.Name, method.IsActive);
    }

    public async Task<PaymentMethod> FindAsync(long institutionId, Guid publicId, CancellationToken cancellationToken) =>
        await db.PaymentMethods.AsNoTracking().SingleOrDefaultAsync(item => item.InstitutionId == institutionId
            && item.PublicId == publicId, cancellationToken)
        ?? throw new KeyNotFoundException("The payment method was not found.");

    private static long RequireInstitution(ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
            ? institutionId : throw new UnauthorizedAccessException("The session has no institution scope.");
}
