namespace KavyaVerse.Core.Enums;

/// <summary>
/// State of a reader's request to access a private poem.
/// </summary>
public enum AccessRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Revoked = 4
}
