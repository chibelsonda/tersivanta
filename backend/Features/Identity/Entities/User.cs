using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Identity.Entities;

public sealed class User
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public long InstitutionId { get; set; }
    public long? CampusId { get; set; }
    public Campus? Campus { get; set; }
    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public string? ClearanceOffice { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public required string Role { get; set; }
    public required string PasswordHash { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? EmailVerifiedAtUtc { get; set; }
    public bool MfaEnabled { get; set; }
    public string? MfaSecretProtected { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public ICollection<RefreshSession> RefreshSessions { get; set; } = [];
    public ICollection<IdentityToken> IdentityTokens { get; set; } = [];
}

public sealed class RefreshSession
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public User? User { get; set; }
}

public sealed class IdentityToken
{
    public long Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public required string Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public User? User { get; set; }
}
