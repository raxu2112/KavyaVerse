namespace KavyaVerse.Core.Enums;

/// <summary>
/// Categories of in-app notifications delivered to users.
/// </summary>
public enum NotificationType
{
    AccessRequestReceived = 1,
    AccessRequestApproved = 2,
    AccessRequestRejected = 3,
    AccessRevoked = 4,
    PoemLiked = 5,
    PoemCommented = 6,
    NewFollower = 7,
    ContentModerated = 8,
    SystemAnnouncement = 9
}
