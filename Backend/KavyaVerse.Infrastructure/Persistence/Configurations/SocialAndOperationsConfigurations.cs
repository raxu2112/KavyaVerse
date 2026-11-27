using KavyaVerse.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KavyaVerse.Infrastructure.Persistence.Configurations;

public class LikeConfiguration : IEntityTypeConfiguration<Like>
{
    public void Configure(EntityTypeBuilder<Like> builder)
    {
        builder.ToTable("Likes");
        builder.HasIndex(l => new { l.PoemId, l.UserId }).IsUnique();

        builder.HasOne(l => l.Poem)
            .WithMany(p => p.Likes)
            .HasForeignKey(l => l.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.User)
            .WithMany(u => u.Likes)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BookmarkConfiguration : IEntityTypeConfiguration<Bookmark>
{
    public void Configure(EntityTypeBuilder<Bookmark> builder)
    {
        builder.ToTable("Bookmarks");
        builder.HasIndex(b => new { b.PoemId, b.UserId }).IsUnique();

        builder.HasOne(b => b.Poem)
            .WithMany(p => p.Bookmarks)
            .HasForeignKey(b => b.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.User)
            .WithMany(u => u.Bookmarks)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");
        builder.Property(c => c.Content).IsRequired().HasMaxLength(2000);
        builder.HasIndex(c => new { c.PoemId, c.IsDeleted, c.CreatedAt });

        builder.HasOne(c => c.Poem)
            .WithMany(p => p.Comments)
            .HasForeignKey(c => c.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.User)
            .WithMany(u => u.Comments)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ParentComment)
            .WithMany(c => c.Replies)
            .HasForeignKey(c => c.ParentCommentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class FollowerConfiguration : IEntityTypeConfiguration<Follower>
{
    public void Configure(EntityTypeBuilder<Follower> builder)
    {
        builder.ToTable("Followers");

        builder.HasIndex(f => new { f.FollowerId, f.FollowingId }).IsUnique();

        builder.HasOne(f => f.FollowerUser)
            .WithMany(u => u.Following)
            .HasForeignKey(f => f.FollowerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.FollowingUser)
            .WithMany(u => u.Followers)
            .HasForeignKey(f => f.FollowingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.Property(n => n.Title).IsRequired().HasMaxLength(160);
        builder.Property(n => n.Message).IsRequired().HasMaxLength(500);
        builder.Property(n => n.ReferenceType).HasMaxLength(60);
        builder.Property(n => n.ActionUrl).HasMaxLength(300);

        builder.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAt });

        builder.HasOne(n => n.RecipientUser)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.ActorUser)
            .WithMany()
            .HasForeignKey(n => n.ActorUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");
        builder.Property(r => r.Reason).IsRequired().HasMaxLength(160);
        builder.Property(r => r.Details).HasMaxLength(1500);
        builder.Property(r => r.ResolutionNote).HasMaxLength(1000);

        builder.HasIndex(r => new { r.Status, r.CreatedAt });

        builder.HasOne(r => r.Reporter)
            .WithMany()
            .HasForeignKey(r => r.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.TargetPoem)
            .WithMany(p => p.Reports)
            .HasForeignKey(r => r.TargetPoemId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(r => r.TargetComment)
            .WithMany()
            .HasForeignKey(r => r.TargetCommentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(r => r.TargetUser)
            .WithMany()
            .HasForeignKey(r => r.TargetUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(r => r.ReviewedBy)
            .WithMany()
            .HasForeignKey(r => r.ReviewedById)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class OperationalConfigurations :
    IEntityTypeConfiguration<ActivityLog>,
    IEntityTypeConfiguration<UserSetting>,
    IEntityTypeConfiguration<WebsiteSetting>,
    IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.ToTable("ActivityLogs");
        builder.Property(a => a.Action).IsRequired().HasMaxLength(100);
        builder.Property(a => a.EntityType).IsRequired().HasMaxLength(80);
        builder.Property(a => a.Details).HasMaxLength(2000);
        builder.Property(a => a.IpAddress).HasMaxLength(64);
        builder.Property(a => a.UserAgent).HasMaxLength(300);

        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.UserId, a.CreatedAt });

        builder.HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<UserSetting> builder)
    {
        builder.ToTable("UserSettings");
        builder.Property(s => s.PreferredTheme).IsRequired().HasMaxLength(20);
        builder.Property(s => s.PreferredLanguage).IsRequired().HasMaxLength(40);

        builder.HasIndex(s => s.UserId).IsUnique();

        builder.HasOne(s => s.User)
            .WithOne(u => u.Setting)
            .HasForeignKey<UserSetting>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<WebsiteSetting> builder)
    {
        builder.ToTable("WebsiteSettings");
        builder.Property(w => w.SiteName).IsRequired().HasMaxLength(100);
        builder.Property(w => w.Tagline).IsRequired().HasMaxLength(250);
        builder.Property(w => w.ContactEmail).IsRequired().HasMaxLength(160);

        builder.HasOne(w => w.UpdatedBy)
            .WithMany()
            .HasForeignKey(w => w.UpdatedById)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("ContactMessages");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(120);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(160);
        builder.Property(c => c.Subject).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Message).IsRequired().HasMaxLength(3000);
    }
}
