using KavyaVerse.Core.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Persistence;

public class KavyaVerseDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    public KavyaVerseDbContext(DbContextOptions<KavyaVerseDbContext> options) : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Poem> Poems => Set<Poem>();
    public DbSet<PoemTag> PoemTags => Set<PoemTag>();
    public DbSet<UploadedFile> UploadedFiles => Set<UploadedFile>();
    public DbSet<PoemAccessRequest> PoemAccessRequests => Set<PoemAccessRequest>();
    public DbSet<PoemAccessGrant> PoemAccessGrants => Set<PoemAccessGrant>();
    public DbSet<PoemView> PoemViews => Set<PoemView>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Follower> Followers => Set<Follower>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();
    public DbSet<WebsiteSetting> WebsiteSettings => Set<WebsiteSetting>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(KavyaVerseDbContext).Assembly);

        var isNpgsql = Database.IsNpgsql();

        builder.Entity<Poem>()
            .HasIndex(p => p.UnlistedToken)
            .IsUnique()
            .HasFilter(isNpgsql ? "\"UnlistedToken\" IS NOT NULL" : "[UnlistedToken] IS NOT NULL");

        builder.Entity<PoemAccessGrant>()
            .HasIndex(g => new { g.PoemId, g.GrantedToUserId })
            .IsUnique()
            .HasFilter(isNpgsql ? "\"IsActive\" = true" : "[IsActive] = 1");

        builder.Entity<PoemView>()
            .HasIndex(v => new { v.PoemId, v.UserId })
            .IsUnique()
            .HasFilter(isNpgsql ? "\"UserId\" IS NOT NULL" : "[UserId] IS NOT NULL");

        builder.Entity<PoemView>()
            .HasIndex(v => new { v.PoemId, v.ViewerHash })
            .IsUnique()
            .HasFilter(isNpgsql ? "\"ViewerHash\" IS NOT NULL" : "[ViewerHash] IS NOT NULL");

        builder.Entity<Follower>()
            .ToTable("Followers", t => t.HasCheckConstraint(
                "CK_Followers_NoSelfFollow",
                isNpgsql ? "\"FollowerId\" <> \"FollowingId\"" : "[FollowerId] <> [FollowingId]"));
    }
}
