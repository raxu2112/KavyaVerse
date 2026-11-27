using KavyaVerse.Application.DTOs.Auth;
using KavyaVerse.Application.DTOs.Users;
using KavyaVerse.Core.Entities;

namespace KavyaVerse.Application.Interfaces;

public record FileUploadInput(Stream Content, string FileName, string ContentType, long Length);

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(ApplicationUser user, IList<string> roles);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
}

public interface IEmailService
{
    Task SendEmailVerificationAsync(string toEmail, string fullName, string verificationUrl, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(string toEmail, string fullName, string resetUrl, CancellationToken cancellationToken = default);
    Task SendNotificationEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
}

public interface IAuditLogService
{
    Task LogAsync(
        int? userId,
        string action,
        string entityType,
        int? entityId = null,
        string? details = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);
}

public interface IAvatarStorageService
{
    Task<string> SaveAvatarAsync(FileUploadInput file, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType)?> OpenAvatarAsync(string fileName, CancellationToken cancellationToken = default);
    Task DeleteAvatarIfExistsAsync(string? avatarApiPath, CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthSessionResult> RegisterAsync(RegisterRequestDto request, FileUploadInput? avatar, string? ipAddress, string? userAgent, string clientBaseUrl, CancellationToken cancellationToken = default);
    Task<AuthSessionResult> LoginAsync(LoginRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<AuthSessionResult> RefreshTokenAsync(string rawRefreshToken, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? rawRefreshToken, int? userId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<AuthUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default);
    Task ResendVerificationEmailAsync(ResendVerificationRequestDto request, string clientBaseUrl, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequestDto request, string clientBaseUrl, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<AuthSessionResult> ChangePasswordAsync(int userId, ChangePasswordRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
}

public interface IUserProfileService
{
    Task<UserProfileDto> GetOwnProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateOwnProfileAsync(int userId, UpdateProfileRequestDto request, FileUploadInput? newAvatar, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<UserSettingsDto> UpdateSettingsAsync(int userId, UpdateUserSettingsRequestDto request, CancellationToken cancellationToken = default);
    Task<PublicWriterProfileDto> GetPublicProfileByUsernameAsync(string username, int? currentUserId, CancellationToken cancellationToken = default);
}
