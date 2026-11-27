using KavyaVerse.Application.DTOs.Users;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Services;

public class UserProfileService : IUserProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IAvatarStorageService _avatarStorageService;
    private readonly IAuditLogService _auditLogService;

    public UserProfileService(
        UserManager<ApplicationUser> userManager,
        KavyaVerseDbContext dbContext,
        IAvatarStorageService avatarStorageService,
        IAuditLogService auditLogService)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _avatarStorageService = avatarStorageService;
        _auditLogService = auditLogService;
    }

    public async Task<UserProfileDto> GetOwnProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.Setting)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var followersCount = await _dbContext.Followers.CountAsync(f => f.FollowingId == userId, cancellationToken);
        var followingCount = await _dbContext.Followers.CountAsync(f => f.FollowerId == userId, cancellationToken);
        var totalPoemsCount = await _dbContext.Poems.CountAsync(p => p.AuthorId == userId && !p.IsDeleted, cancellationToken);
        var publishedPublicCount = await _dbContext.Poems.CountAsync(
            p => p.AuthorId == userId && !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published && p.Visibility == PoemVisibility.Public,
            cancellationToken);

        var settings = user.Setting ?? new UserSetting { UserId = user.Id };

        return new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Bio = user.Bio,
            ProfilePictureUrl = user.ProfilePicturePath,
            EmailConfirmed = user.EmailConfirmed,
            IsActive = user.IsActive,
            IsSuspended = user.IsSuspended,
            SuspensionReason = user.SuspensionReason,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            FollowersCount = followersCount,
            FollowingCount = followingCount,
            TotalPoemsCount = totalPoemsCount,
            PublishedPublicPoemsCount = publishedPublicCount,
            Settings = new UserSettingsDto
            {
                PreferredTheme = settings.PreferredTheme,
                PreferredLanguage = settings.PreferredLanguage,
                DefaultPoemVisibility = settings.DefaultPoemVisibility,
                EmailNotificationsEnabled = settings.EmailNotificationsEnabled,
                NotifyOnAccessRequest = settings.NotifyOnAccessRequest,
                NotifyOnComment = settings.NotifyOnComment,
                NotifyOnFollow = settings.NotifyOnFollow,
                NotifyOnLike = settings.NotifyOnLike,
                ShowReadingTime = settings.ShowReadingTime
            }
        };
    }

    public async Task<UserProfileDto> UpdateOwnProfileAsync(
        int userId,
        UpdateProfileRequestDto request,
        FileUploadInput? newAvatar,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account not found.");

        var oldAvatar = user.ProfilePicturePath;
        if (newAvatar is not null)
        {
            user.ProfilePicturePath = await _avatarStorageService.SaveAvatarAsync(newAvatar, cancellationToken);
        }
        else if (request.RemoveAvatar)
        {
            user.ProfilePicturePath = null;
        }

        user.FullName = request.FullName.Trim();
        user.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        if ((newAvatar is not null || request.RemoveAvatar) && !string.IsNullOrWhiteSpace(oldAvatar))
        {
            await _avatarStorageService.DeleteAvatarIfExistsAsync(oldAvatar, cancellationToken);
        }

        await _auditLogService.LogAsync(
            userId,
            "ProfileUpdated",
            "ApplicationUser",
            userId,
            "User updated profile details.",
            ipAddress,
            userAgent,
            cancellationToken);

        return await GetOwnProfileAsync(userId, cancellationToken);
    }

    public async Task<UserSettingsDto> UpdateSettingsAsync(
        int userId,
        UpdateUserSettingsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var setting = await _dbContext.UserSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (setting is null)
        {
            setting = new UserSetting { UserId = userId };
            _dbContext.UserSettings.Add(setting);
        }

        setting.PreferredTheme = request.PreferredTheme;
        setting.PreferredLanguage = request.PreferredLanguage;
        setting.DefaultPoemVisibility = request.DefaultPoemVisibility;
        setting.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
        setting.NotifyOnAccessRequest = request.NotifyOnAccessRequest;
        setting.NotifyOnComment = request.NotifyOnComment;
        setting.NotifyOnFollow = request.NotifyOnFollow;
        setting.NotifyOnLike = request.NotifyOnLike;
        setting.ShowReadingTime = request.ShowReadingTime;
        setting.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UserSettingsDto
        {
            PreferredTheme = setting.PreferredTheme,
            PreferredLanguage = setting.PreferredLanguage,
            DefaultPoemVisibility = setting.DefaultPoemVisibility,
            EmailNotificationsEnabled = setting.EmailNotificationsEnabled,
            NotifyOnAccessRequest = setting.NotifyOnAccessRequest,
            NotifyOnComment = setting.NotifyOnComment,
            NotifyOnFollow = setting.NotifyOnFollow,
            NotifyOnLike = setting.NotifyOnLike,
            ShowReadingTime = setting.ShowReadingTime
        };
    }

    public async Task<PublicWriterProfileDto> GetPublicProfileByUsernameAsync(
        string username,
        int? currentUserId,
        CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToUpperInvariant();
        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NormalizedUserName == normalized && u.IsActive, cancellationToken)
            ?? throw new NotFoundException($"Writer '{username}' not found.");

        var totalPublicPoems = await _dbContext.Poems.CountAsync(
            p => p.AuthorId == user.Id && !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published && p.Visibility == PoemVisibility.Public,
            cancellationToken);

        var followersCount = await _dbContext.Followers.CountAsync(f => f.FollowingId == user.Id, cancellationToken);
        var followingCount = await _dbContext.Followers.CountAsync(f => f.FollowerId == user.Id, cancellationToken);
        var isFollowing = currentUserId.HasValue && await _dbContext.Followers.AnyAsync(
            f => f.FollowerId == currentUserId.Value && f.FollowingId == user.Id,
            cancellationToken);

        return new PublicWriterProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.UserName ?? string.Empty,
            Bio = user.Bio,
            ProfilePictureUrl = user.ProfilePicturePath,
            JoinedAt = user.CreatedAt,
            TotalPublicPoems = totalPublicPoems,
            FollowersCount = followersCount,
            FollowingCount = followingCount,
            IsFollowedByCurrentUser = isFollowing
        };
    }
}
