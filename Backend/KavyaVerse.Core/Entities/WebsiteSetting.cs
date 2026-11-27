namespace KavyaVerse.Core.Entities;

public class WebsiteSetting
{
    public int Id { get; set; }
    public string SiteName { get; set; } = "KavyaVerse";
    public string Tagline { get; set; } = "Every Word Has a Story. Every Story Deserves to Be Heard.";
    public bool AllowRegistrations { get; set; } = true;
    public bool RequireEmailVerification { get; set; } = false;
    public int MaxUploadSizeMb { get; set; } = 10;
    public bool MaintenanceMode { get; set; }
    public string ContactEmail { get; set; } = "support@kavyaverse.local";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int? UpdatedById { get; set; }
    public ApplicationUser? UpdatedBy { get; set; }
}
