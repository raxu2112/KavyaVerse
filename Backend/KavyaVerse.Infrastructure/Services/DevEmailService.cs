using System.Text.Json;
using KavyaVerse.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KavyaVerse.Infrastructure.Services;

/// <summary>
/// Development email dispatcher that logs outbound links and records a local preview log
/// under Storage/dev-emails.log without exposing tokens in API responses.
/// </summary>
public class DevEmailService : IEmailService
{
    private readonly ILogger<DevEmailService> _logger;
    private readonly string _devEmailLogPath;
    private readonly bool _isDevelopment;
    private static readonly SemaphoreSlim FileLock = new(1, 1);

    public DevEmailService(ILogger<DevEmailService> logger, IConfiguration configuration, IHostEnvironment environment)
    {
        _logger = logger;
        _isDevelopment = environment.IsDevelopment();

        if (_isDevelopment)
        {
            var configuredRoot = (configuration["StorageSettings:UploadRootPath"] ?? Path.Combine("..", "..", "Storage", "Uploads"))
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);
            var storageRoot = Directory.GetParent(Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredRoot)))?.FullName
                ?? environment.ContentRootPath;
            Directory.CreateDirectory(storageRoot);
            _devEmailLogPath = Path.Combine(storageRoot, "dev-emails.log");
        }
        else
        {
            _devEmailLogPath = string.Empty;
        }
    }

    public Task SendEmailVerificationAsync(string toEmail, string fullName, string verificationUrl, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[DEV EMAIL] Verification link for {Email}: {Url}", toEmail, verificationUrl);
        return WritePreviewAsync("EmailVerification", toEmail, $"Verify your KavyaVerse email ({fullName})", verificationUrl, cancellationToken);
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, string resetUrl, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[DEV EMAIL] Password reset link for {Email}: {Url}", toEmail, resetUrl);
        return WritePreviewAsync("PasswordReset", toEmail, $"Reset your KavyaVerse password ({fullName})", resetUrl, cancellationToken);
    }

    public Task SendNotificationEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[DEV EMAIL] Notification to {Email} | {Subject}", toEmail, subject);
        return WritePreviewAsync("Notification", toEmail, subject, body, cancellationToken);
    }

    private async Task WritePreviewAsync(string kind, string toEmail, string subject, string body, CancellationToken cancellationToken)
    {
        if (!_isDevelopment)
        {
            return;
        }

        var line = JsonSerializer.Serialize(new
        {
            timestampUtc = DateTime.UtcNow,
            kind,
            toEmail,
            subject,
            body
        });

        await FileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(_devEmailLogPath, line + Environment.NewLine, cancellationToken);
        }
        finally
        {
            FileLock.Release();
        }
    }
}
