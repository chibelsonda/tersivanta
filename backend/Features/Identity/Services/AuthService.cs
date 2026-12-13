using System.IdentityModel.Tokens.Jwt;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Identity.Exceptions;
using Tersivanta.Api.Features.Identity.Requests;
using Tersivanta.Api.Features.Identity.Responses;

namespace Tersivanta.Api.Features.Identity.Services;

public sealed class AuthService(
    AppDbContext db,
    IConfiguration configuration,
    IHostEnvironment environment,
    IDataProtectionProvider dataProtectionProvider,
    IIdentityEmailSender identityEmailSender)
{
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);
    private static readonly TimeSpan PasswordResetTokenLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan EmailVerificationTokenLifetime = TimeSpan.FromHours(24);
    private const string PasswordResetPurpose = "password-reset";
    private const string EmailVerificationPurpose = "email-verification";

    public Task<List<RegistrationInstitutionResponse>> GetRegistrationInstitutionsAsync(CancellationToken cancellationToken) =>
        db.Institutions.AsNoTracking().Where(item => item.AllowApplicantRegistration).OrderBy(item => item.Name)
            .Select(item => new RegistrationInstitutionResponse(item.PublicId, item.Name)).Take(100).ToListAsync(cancellationToken);

    public async Task<IdentityActionResponse> RegisterApplicantAsync(RegisterApplicantRequest request, CancellationToken cancellationToken)
    {
        var institution = await db.Institutions.SingleOrDefaultAsync(item => item.PublicId == request.InstitutionPublicId
            && item.AllowApplicantRegistration, cancellationToken)
            ?? throw new KeyNotFoundException("Applicant registration is unavailable for the selected institution.");
        var email = NormalizeEmail(request.Email);
        const string message = "If the address is eligible for registration, sign in after verifying your email. Use the verification page to request a new link.";
        if (await db.Users.AnyAsync(item => item.Email == email, cancellationToken))
            return new(message);

        var applicant = await db.Applicants.SingleOrDefaultAsync(item => item.InstitutionId == institution.Id && item.Email == email, cancellationToken);
        var user = new User
        {
            InstitutionId = institution.Id,
            Email = email,
            DisplayName = request.FirstName.Trim() + " " + request.LastName.Trim(),
            Role = "applicant",
            PasswordHash = "",
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, request.Password);
        applicant ??= new Applicant
        {
            InstitutionId = institution.Id,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = request.Phone?.Trim() ?? ""
        };
        applicant.Account = user;
        if (applicant.Id == 0) db.Applicants.Add(applicant);
        await db.SaveChangesAsync(cancellationToken);
        var verification = await ResendEmailVerificationAsync(new(email), cancellationToken);
        return verification with { Message = message };
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users.Include(item => item.Institution).SingleOrDefaultAsync(item => item.Email == request.Email.Trim().ToLowerInvariant() && item.IsActive, cancellationToken);
        var hasher = new PasswordHasher<User>();
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("The email or password is incorrect.");
        }

        if (user.Role == "applicant" && user.EmailVerifiedAtUtc is null)
            throw new InvalidOperationException("Verify your email address before signing in.");

        if ((user.MfaEnabled || (user.Role != "applicant" && user.Institution?.RequireMfa == true)) && (string.IsNullOrWhiteSpace(request.MfaCode) || !IsValidTotp(user, request.MfaCode)))
        {
            throw new MfaRequiredException("A valid authenticator code is required to sign in.");
        }

        return await IssueSessionAsync(user, cancellationToken);
    }

    public async Task<LoginResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(request.RefreshToken);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var session = await db.RefreshSessions.Include(item => item.User).ThenInclude(item => item!.Institution)
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
        if (session is null || session.RevokedAtUtc.HasValue || session.ExpiresAtUtc <= DateTime.UtcNow || session.User is null || !session.User.IsActive)
        {
            throw new UnauthorizedAccessException("The refresh session is invalid or expired.");
        }

        session.RevokedAtUtc = DateTime.UtcNow;
        var response = await IssueSessionAsync(session.User, cancellationToken);
        session.ReplacedByTokenHash = HashToken(response.RefreshToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    public async Task RevokeAsync(RevokeRefreshSessionRequest request, CancellationToken cancellationToken)
    {
        var session = await db.RefreshSessions.SingleOrDefaultAsync(item => item.TokenHash == HashToken(request.RefreshToken), cancellationToken);
        if (session is null || session.RevokedAtUtc.HasValue)
        {
            return;
        }

        session.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IdentityActionResponse> RequestPasswordResetAsync(RequestPasswordResetRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Email == NormalizeEmail(request.Email) && item.IsActive, cancellationToken);
        if (user is null)
        {
            return new("If an active account matches that email, password reset instructions have been prepared.");
        }

        var identityToken = await CreateIdentityTokenAsync(user, PasswordResetPurpose, PasswordResetTokenLifetime, cancellationToken);
        await identityEmailSender.SendAsync(user, PasswordResetPurpose, identityToken.Token, identityToken.ExpiresAtUtc, cancellationToken);
        return new(
            "If an active account matches that email, password reset instructions have been prepared.",
            DevelopmentToken: IsDevelopment() ? identityToken.Token : null);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var identityToken = await db.IdentityTokens.Include(item => item.User)
            .SingleOrDefaultAsync(item => item.TokenHash == HashToken(request.Token)
                && item.Purpose == PasswordResetPurpose
                && item.ConsumedAtUtc == null
                && item.ExpiresAtUtc > now, cancellationToken);
        if (identityToken?.User is null || !identityToken.User.IsActive)
        {
            throw new UnauthorizedAccessException("The password reset token is invalid or expired.");
        }

        identityToken.User.PasswordHash = new PasswordHasher<User>().HashPassword(identityToken.User, request.NewPassword);
        identityToken.ConsumedAtUtc = now;
        await db.RefreshSessions
            .Where(session => session.UserId == identityToken.UserId && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IdentityActionResponse> ResendEmailVerificationAsync(ResendEmailVerificationRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Email == NormalizeEmail(request.Email) && item.IsActive, cancellationToken);
        if (user is null || user.EmailVerifiedAtUtc.HasValue)
        {
            return new("If an active unverified account matches that email, verification instructions have been prepared.");
        }

        var identityToken = await CreateIdentityTokenAsync(user, EmailVerificationPurpose, EmailVerificationTokenLifetime, cancellationToken);
        await identityEmailSender.SendAsync(user, EmailVerificationPurpose, identityToken.Token, identityToken.ExpiresAtUtc, cancellationToken);
        return new(
            "If an active unverified account matches that email, verification instructions have been prepared.",
            DevelopmentToken: IsDevelopment() ? identityToken.Token : null);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var identityToken = await db.IdentityTokens.Include(item => item.User)
            .SingleOrDefaultAsync(item => item.TokenHash == HashToken(request.Token)
                && item.Purpose == EmailVerificationPurpose
                && item.ConsumedAtUtc == null
                && item.ExpiresAtUtc > now, cancellationToken);
        if (identityToken?.User is null || !identityToken.User.IsActive)
        {
            throw new UnauthorizedAccessException("The email verification token is invalid or expired.");
        }

        identityToken.User.EmailVerifiedAtUtc ??= now;
        identityToken.ConsumedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<MfaStatusResponse> GetMfaStatusAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUserAsync(principal, cancellationToken);
        return new(user.MfaEnabled);
    }

    public async Task<MfaSetupResponse> SetupMfaAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUserAsync(principal, cancellationToken);
        if (user.MfaEnabled)
        {
            throw new InvalidOperationException("MFA is already enabled. Disable it before setting up a new authenticator.");
        }

        var secret = CreateBase32Secret();
        user.MfaSecretProtected = CreateMfaProtector().Protect(secret);
        await db.SaveChangesAsync(cancellationToken);
        return new(secret, CreateOtpAuthUri(user.Email, secret), user.MfaEnabled);
    }

    public async Task EnableMfaAsync(ClaimsPrincipal principal, MfaCodeRequest request, CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUserAsync(principal, cancellationToken);
        if (string.IsNullOrWhiteSpace(user.MfaSecretProtected) || !IsValidTotp(user, request.Code))
        {
            throw new UnauthorizedAccessException("The authenticator code is invalid.");
        }

        user.MfaEnabled = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DisableMfaAsync(ClaimsPrincipal principal, MfaCodeRequest request, CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUserAsync(principal, cancellationToken);
        if (user.MfaEnabled && !IsValidTotp(user, request.Code))
        {
            throw new UnauthorizedAccessException("The authenticator code is invalid.");
        }

        user.MfaEnabled = false;
        user.MfaSecretProtected = null;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<LoginResponse> ActivateStudentAsync(ClaimsPrincipal principal, Guid applicationPublicId, ActivateStudentAccountRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await GetAuthenticatedUserAsync(principal, cancellationToken);
        if (user.Role != "applicant" || user.EmailVerifiedAtUtc is null)
            throw new InvalidOperationException("Only a verified applicant account can activate student access.");

        var email = user.Email.ToLowerInvariant();
        var application = await db.AdmissionApplications.AsNoTracking()
            .Where(item => item.PublicId == applicationPublicId && item.Program!.InstitutionId == user.InstitutionId
                && item.Applicant!.AccountId == user.Id && item.Applicant.InstitutionId == user.InstitutionId)
            .Select(item => new
            {
                item.Status,
                StudentMatches = item.ConvertedStudent != null && item.ConvertedStudent.Status == "Active"
                    && item.ConvertedStudent.Program!.InstitutionId == user.InstitutionId && item.ConvertedStudent.Email.ToLower() == email,
                RequiresMfa = item.Applicant!.Institution!.RequireMfa,
            })
            .SingleOrDefaultAsync(cancellationToken) ?? throw new KeyNotFoundException("The application was not found.");
        if (!string.Equals(application.Status, "Accepted", StringComparison.OrdinalIgnoreCase) || !application.StudentMatches)
            throw new InvalidOperationException("Student access is available after acceptance and creation of an active student record.");
        if (application.RequiresMfa && !user.MfaEnabled)
            throw new InvalidOperationException("Set up an authenticator before activating student access.");
        if (user.MfaEnabled && (string.IsNullOrWhiteSpace(request.MfaCode) || !IsValidTotp(user, request.MfaCode)))
            throw new InvalidOperationException("Enter a valid authenticator code.");

        user.Role = "student";
        var now = DateTime.UtcNow;
        await db.RefreshSessions.Where(session => session.UserId == user.Id && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        var session = await IssueSessionAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return session;
    }

    private async Task<LoginResponse> IssueSessionAsync(User user, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var accessExpiresAt = now.Add(AccessTokenLifetime);
        var refreshExpiresAt = now.Add(RefreshTokenLifetime);
        var refreshToken = CreateToken();
        var session = new RefreshSession
        {
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            ExpiresAtUtc = refreshExpiresAt,
        };
        db.RefreshSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return new(
            CreateAccessToken(user, session.PublicId, accessExpiresAt),
            refreshToken,
            accessExpiresAt,
            refreshExpiresAt,
            new AuthenticatedUserResponse(user.PublicId, user.DisplayName, user.Email, user.Role, user.Institution?.Name));
    }

    private async Task<(string Token, DateTime ExpiresAtUtc)> CreateIdentityTokenAsync(User user, string purpose, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var previousTokens = await db.IdentityTokens
            .Where(item => item.UserId == user.Id && item.Purpose == purpose && item.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var previousToken in previousTokens)
        {
            previousToken.ConsumedAtUtc = now;
        }

        var token = CreateToken();
        var expiresAtUtc = now.Add(lifetime);
        db.IdentityTokens.Add(new IdentityToken
        {
            UserId = user.Id,
            Purpose = purpose,
            TokenHash = HashToken(token),
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc,
        });
        await db.SaveChangesAsync(cancellationToken);
        return (token, expiresAtUtc);
    }

    private bool IsDevelopment() => environment.IsDevelopment();

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task<User> GetAuthenticatedUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var publicId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var institutionValue = principal.FindFirstValue("institution_id");
        if (!Guid.TryParse(publicId, out var parsedPublicId) || !long.TryParse(institutionValue, out var institutionId))
        {
            throw new UnauthorizedAccessException("Authentication is required.");
        }

        return await db.Users.Include(item => item.Institution).SingleOrDefaultAsync(
            item => item.PublicId == parsedPublicId && item.InstitutionId == institutionId && item.IsActive,
            cancellationToken) ?? throw new UnauthorizedAccessException("Authentication is required.");
    }

    private IDataProtector CreateMfaProtector() => dataProtectionProvider.CreateProtector("Tersivanta.Identity.MfaSecret.v1");

    private bool IsValidTotp(User user, string code)
    {
        if (string.IsNullOrWhiteSpace(user.MfaSecretProtected))
        {
            return false;
        }

        string secret;
        try
        {
            secret = CreateMfaProtector().Unprotect(user.MfaSecretProtected);
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException)
        {
            return false;
        }

        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        return Enumerable.Range(-1, 3).Any(offset => FixedTimeEquals(GenerateTotp(secret, currentStep + offset), code));
    }

    private static bool FixedTimeEquals(string expected, string actual) => CryptographicOperations.FixedTimeEquals(
        Encoding.ASCII.GetBytes(expected),
        Encoding.ASCII.GetBytes(actual));

    private static string GenerateTotp(string secret, long timeStep)
    {
        var counter = BitConverter.GetBytes(timeStep);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counter);
        }

        using var hmac = new HMACSHA1(DecodeBase32(secret));
        var hash = hmac.ComputeHash(counter);
        var offset = hash[^1] & 0x0f;
        var binary = ((hash[offset] & 0x7f) << 24)
            | ((hash[offset + 1] & 0xff) << 16)
            | ((hash[offset + 2] & 0xff) << 8)
            | (hash[offset + 3] & 0xff);
        return (binary % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static string CreateBase32Secret() => EncodeBase32(RandomNumberGenerator.GetBytes(20));

    private static string EncodeBase32(byte[] bytes)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var builder = new StringBuilder((bytes.Length + 4) / 5 * 8);
        uint buffer = 0;
        var bitsLeft = 0;
        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                builder.Append(alphabet[(int)((buffer >> bitsLeft) & 31)]);
                buffer = bitsLeft == 0 ? 0 : buffer & ((1u << bitsLeft) - 1);
            }
        }

        if (bitsLeft > 0)
        {
            builder.Append(alphabet[(int)((buffer << (5 - bitsLeft)) & 31)]);
        }

        return builder.ToString();
    }

    private static byte[] DecodeBase32(string value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        uint buffer = 0;
        var bitsLeft = 0;
        foreach (var character in value.TrimEnd('=').ToUpperInvariant())
        {
            var digit = alphabet.IndexOf(character);
            if (digit < 0)
            {
                throw new FormatException("Invalid base32 secret.");
            }

            buffer = (buffer << 5) | (uint)digit;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                bytes.Add((byte)((buffer >> bitsLeft) & 0xff));
                buffer = bitsLeft == 0 ? 0 : buffer & ((1u << bitsLeft) - 1);
            }
        }

        return bytes.ToArray();
    }

    private static string CreateOtpAuthUri(string email, string secret) =>
        $"otpauth://totp/Tersivanta:{Uri.EscapeDataString(email)}?secret={secret}&issuer=Tersivanta&digits=6&period=30";

    private string CreateAccessToken(User user, Guid sessionId, DateTime expiresAtUtc)
    {
        var key = configuration["TERSIVANTA_JWT_SIGNING_KEY"]
            ?? "tersivanta-development-signing-key-change-me-32-chars";
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            "Tersivanta.Api",
            "Tersivanta.Web",
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.PublicId.ToString()),
                new Claim("sid", sessionId.ToString()),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("institution_id", user.InstitutionId.ToString()),
            ],
            expires: expiresAtUtc,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string CreateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
        .Replace("+", "-", StringComparison.Ordinal)
        .Replace("/", "_", StringComparison.Ordinal)
        .TrimEnd('=');

    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
