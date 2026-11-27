using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Auth;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string RefreshCookieName = "kavyaverse_rt";

    private readonly IAuthService _authService;
    private readonly IConfiguration _configuration;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly IValidator<ResetPasswordRequestDto> _resetPasswordValidator;
    private readonly IValidator<ChangePasswordRequestDto> _changePasswordValidator;

    public AuthController(
        IAuthService authService,
        IConfiguration configuration,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator,
        IValidator<ChangePasswordRequestDto> changePasswordValidator)
    {
        _authService = authService;
        _configuration = configuration;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _resetPasswordValidator = resetPasswordValidator;
        _changePasswordValidator = changePasswordValidator;
    }

    public class RegisterFormModel
    {
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public IFormFile? ProfilePicture { get; set; }
    }

    [HttpPost("register")]
    [EnableRateLimiting("AuthPolicy")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Register([FromForm] RegisterFormModel form, CancellationToken cancellationToken)
    {
        var dto = new RegisterRequestDto
        {
            FullName = form.FullName,
            Username = form.Username,
            Email = form.Email,
            Password = form.Password,
            ConfirmPassword = form.ConfirmPassword,
            Bio = form.Bio
        };

        await _registerValidator.ValidateAndThrowAsync(dto, cancellationToken);

        await using var avatarStream = form.ProfilePicture is not null && form.ProfilePicture.Length > 0
            ? form.ProfilePicture.OpenReadStream()
            : null;

        var avatarInput = avatarStream is not null && form.ProfilePicture is not null
            ? new FileUploadInput(avatarStream, form.ProfilePicture.FileName, form.ProfilePicture.ContentType, form.ProfilePicture.Length)
            : null;

        var result = await _authService.RegisterAsync(
            dto,
            avatarInput,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            GetClientBaseUrl(),
            cancellationToken);

        if (!string.IsNullOrEmpty(result.RefreshToken))
        {
            SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<AuthResponseDto>.Ok(result.Response, "Account registered successfully."));
        }

        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<AuthResponseDto>.Ok(result.Response, "Registration successful. Please verify your email before logging in."));
    }

    [HttpPost("login")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        await _loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _authService.LoginAsync(
            request,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
        return Ok(ApiResponse<AuthResponseDto>.Ok(result.Response, "Login successful."));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var rawToken = Request.Cookies[RefreshCookieName] ?? string.Empty;
        var result = await _authService.RefreshTokenAsync(
            rawToken,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
        return Ok(ApiResponse<AuthResponseDto>.Ok(result.Response, "Token refreshed."));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var rawToken = Request.Cookies[RefreshCookieName];
        var userId = User.TryGetUserId();

        await _authService.LogoutAsync(
            rawToken,
            userId,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/api/auth"
        });

        return Ok(ApiResponse<object?>.Ok(null, "Logged out successfully."));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var user = await _authService.GetCurrentUserAsync(userId, cancellationToken);
        return Ok(ApiResponse<AuthUserDto>.Ok(user));
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequestDto request, CancellationToken cancellationToken)
    {
        await _authService.VerifyEmailAsync(request, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Email verified successfully."));
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequestDto request, CancellationToken cancellationToken)
    {
        await _authService.ResendVerificationEmailAsync(request, GetClientBaseUrl(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "If an unverified account exists for that email, a new verification link has been sent."));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, GetClientBaseUrl(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "If an account with that email exists, a password reset link has been sent."));
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _resetPasswordValidator.ValidateAndThrowAsync(request, cancellationToken);
        await _authService.ResetPasswordAsync(
            request,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, "Password has been reset successfully. You can now log in."));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _changePasswordValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.GetRequiredUserId();

        var result = await _authService.ChangePasswordAsync(
            userId,
            request,
            GetClientIp(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);
        return Ok(ApiResponse<AuthResponseDto>.Ok(result.Response, "Password changed successfully."));
    }

    private void SetRefreshTokenCookie(string rawToken, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(RefreshCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/api/auth",
            Expires = expiresAtUtc
        });
    }

    private string? GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string GetClientBaseUrl()
    {
        var origins = _configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>();
        return origins is { Length: > 0 } ? origins[0] : "http://localhost:5173";
    }
}
