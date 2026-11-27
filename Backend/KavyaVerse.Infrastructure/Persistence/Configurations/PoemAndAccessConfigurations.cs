using KavyaVerse.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KavyaVerse.Infrastructure.Persistence.Configurations;

public class PoemConfiguration : IEntityTypeConfiguration<Poem>
{
    public void Configure(EntityTypeBuilder<Poem> builder)
    {
        builder.ToTable("Poems");
        builder.Property(p => p.Title).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Slug).IsRequired().HasMaxLength(240);
        builder.Property(p => p.ShortDescription).HasMaxLength(500);
        builder.Property(p => p.Content).IsRequired();
        builder.Property(p => p.Language).IsRequired().HasMaxLength(40);
        builder.Property(p => p.CoverImagePath).HasMaxLength(300);
        builder.Property(p => p.UnlistedToken).HasMaxLength(64);

        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => p.UnlistedToken).IsUnique();

        builder.HasIndex(p => new { p.PublicationStatus, p.Visibility, p.IsDeleted, p.PublishedAt });
        builder.HasIndex(p => new { p.AuthorId, p.PublicationStatus, p.IsDeleted });
        builder.HasIndex(p => new { p.CategoryId, p.Language });

        builder.HasOne(p => p.Author)
            .WithMany(u => u.Poems)
            .HasForeignKey(p => p.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Poems)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PoemTagConfiguration : IEntityTypeConfiguration<PoemTag>
{
    public void Configure(EntityTypeBuilder<PoemTag> builder)
    {
        builder.ToTable("PoemTags");
        builder.HasKey(pt => new { pt.PoemId, pt.TagId });

        builder.HasOne(pt => pt.Poem)
            .WithMany(p => p.PoemTags)
            .HasForeignKey(pt => pt.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pt => pt.Tag)
            .WithMany(t => t.PoemTags)
            .HasForeignKey(pt => pt.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UploadedFileConfiguration : IEntityTypeConfiguration<UploadedFile>
{
    public void Configure(EntityTypeBuilder<UploadedFile> builder)
    {
        builder.ToTable("UploadedFiles");
        builder.Property(f => f.OriginalFileName).IsRequired().HasMaxLength(260);
        builder.Property(f => f.StoredFileName).IsRequired().HasMaxLength(120);
        builder.Property(f => f.RelativeStoragePath).IsRequired().HasMaxLength(400);
        builder.Property(f => f.ContentType).IsRequired().HasMaxLength(120);
        builder.Property(f => f.FileExtension).IsRequired().HasMaxLength(20);

        builder.HasIndex(f => f.StoredFileName).IsUnique();
        builder.HasIndex(f => new { f.UploaderId, f.IsDeleted });

        builder.HasOne(f => f.Uploader)
            .WithMany(u => u.UploadedFiles)
            .HasForeignKey(f => f.UploaderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Poem)
            .WithMany(p => p.UploadedFiles)
            .HasForeignKey(f => f.PoemId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class PoemAccessRequestConfiguration : IEntityTypeConfiguration<PoemAccessRequest>
{
    public void Configure(EntityTypeBuilder<PoemAccessRequest> builder)
    {
        builder.ToTable("PoemAccessRequests");
        builder.Property(r => r.Message).HasMaxLength(500);
        builder.Property(r => r.DecisionNote).HasMaxLength(500);

        builder.HasIndex(r => new { r.PoemId, r.RequesterId, r.Status });

        builder.HasOne(r => r.Poem)
            .WithMany(p => p.AccessRequests)
            .HasForeignKey(r => r.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Requester)
            .WithMany(u => u.AccessRequestsSent)
            .HasForeignKey(r => r.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.RespondedBy)
            .WithMany()
            .HasForeignKey(r => r.RespondedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PoemAccessGrantConfiguration : IEntityTypeConfiguration<PoemAccessGrant>
{
    public void Configure(EntityTypeBuilder<PoemAccessGrant> builder)
    {
        builder.ToTable("PoemAccessGrants");

        builder.HasIndex(g => new { g.PoemId, g.GrantedToUserId }).IsUnique();

        builder.HasOne(g => g.Poem)
            .WithMany(p => p.AccessGrants)
            .HasForeignKey(g => g.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(g => g.GrantedToUser)
            .WithMany(u => u.AccessGrantsReceived)
            .HasForeignKey(g => g.GrantedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.GrantedByUser)
            .WithMany()
            .HasForeignKey(g => g.GrantedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.RevokedBy)
            .WithMany()
            .HasForeignKey(g => g.RevokedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.AccessRequest)
            .WithOne(r => r.AccessGrant)
            .HasForeignKey<PoemAccessGrant>(g => g.AccessRequestId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class PoemViewConfiguration : IEntityTypeConfiguration<PoemView>
{
    public void Configure(EntityTypeBuilder<PoemView> builder)
    {
        builder.ToTable("PoemViews");
        builder.Property(v => v.ViewerHash).HasMaxLength(64);

        builder.HasOne(v => v.Poem)
            .WithMany(p => p.PoemViews)
            .HasForeignKey(v => v.PoemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.User)
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
