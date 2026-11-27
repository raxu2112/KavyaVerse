using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class UserSetting
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string PreferredTheme { get; set; } = "Light";
    public string PreferredLanguage { get; set; } = "English";
    public PoemVisibility DefaultPoemVisibility { get; set; } = PoemVisibility.Public;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool NotifyOnAccessRequest { get; set; } = true;
    public bool NotifyOnComment { get; set; } = true;
    public bool NotifyOnFollow { get; set; } = true;
    public bool NotifyOnLike { get; set; } = true;
    public bool ShowReadingTime { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
