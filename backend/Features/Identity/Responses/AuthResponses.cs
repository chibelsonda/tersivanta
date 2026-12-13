namespace Tersivanta.Api.Features.Identity.Responses;

public sealed record AuthenticatedUserResponse(Guid PublicId, string DisplayName, string Email, string Role, string? InstitutionName);

public sealed record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc,
    AuthenticatedUserResponse User);

public sealed record IdentityActionResponse(string Message, string? DevelopmentToken = null);

public sealed record MfaStatusResponse(bool Enabled);

public sealed record MfaSetupResponse(string Secret, string OtpauthUri, bool Enabled);

public sealed record RegistrationInstitutionResponse(Guid PublicId, string Name);
