using System.Text;
using KavyaVerse.Application.DTOs.Auth;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Constants;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using KavyaVerse.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KavyaVerse.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IAvatarStorageService _avatarStorageService;
    private readonly IEmailService _emailService;
    private readonly IAuditLogService _auditLogService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        KavyaVerseDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IAvatarStorageService avatarStorageService,
        IEmailService emailService,
        IAuditLogService auditLogService,
        IOptions<JwtSettings> jwtOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _avatarStorageService = avatarStorageService;
        _emailService = emailService;
        _auditLogService = auditLogService;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<AuthSessionResult> RegisterAsync(
        RegisterRequestDto request,
        FileUploadInput? avatar,
        string? ipAddress,
        string? userAgent,
        string clientBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var websiteSettings = await _dbContext.WebsiteSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (websiteSettings is { AllowRegistrations: false })
        {
            throw new ForbiddenAccessException("New user registrations are currently disabled by the administrator.");
        }

        var normalizedEmail = request.Email.Trim();
        var normalizedUsername = request.Username.Trim();

        if (await _userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        if (await _userManager.FindByNameAsync(normalizedUsername) is not null)
        {
            throw new ConflictException("This username is already taken.");
        }

        string? avatarPath = null;
        if (avatar is not null)
        {
            avatarPath = await _avatarStorageService.SaveAvatarAsync(avatar, cancellationToken);
        }

        var now = DateTime.UtcNow;
        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            UserName = normalizedUsername,
            Email = normalizedEmail,
            Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim(),
            ProfilePicturePath = avatarPath,
            IsActive = true,
            IsSuspended = false,
            CreatedAt = now,
            UpdatedAt = now,
            LastLoginAt = now
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            await _avatarStorageService.DeleteAvatarIfExistsAsync(avatarPath, cancellationToken);
            var errorMessage = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw new BadRequestException(errorMessage);
        }

        await _userManager.AddToRoleAsync(user, RoleNames.User);

        _dbContext.UserSettings.Add(new UserSetting
        {
            UserId = user.Id,
            UpdatedAt = now
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        await SendVerificationLinkAsync(user, clientBaseUrl, cancellationToken);

        await _auditLogService.LogAsync(
            user.Id,
            "UserRegistered",
            "ApplicationUser",
            user.Id,
            $"Registered user '{user.UserName}'.",
            ipAddress,
            userAgent,
            cancellationToken);

        if (websiteSettings is { RequireEmailVerification: true })
        {
            return new AuthSessionResult
            {
                Response = new AuthResponseDto
                {
                    AccessToken = string.Empty,
                    ExpiresAtUtc = now,
                    User = MapAuthUser(user, [RoleNames.User])
                }
            };
        }

        return await CreateSessionAsync(user, ipAddress, cancellationToken);
    }

    public async Task<AuthSessionResult> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var identifier = request.EmailOrUsername.Trim();
        var user = identifier.Contains('@')
            ? await _userManager.FindByEmailAsync(identifier)
            : await _userManager.FindByNameAsync(identifier);

        if (user is null)
        {
            user = await _userManager.FindByEmailAsync(identifier);
        }

        if (user is null)
        {
            throw new UnauthorizedException("Invalid email/username or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenAccessException("This account has been deactivated. Contact support for help.");
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (signInResult.IsLockedOut)
        {
            throw new ForbiddenAccessException("Account temporarily locked after repeated failed login attempts. Try again in 10 minutes.");
        }

        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedException("Invalid email/username or password.");
        }

        if (user.IsSuspended)
        {
            var reasonSuffix = string.IsNullOrWhiteSpace(user.SuspensionReason)
                ? string.Empty
                : $" Reason: {user.SuspensionReason}";
            throw new ForbiddenAccessException($"Your account is currently suspended.{reasonSuffix}");
        }

        var websiteSettings = await _dbContext.WebsiteSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (websiteSettings is { RequireEmailVerification: true } && !user.EmailConfirmed)
        {
            throw new ForbiddenAccessException("Please verify your email address before signing in.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        await _auditLogService.LogAsync(
            user.Id,
            "UserLoggedIn",
            "ApplicationUser",
            user.Id,
            "Successful login.",
            ipAddress,
            userAgent,
            cancellationToken);

        return await CreateSessionAsync(user, ipAddress, cancellationToken);
    }

    public async Task<AuthSessionResult> RefreshTokenAsync(
        string rawRefreshToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var tokenHash = _jwtTokenService.HashToken(rawRefreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (existingToken.IsRevoked)
        {
            // Token reuse detected: revoke every active refresh token belonging to this user.
            var activeTokens = await _dbContext.RefreshTokens
                .Where(r => r.UserId == existingToken.UserId && r.RevokedAt == null)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;
            foreach (var active in activeTokens)
            {
                active.RevokedAt = now;
                active.RevokedByIp = ipAddress;
            }
            await _dbContext.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedException("Session is no longer valid. Please sign in again.");
        }

        if (existingToken.IsExpired)
        {
            throw new UnauthorizedException("Session expired. Please sign in again.");
        }

        var user = existingToken.User;
        if (!user.IsActive)
        {
            throw new ForbiddenAccessException("This account has been deactivated.");
        }

        if (user.IsSuspended)
        {
            throw new ForbiddenAccessException("Your account is currently suspended.");
        }

        var newRawToken = _jwtTokenService.GenerateRefreshToken();
        var newHash = _jwtTokenService.HashToken(newRawToken);
        var refreshExpires = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);

        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.RevokedByIp = ipAddress;
        existingToken.ReplacedByTokenHash = newHash;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            ExpiresAt = refreshExpires,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, accessExpires) = _jwtTokenService.GenerateAccessToken(user, roles);

        return new AuthSessionResult
        {
            RefreshToken = newRawToken,
            RefreshTokenExpiresAtUtc = refreshExpires,
            Response = new AuthResponseDto
            {
                AccessToken = accessToken,
                ExpiresAtUtc = accessExpires,
                User = MapAuthUser(user, roles)
            }
        };
    }

    public async Task LogoutAsync(
        string? rawRefreshToken,
        int? userId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            var tokenHash = _jwtTokenService.HashToken(rawRefreshToken);
            var existingToken = await _dbContext.RefreshTokens
                .FirstOrDefaultAsync(r => r.TokenHash == tokenHash && r.RevokedAt == null, cancellationToken);

            if (existingToken is not null)
            {
                existingToken.RevokedAt = DateTime.UtcNow;
                existingToken.RevokedByIp = ipAddress;
                await _dbContext.SaveChangesAsync(cancellationToken);
                userId ??= existingToken.UserId;
            }
        }

        if (userId.HasValue)
        {
            await _auditLogService.LogAsync(
                userId.Value,
                "UserLoggedOut",
                "ApplicationUser",
                userId.Value,
                "User signed out.",
                ipAddress,
                userAgent,
                cancellationToken);
        }
    }

    public async Task<AuthUserDto> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account not found.");

        if (!user.IsActive)
        {
            throw new ForbiddenAccessException("Your account has been deactivated.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        return MapAuthUser(user, roles);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new BadRequestException("Invalid email verification request.");

        if (user.EmailConfirmed)
        {
            return;
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch
        {
            throw new BadRequestException("Invalid or malformed verification token.");
        }

        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
        if (!result.Succeeded)
        {
            throw new BadRequestException("Email verification failed or token has expired.");
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
    }

    public async Task ResendVerificationEmailAsync(
        ResendVerificationRequestDto request,
        string clientBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.EmailConfirmed)
        {
            return;
        }

        await SendVerificationLinkAsync(user, clientBaseUrl, cancellationToken);
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequestDto request,
        string clientBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            // Intentionally return success silently to prevent email enumeration.
            return;
        }

        var rawToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var resetUrl = $"{clientBaseUrl.TrimEnd('/')}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        await _emailService.SendPasswordResetAsync(user.Email!, user.FullName, resetUrl, cancellationToken);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new BadRequestException("Invalid password reset request.");

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch
        {
            throw new BadRequestException("Invalid or malformed reset token.");
        }

        var result = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await RevokeAllUserRefreshTokensAsync(user.Id, ipAddress, cancellationToken);
        await _auditLogService.LogAsync(user.Id, "PasswordReset", "ApplicationUser", user.Id,
            "Password was reset via reset token.", ipAddress, userAgent, cancellationToken);
    }

    public async Task<AuthSessionResult> ChangePasswordAsync(
        int userId,
        ChangePasswordRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        await RevokeAllUserRefreshTokensAsync(user.Id, ipAddress, cancellationToken);
        await _auditLogService.LogAsync(user.Id, "PasswordChanged", "ApplicationUser", user.Id,
            "User changed password.", ipAddress, userAgent, cancellationToken);

        return await CreateSessionAsync(user, ipAddress, cancellationToken);
    }

    private async Task SendVerificationLinkAsync(ApplicationUser user, string clientBaseUrl, CancellationToken cancellationToken)
    {
        var rawToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var verifyUrl = $"{clientBaseUrl.TrimEnd('/')}/verify-email?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        await _emailService.SendEmailVerificationAsync(user.Email!, user.FullName, verifyUrl, cancellationToken);
    }

    private async Task<AuthSessionResult> CreateSessionAsync(ApplicationUser user, string? ipAddress, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (accessToken, accessExpires) = _jwtTokenService.GenerateAccessToken(user, roles);

        var rawRefreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshHash = _jwtTokenService.HashToken(rawRefreshToken);
        var refreshExpires = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAt = refreshExpires,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthSessionResult
        {
            RefreshToken = rawRefreshToken,
            RefreshTokenExpiresAtUtc = refreshExpires,
            Response = new AuthResponseDto
            {
                AccessToken = accessToken,
                ExpiresAtUtc = accessExpires,
                User = MapAuthUser(user, roles)
            }
        };
    }

    private async Task RevokeAllUserRefreshTokensAsync(int userId, string? ipAddress, CancellationToken cancellationToken)
    {
        var activeTokens = await _dbContext.RefreshTokens
            .Where(r => r.UserId == userId && r.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
            token.RevokedByIp = ipAddress;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static AuthUserDto MapAuthUser(ApplicationUser user, IList<string> roles) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Username = user.UserName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        Bio = user.Bio,
        ProfilePictureUrl = user.ProfilePicturePath,
        EmailConfirmed = user.EmailConfirmed,
        IsSuspended = user.IsSuspended,
        Roles = roles.ToList(),
        CreatedAt = user.CreatedAt
    };
}
