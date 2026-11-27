using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.Users;

public class UserSettingsDto
{
    public string PreferredTheme { get; set; } = "Light";
    public string PreferredLanguage { get; set; } = "English";
    public PoemVisibility DefaultPoemVisibility { get; set; } = PoemVisibility.Public;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool NotifyOnAccessRequest { get; set; } = true;
    public bool NotifyOnComment { get; set; } = true;
    public bool NotifyOnFollow { get; set; } = true;
    public bool NotifyOnLike { get; set; } = true;
    public bool ShowReadingTime { get; set; } = true;
}

public class UserProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool IsActive { get; set; }
    public bool IsSuspended { get; set; }
    public string? SuspensionReason { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public int FollowersCount { get; set; }
    public int FollowingCount { get; set; }
    public int TotalPoemsCount { get; set; }
    public int PublishedPublicPoemsCount { get; set; }
    public UserSettingsDto Settings { get; set; } = new();
}

public class UpdateProfileRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public bool RemoveAvatar { get; set; }
}

public class UpdateUserSettingsRequestDto
{
    public string PreferredTheme { get; set; } = "Light";
    public string PreferredLanguage { get; set; } = "English";
    public PoemVisibility DefaultPoemVisibility { get; set; } = PoemVisibility.Public;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool NotifyOnAccessRequest { get; set; } = true;
    public bool NotifyOnComment { get; set; } = true;
    public bool NotifyOnFollow { get; set; } = true;
    public bool NotifyOnLike { get; set; } = true;
    public bool ShowReadingTime { get; set; } = true;
}

public class PublicWriterProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public DateTime JoinedAt { get; set; }
    public int TotalPublicPoems { get; set; }
    public int FollowersCount { get; set; }
    public int FollowingCount { get; set; }
    public bool IsFollowedByCurrentUser { get; set; }
}
