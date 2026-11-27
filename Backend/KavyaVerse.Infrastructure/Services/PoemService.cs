using System.Security.Cryptography;
using System.Text;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using KavyaVerse.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Services;

public class PoemService : IPoemService
{
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly IAppFileStorage _storage;

    public PoemService(
        KavyaVerseDbContext dbContext,
        IAuditLogService auditLogService,
        IAppFileStorage storage)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _storage = storage;
    }

    public async Task<PagedResult<PoemSummaryDto>> GetPublicPoemsAsync(
        PoemSearchQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = PublicPublishedQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(p =>
                p.Title.ToLower().Contains(term) ||
                (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(term)) ||
                p.Content.ToLower().Contains(term) ||
                p.Author.FullName.ToLower().Contains(term) ||
                (p.Author.UserName != null && p.Author.UserName.ToLower().Contains(term)) ||
                p.PoemTags.Any(pt => pt.Tag.Name.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            var normalizedAuthor = query.Author.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(p => p.Author.NormalizedUserName == normalizedAuthor);
        }

        if (query.CategoryId.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
        {
            var catSlug = query.CategorySlug.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(p => p.Category.Slug == catSlug);
        }

        if (query.ContentType.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.ContentType == query.ContentType.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Language))
        {
            var lang = query.Language.Trim();
            baseQuery = baseQuery.Where(p => p.Language == lang);
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var tagFilter = query.Tag.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(p => p.PoemTags.Any(pt => pt.Tag.Slug == tagFilter || pt.Tag.Name.ToLower() == tagFilter));
        }

        baseQuery = query.SortBy?.ToLowerInvariant() switch
        {
            "popular" => baseQuery.OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.LikeCount),
            "mostliked" => baseQuery.OrderByDescending(p => p.LikeCount).ThenByDescending(p => p.PublishedAt),
            "trending" => baseQuery.OrderByDescending(p => p.ViewCount + (p.LikeCount * 3) + (p.CommentCount * 2))
                                   .ThenByDescending(p => p.PublishedAt),
            "oldest" => baseQuery.OrderBy(p => p.PublishedAt ?? p.CreatedAt),
            _ => baseQuery.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
        };

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await MaterializeSummaryPageAsync(baseQuery, (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);

        return new PagedResult<PoemSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<HomeFeedDto> GetHomeFeedAsync(CancellationToken cancellationToken = default)
    {
        var baseQuery = PublicPublishedQuery();

        var featured = await MaterializeSummaryPageAsync(
            baseQuery.Where(p => p.IsFeatured).OrderByDescending(p => p.PublishedAt ?? p.CreatedAt),
            0, 4, cancellationToken);

        if (featured.Count == 0)
        {
            featured = await MaterializeSummaryPageAsync(
                baseQuery.OrderByDescending(p => p.LikeCount).ThenByDescending(p => p.ViewCount),
                0, 4, cancellationToken);
        }

        var recent = await MaterializeSummaryPageAsync(
            baseQuery.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt),
            0, 6, cancellationToken);

        var trending = await MaterializeSummaryPageAsync(
            baseQuery.OrderByDescending(p => p.ViewCount + (p.LikeCount * 3) + (p.CommentCount * 2))
                .ThenByDescending(p => p.PublishedAt ?? p.CreatedAt),
            0, 6, cancellationToken);

        var latestThoughts = await MaterializeSummaryPageAsync(
            baseQuery.Where(p => p.ContentType == ContentType.Thoughts || p.ContentType == ContentType.Quotes)
                .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt),
            0, 6, cancellationToken);

        var categories = await GetCategoriesAsync(cancellationToken);
        var writersPage = await GetPublicWritersAsync(null, new PaginationQuery { Page = 1, PageSize = 6 }, cancellationToken);

        return new HomeFeedDto
        {
            FeaturedPoems = featured,
            RecentPoems = recent,
            TrendingPoems = trending,
            LatestThoughts = latestThoughts,
            PopularWriters = writersPage.Items,
            Categories = categories
        };
    }

    public async Task<PoemDetailDto> GetPoemByIdAsync(
        int id,
        int? currentUserId,
        string? unlistedToken,
        string? viewerHash = null,
        CancellationToken cancellationToken = default)
    {
        var poem = await LoadPoemWithDetailsAsync(p => p.Id == id && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        return await EnforceReadAccessAndBuildDetailAsync(poem, currentUserId, unlistedToken, viewerHash, cancellationToken);
    }

    public async Task<PoemDetailDto> GetPoemBySlugAsync(
        string slug,
        int? currentUserId,
        string? unlistedToken,
        string? viewerHash = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var poem = await LoadPoemWithDetailsAsync(p => p.Slug == normalizedSlug && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        return await EnforceReadAccessAndBuildDetailAsync(poem, currentUserId, unlistedToken, viewerHash, cancellationToken);
    }

    public async Task<PagedResult<PoemSummaryDto>> GetWriterPublicPoemsAsync(
        string username,
        PaginationQuery query,
        string? filterType = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = username.Trim().ToUpperInvariant();
        var baseQuery = PublicPublishedQuery()
            .Where(p => p.Author.NormalizedUserName == normalized);

        if (string.Equals(filterType, "thoughts", StringComparison.OrdinalIgnoreCase))
        {
            baseQuery = baseQuery.Where(p => p.ContentType == ContentType.Thoughts || p.ContentType == ContentType.Quotes);
        }
        else if (string.Equals(filterType, "popular", StringComparison.OrdinalIgnoreCase))
        {
            baseQuery = baseQuery.OrderByDescending(p => p.ViewCount + (p.LikeCount * 3));
        }

        if (!string.Equals(filterType, "popular", StringComparison.OrdinalIgnoreCase))
        {
            baseQuery = baseQuery.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await MaterializeSummaryPageAsync(baseQuery, (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);

        return new PagedResult<PoemSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PagedResult<PoemSummaryDto>> GetMyPoemsAsync(
        int authorId,
        WriterPoemsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Poems
            .AsNoTracking()
            .Where(p => p.AuthorId == authorId && !p.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(p =>
                p.Title.ToLower().Contains(term) ||
                (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(term)));
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.PublicationStatus == query.Status.Value);
        }

        if (query.Visibility.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.Visibility == query.Visibility.Value);
        }

        if (query.ContentType.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.ContentType == query.ContentType.Value);
        }

        baseQuery = baseQuery.OrderByDescending(p => p.UpdatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await MaterializeSummaryPageAsync(baseQuery, (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);

        return new PagedResult<PoemSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<WriterDashboardDto> GetWriterDashboardAsync(int authorId, CancellationToken cancellationToken = default)
    {
        var authorPoems = _dbContext.Poems.AsNoTracking().Where(p => p.AuthorId == authorId && !p.IsDeleted);

        var totalPoems = await authorPoems.CountAsync(cancellationToken);
        var publishedPoems = await authorPoems.CountAsync(p => p.PublicationStatus == PublicationStatus.Published, cancellationToken);
        var privatePoems = await authorPoems.CountAsync(p => p.Visibility == PoemVisibility.Private, cancellationToken);
        var draftPoems = await authorPoems.CountAsync(p => p.PublicationStatus == PublicationStatus.Draft, cancellationToken);
        var totalViews = await authorPoems.SumAsync(p => (long?)p.ViewCount, cancellationToken) ?? 0;
        var totalLikes = await authorPoems.SumAsync(p => (int?)p.LikeCount, cancellationToken) ?? 0;

        var pendingAccessRequests = await _dbContext.PoemAccessRequests
            .AsNoTracking()
            .CountAsync(r => r.Poem.AuthorId == authorId && !r.Poem.IsDeleted && r.Status == AccessRequestStatus.Pending, cancellationToken);

        var recentPoems = await MaterializeSummaryPageAsync(
            authorPoems.OrderByDescending(p => p.UpdatedAt),
            0, 5, cancellationToken);

        var recentActivity = await _dbContext.ActivityLogs
            .AsNoTracking()
            .Where(a => a.UserId == authorId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(8)
            .Select(a => new WriterActivityItemDto
            {
                Id = a.Id,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new WriterDashboardDto
        {
            TotalPoems = totalPoems,
            PublishedPoems = publishedPoems,
            PrivatePoems = privatePoems,
            DraftPoems = draftPoems,
            TotalViews = totalViews,
            TotalLikes = totalLikes,
            PendingAccessRequests = pendingAccessRequests,
            RecentPoems = recentPoems,
            RecentActivity = recentActivity
        };
    }

    public async Task<PoemDetailDto> CreatePoemAsync(
        int authorId,
        CreatePoemRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var categoryExists = await _dbContext.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken);
        if (!categoryExists)
        {
            throw new BadRequestException("Selected category does not exist or is inactive.");
        }

        var now = DateTime.UtcNow;
        var uniqueSlug = await GenerateUniqueSlugAsync(request.Title, excludePoemId: null, cancellationToken);

        var poem = new Poem
        {
            Title = request.Title.Trim(),
            Slug = uniqueSlug,
            ShortDescription = string.IsNullOrWhiteSpace(request.ShortDescription) ? null : request.ShortDescription.Trim(),
            Content = request.Content.TrimEnd(),
            ContentType = request.ContentType,
            Language = request.Language.Trim(),
            CategoryId = request.CategoryId,
            AuthorId = authorId,
            Visibility = request.Visibility,
            PublicationStatus = request.PublishImmediately ? PublicationStatus.Published : PublicationStatus.Draft,
            UnlistedToken = request.Visibility == PoemVisibility.Unlisted ? GenerateUnlistedToken() : null,
            AllowComments = request.AllowComments,
            PublishedAt = request.PublishImmediately ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Poems.Add(poem);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await SyncTagsAsync(poem, request.Tags, cancellationToken);

        await _auditLogService.LogAsync(
            authorId,
            request.PublishImmediately ? "PoemPublished" : "PoemDraftCreated",
            "Poem",
            poem.Id,
            $"Created '{poem.Title}' ({poem.Visibility}, {poem.PublicationStatus}).",
            ipAddress,
            userAgent,
            cancellationToken);

        var loaded = await LoadPoemWithDetailsAsync(p => p.Id == poem.Id, cancellationToken)
            ?? throw new NotFoundException("Created poem could not be reloaded.");
        return await BuildDetailDtoAsync(loaded, authorId, isAuthor: true, includeUnlistedToken: true, cancellationToken);
    }

    public async Task<PoemDetailDto> UpdatePoemAsync(
        int poemId,
        int authorId,
        UpdatePoemRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var poem = await GetOwnedPoemOrThrowAsync(poemId, authorId, cancellationToken);

        var categoryExists = await _dbContext.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken);
        if (!categoryExists)
        {
            throw new BadRequestException("Selected category does not exist or is inactive.");
        }

        if (!string.Equals(poem.Title, request.Title.Trim(), StringComparison.Ordinal))
        {
            poem.Slug = await GenerateUniqueSlugAsync(request.Title, poem.Id, cancellationToken);
        }

        poem.Title = request.Title.Trim();
        poem.ShortDescription = string.IsNullOrWhiteSpace(request.ShortDescription) ? null : request.ShortDescription.Trim();
        poem.Content = request.Content.TrimEnd();
        poem.ContentType = request.ContentType;
        poem.Language = request.Language.Trim();
        poem.CategoryId = request.CategoryId;
        poem.Visibility = request.Visibility;
        poem.AllowComments = request.AllowComments;
        poem.UpdatedAt = DateTime.UtcNow;

        if (poem.Visibility == PoemVisibility.Unlisted && string.IsNullOrEmpty(poem.UnlistedToken))
        {
            poem.UnlistedToken = GenerateUnlistedToken();
        }
        else if (poem.Visibility != PoemVisibility.Unlisted)
        {
            poem.UnlistedToken = null;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await SyncTagsAsync(poem, request.Tags, cancellationToken);

        await _auditLogService.LogAsync(
            authorId,
            "PoemUpdated",
            "Poem",
            poem.Id,
            $"Updated '{poem.Title}'.",
            ipAddress,
            userAgent,
            cancellationToken);

        var loaded = await LoadPoemWithDetailsAsync(p => p.Id == poem.Id, cancellationToken)!;
        return await BuildDetailDtoAsync(loaded!, authorId, isAuthor: true, includeUnlistedToken: true, cancellationToken);
    }

    public async Task<PoemDetailDto> UpdateVisibilityAsync(
        int poemId,
        int authorId,
        UpdateVisibilityRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var poem = await GetOwnedPoemOrThrowAsync(poemId, authorId, cancellationToken);
        poem.Visibility = request.Visibility;
        poem.UnlistedToken = request.Visibility == PoemVisibility.Unlisted
            ? (poem.UnlistedToken ?? GenerateUnlistedToken())
            : null;
        poem.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            authorId,
            "PoemVisibilityChanged",
            "Poem",
            poem.Id,
            $"Changed visibility of '{poem.Title}' to {poem.Visibility}.",
            ipAddress,
            userAgent,
            cancellationToken);

        var loaded = await LoadPoemWithDetailsAsync(p => p.Id == poem.Id, cancellationToken)!;
        return await BuildDetailDtoAsync(loaded!, authorId, isAuthor: true, includeUnlistedToken: true, cancellationToken);
    }

    public Task<PoemDetailDto> PublishPoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default) =>
        ChangePublicationStatusAsync(poemId, authorId, PublicationStatus.Published, "PoemPublished", ipAddress, userAgent, cancellationToken);

    public Task<PoemDetailDto> UnpublishPoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default) =>
        ChangePublicationStatusAsync(poemId, authorId, PublicationStatus.Draft, "PoemUnpublished", ipAddress, userAgent, cancellationToken);

    public Task<PoemDetailDto> ArchivePoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default) =>
        ChangePublicationStatusAsync(poemId, authorId, PublicationStatus.Archived, "PoemArchived", ipAddress, userAgent, cancellationToken);

    public async Task DeletePoemAsync(
        int poemId,
        int authorId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var poem = await GetOwnedPoemOrThrowAsync(poemId, authorId, cancellationToken);
        poem.IsDeleted = true;
        poem.DeletedAt = DateTime.UtcNow;
        poem.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            authorId,
            "PoemDeleted",
            "Poem",
            poem.Id,
            $"Deleted '{poem.Title}'.",
            ipAddress,
            userAgent,
            cancellationToken);
    }

    public async Task<PoemDetailDto> UpdateCoverImageAsync(
        int poemId,
        int authorId,
        FileUploadInput coverFile,
        CancellationToken cancellationToken = default)
    {
        var poem = await GetOwnedPoemOrThrowAsync(poemId, authorId, cancellationToken);

        var extension = await FileSignatureValidator.ValidateAvatarImageAsync(
            coverFile.Content,
            coverFile.FileName,
            coverFile.ContentType,
            coverFile.Length,
            cancellationToken);

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var mimeType = extension == ".png" ? "image/png" : "image/jpeg";
        await _storage.SaveAsync($"covers/{storedFileName}", coverFile.Content, mimeType, cancellationToken);

        if (!string.IsNullOrWhiteSpace(poem.CoverImagePath))
        {
            var oldFile = Path.GetFileName(poem.CoverImagePath);
            await _storage.DeleteIfExistsAsync($"covers/{oldFile}", cancellationToken);
        }

        poem.CoverImagePath = $"/api/poems/covers/{storedFileName}";
        poem.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadPoemWithDetailsAsync(p => p.Id == poem.Id, cancellationToken)!;
        return await BuildDetailDtoAsync(loaded!, authorId, isAuthor: true, includeUnlistedToken: true, cancellationToken);
    }

    public async Task<(Stream Stream, string ContentType)?> OpenCoverImageAsync(string fileName, CancellationToken cancellationToken = default)
    {
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName) || !string.Equals(safeName, fileName, StringComparison.Ordinal))
        {
            return null;
        }

        var ext = Path.GetExtension(safeName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };

        if (contentType is null)
        {
            return null;
        }

        var stream = await _storage.OpenReadAsync($"covers/{safeName}", cancellationToken);
        return stream is null ? null : (stream, contentType);
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                IconName = c.IconName,
                DisplayOrder = c.DisplayOrder,
                PublicPoemCount = c.Poems.Count(p =>
                    !p.IsDeleted &&
                    p.PublicationStatus == PublicationStatus.Published &&
                    p.Visibility == PoemVisibility.Public &&
                    p.Author.IsActive &&
                    !p.Author.IsSuspended)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TagDto>> GetPopularTagsAsync(int limit = 30, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Tags
            .AsNoTracking()
            .Select(t => new TagDto
            {
                Id = t.Id,
                Name = t.Name,
                Slug = t.Slug,
                UsageCount = t.PoemTags.Count(pt =>
                    !pt.Poem.IsDeleted &&
                    pt.Poem.PublicationStatus == PublicationStatus.Published &&
                    pt.Poem.Visibility == PoemVisibility.Public)
            })
            .Where(t => t.UsageCount > 0)
            .OrderByDescending(t => t.UsageCount)
            .ThenBy(t => t.Name)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<PopularWriterDto>> GetPublicWritersAsync(
        string? search,
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var writersQuery = _dbContext.Users
            .AsNoTracking()
            .Where(u => u.IsActive && !u.IsSuspended && u.Poems.Any(p =>
                !p.IsDeleted &&
                p.PublicationStatus == PublicationStatus.Published &&
                p.Visibility == PoemVisibility.Public));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            writersQuery = writersQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.UserName != null && u.UserName.ToLower().Contains(term)) ||
                (u.Bio != null && u.Bio.ToLower().Contains(term)));
        }

        var projected = writersQuery.Select(u => new PopularWriterDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Username = u.UserName ?? string.Empty,
            Bio = u.Bio,
            ProfilePictureUrl = u.ProfilePicturePath,
            PublicPoemCount = u.Poems.Count(p =>
                !p.IsDeleted &&
                p.PublicationStatus == PublicationStatus.Published &&
                p.Visibility == PoemVisibility.Public),
            FollowersCount = u.Followers.Count(),
            TotalViews = u.Poems
                .Where(p => !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published && p.Visibility == PoemVisibility.Public)
                .Sum(p => (long?)p.ViewCount) ?? 0
        })
        .OrderByDescending(w => w.TotalViews)
        .ThenByDescending(w => w.FollowersCount)
        .ThenByDescending(w => w.PublicPoemCount);

        var totalCount = await projected.CountAsync(cancellationToken);
        var items = await projected
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PopularWriterDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task SubmitContactMessageAsync(ContactMessageRequestDto request, CancellationToken cancellationToken = default)
    {
        _dbContext.ContactMessages.Add(new ContactMessage
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            Subject = request.Subject.Trim(),
            Message = request.Message.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Poem> PublicPublishedQuery() =>
        _dbContext.Poems
            .AsNoTracking()
            .Where(p => !p.IsDeleted
                && p.PublicationStatus == PublicationStatus.Published
                && p.Visibility == PoemVisibility.Public
                && p.Author.IsActive
                && !p.Author.IsSuspended);

    private async Task<Poem?> LoadPoemWithDetailsAsync(
        System.Linq.Expressions.Expression<Func<Poem, bool>> predicate,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Poems
            .AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Category)
            .Include(p => p.PoemTags)
                .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(predicate, cancellationToken);
    }

    private async Task<PoemDetailDto> EnforceReadAccessAndBuildDetailAsync(
        Poem poem,
        int? currentUserId,
        string? unlistedToken,
        string? viewerHash,
        CancellationToken cancellationToken)
    {
        var isAuthor = currentUserId.HasValue && poem.AuthorId == currentUserId.Value;

        if (poem.PublicationStatus != PublicationStatus.Published && !isAuthor)
        {
            throw new NotFoundException("Poem not found.");
        }

        if (!poem.Author.IsActive || (poem.Author.IsSuspended && !isAuthor))
        {
            throw new NotFoundException("Poem not found.");
        }

        if (poem.Visibility == PoemVisibility.Private && !isAuthor)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poem.Id && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            if (!hasGrant)
            {
                AccessRequestStatus? existingStatus = null;
                if (currentUserId.HasValue)
                {
                    existingStatus = await _dbContext.PoemAccessRequests
                        .AsNoTracking()
                        .Where(r => r.PoemId == poem.Id && r.RequesterId == currentUserId.Value)
                        .OrderByDescending(r => r.CreatedAt)
                        .Select(r => (AccessRequestStatus?)r.Status)
                        .FirstOrDefaultAsync(cancellationToken);
                }

                throw new ForbiddenAccessException(
                    "This writing is private. Request access from the author to read it.",
                    new PrivatePoemLockedDto
                    {
                        PoemId = poem.Id,
                        Title = poem.Title,
                        Slug = poem.Slug,
                        AuthorName = poem.Author.FullName,
                        AuthorUsername = poem.Author.UserName ?? string.Empty,
                        Visibility = poem.Visibility,
                        IsLocked = true,
                        CurrentUserRequestStatus = existingStatus
                    });
            }
        }
        else if (poem.Visibility == PoemVisibility.Unlisted && !isAuthor)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poem.Id && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            var validDirectToken = !string.IsNullOrWhiteSpace(unlistedToken) &&
                                   !string.IsNullOrWhiteSpace(poem.UnlistedToken) &&
                                   CryptographicOperations.FixedTimeEquals(
                                       Encoding.UTF8.GetBytes(poem.UnlistedToken),
                                       Encoding.UTF8.GetBytes(unlistedToken.Trim()));

            if (!hasGrant && !validDirectToken)
            {
                throw new ForbiddenAccessException("A valid direct share link is required to view this unlisted work.");
            }
        }

        // Record at most 1 view per user (or per anonymous browser/visitor) on published poems.
        if (!isAuthor && poem.PublicationStatus == PublicationStatus.Published)
        {
            await RecordUniqueViewIfNeededAsync(poem, currentUserId, viewerHash, cancellationToken);
        }

        return await BuildDetailDtoAsync(poem, currentUserId, isAuthor, includeUnlistedToken: isAuthor, cancellationToken);
    }

    private async Task RecordUniqueViewIfNeededAsync(
        Poem poem,
        int? currentUserId,
        string? viewerHash,
        CancellationToken cancellationToken)
    {
        var normalizedHash = string.IsNullOrWhiteSpace(viewerHash) ? null : viewerHash.Trim();

        if (currentUserId.HasValue)
        {
            var alreadyViewedByUser = await _dbContext.PoemViews
                .AsNoTracking()
                .AnyAsync(v => v.PoemId == poem.Id && v.UserId == currentUserId.Value, cancellationToken);

            if (alreadyViewedByUser)
            {
                return;
            }

            if (normalizedHash is not null)
            {
                // Promote a pre-login anonymous browser view to the user without double-counting.
                var existingAnonView = await _dbContext.PoemViews
                    .FirstOrDefaultAsync(v => v.PoemId == poem.Id && v.UserId == null && v.ViewerHash == normalizedHash, cancellationToken);

                if (existingAnonView is not null)
                {
                    existingAnonView.UserId = currentUserId.Value;
                    existingAnonView.ViewerHash = null;
                    try
                    {
                        await _dbContext.SaveChangesAsync(cancellationToken);
                    }
                    catch (DbUpdateException)
                    {
                        _dbContext.Entry(existingAnonView).State = EntityState.Detached;
                    }
                    return;
                }
            }
        }
        else
        {
            if (normalizedHash is null)
            {
                return;
            }

            var alreadyViewedByVisitor = await _dbContext.PoemViews
                .AsNoTracking()
                .AnyAsync(v => v.PoemId == poem.Id && v.ViewerHash == normalizedHash, cancellationToken);

            if (alreadyViewedByVisitor)
            {
                return;
            }
        }

        var poemView = new PoemView
        {
            PoemId = poem.Id,
            UserId = currentUserId,
            ViewerHash = currentUserId.HasValue ? null : normalizedHash,
            ViewedAtUtc = DateTime.UtcNow
        };

        _dbContext.PoemViews.Add(poemView);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent request already persisted this unique viewer row; avoid double increment.
            _dbContext.Entry(poemView).State = EntityState.Detached;
            return;
        }

        await _dbContext.Poems
            .Where(p => p.Id == poem.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ViewCount, p => p.ViewCount + 1), cancellationToken);
        poem.ViewCount += 1;
    }

    private async Task<PoemDetailDto> BuildDetailDtoAsync(
        Poem poem,
        int? currentUserId,
        bool isAuthor,
        bool includeUnlistedToken,
        CancellationToken cancellationToken)
    {
        var isLiked = currentUserId.HasValue && await _dbContext.Likes
            .AsNoTracking()
            .AnyAsync(l => l.PoemId == poem.Id && l.UserId == currentUserId.Value, cancellationToken);

        var isBookmarked = currentUserId.HasValue && await _dbContext.Bookmarks
            .AsNoTracking()
            .AnyAsync(b => b.PoemId == poem.Id && b.UserId == currentUserId.Value, cancellationToken);

        var isFollowingAuthor = currentUserId.HasValue && currentUserId.Value != poem.AuthorId &&
            await _dbContext.Followers
                .AsNoTracking()
                .AnyAsync(f => f.FollowerId == currentUserId.Value && f.FollowingId == poem.AuthorId, cancellationToken);

        var attachedFiles = await _dbContext.UploadedFiles
            .AsNoTracking()
            .Where(f => f.PoemId == poem.Id && !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return new PoemDetailDto
        {
            Id = poem.Id,
            Title = poem.Title,
            Slug = poem.Slug,
            ShortDescription = poem.ShortDescription,
            Excerpt = CreateExcerpt(poem.ShortDescription, poem.Content),
            Content = poem.Content,
            ContentType = poem.ContentType,
            Language = poem.Language,
            CoverImageUrl = poem.CoverImagePath,
            CategoryId = poem.CategoryId,
            CategoryName = poem.Category.Name,
            CategorySlug = poem.Category.Slug,
            Author = new PoemAuthorSummaryDto
            {
                Id = poem.Author.Id,
                FullName = poem.Author.FullName,
                Username = poem.Author.UserName ?? string.Empty,
                ProfilePictureUrl = poem.Author.ProfilePicturePath,
                Bio = poem.Author.Bio
            },
            Visibility = poem.Visibility,
            PublicationStatus = poem.PublicationStatus,
            UnlistedToken = includeUnlistedToken ? poem.UnlistedToken : null,
            IsFeatured = poem.IsFeatured,
            AllowComments = poem.AllowComments,
            ViewCount = poem.ViewCount,
            LikeCount = poem.LikeCount,
            CommentCount = poem.CommentCount,
            ReadingTimeMinutes = EstimateReadingMinutes(poem.Content),
            PublishedAt = poem.PublishedAt,
            CreatedAt = poem.CreatedAt,
            UpdatedAt = poem.UpdatedAt,
            Tags = poem.PoemTags.Select(pt => pt.Tag.Name).OrderBy(n => n).ToList(),
            IsAuthor = isAuthor,
            IsLikedByCurrentUser = isLiked,
            IsBookmarkedByCurrentUser = isBookmarked,
            IsFollowingAuthor = isFollowingAuthor,
            AttachedFiles = attachedFiles.Select(f => FileUploadService.MapDto(f, poem.Title, poem.Slug)).ToList()
        };
    }

    private async Task<Poem> GetOwnedPoemOrThrowAsync(int poemId, int authorId, CancellationToken cancellationToken)
    {
        var poem = await _dbContext.Poems.FirstOrDefaultAsync(p => p.Id == poemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        if (poem.AuthorId != authorId)
        {
            throw new ForbiddenAccessException("You do not have permission to modify another writer's work.");
        }

        return poem;
    }

    private async Task<PoemDetailDto> ChangePublicationStatusAsync(
        int poemId,
        int authorId,
        PublicationStatus newStatus,
        string auditAction,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var poem = await GetOwnedPoemOrThrowAsync(poemId, authorId, cancellationToken);
        poem.PublicationStatus = newStatus;
        if (newStatus == PublicationStatus.Published && poem.PublishedAt is null)
        {
            poem.PublishedAt = DateTime.UtcNow;
        }
        poem.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            authorId,
            auditAction,
            "Poem",
            poem.Id,
            $"Changed status of '{poem.Title}' to {newStatus}.",
            ipAddress,
            userAgent,
            cancellationToken);

        var loaded = await LoadPoemWithDetailsAsync(p => p.Id == poem.Id, cancellationToken)!;
        return await BuildDetailDtoAsync(loaded!, authorId, isAuthor: true, includeUnlistedToken: true, cancellationToken);
    }

    private async Task<string> GenerateUniqueSlugAsync(string title, int? excludePoemId, CancellationToken cancellationToken)
    {
        var baseSlug = SlugHelper.GenerateBaseSlug(title, "kavya");
        var candidate = baseSlug;

        var exists = await _dbContext.Poems
            .AsNoTracking()
            .AnyAsync(p => p.Slug == candidate && (!excludePoemId.HasValue || p.Id != excludePoemId.Value), cancellationToken);

        if (!exists && baseSlug != "kavya")
        {
            return candidate;
        }

        for (var i = 0; i < 8; i++)
        {
            var suffix = Guid.NewGuid().ToString("N")[..6];
            candidate = $"{baseSlug}-{suffix}";
            exists = await _dbContext.Poems
                .AsNoTracking()
                .AnyAsync(p => p.Slug == candidate && (!excludePoemId.HasValue || p.Id != excludePoemId.Value), cancellationToken);

            if (!exists)
            {
                return candidate;
            }
        }

        return $"{baseSlug}-{Guid.NewGuid():N}";
    }

    private async Task SyncTagsAsync(Poem poem, IReadOnlyList<string>? rawTags, CancellationToken cancellationToken)
    {
        var existingLinks = await _dbContext.PoemTags
            .Where(pt => pt.PoemId == poem.Id)
            .ToListAsync(cancellationToken);

        if (existingLinks.Count > 0)
        {
            _dbContext.PoemTags.RemoveRange(existingLinks);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (rawTags is null || rawTags.Count == 0)
        {
            return;
        }

        var cleaned = rawTags
            .Select(t => t.Trim().TrimStart('#'))
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Length > 50 ? t[..50] : t)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        foreach (var tagName in cleaned)
        {
            var slug = SlugHelper.GenerateBaseSlug(tagName, $"tag-{Guid.NewGuid():N}"[..12]);
            var tag = await _dbContext.Tags
                .FirstOrDefaultAsync(t => t.Slug == slug || t.Name == tagName, cancellationToken);

            if (tag is null)
            {
                tag = new Tag
                {
                    Name = tagName,
                    Slug = slug,
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.Tags.Add(tag);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            _dbContext.PoemTags.Add(new PoemTag
            {
                PoemId = poem.Id,
                TagId = tag.Id
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateUnlistedToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static async Task<List<PoemSummaryDto>> MaterializeSummaryPageAsync(
        IQueryable<Poem> query,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await query
            .Skip(skip)
            .Take(take)
            .Select(p => new
            {
                p.Id,
                p.Title,
                p.Slug,
                p.ShortDescription,
                p.Content,
                p.ContentType,
                p.Language,
                p.CoverImagePath,
                p.CategoryId,
                CategoryName = p.Category.Name,
                CategorySlug = p.Category.Slug,
                AuthorId = p.Author.Id,
                AuthorFullName = p.Author.FullName,
                AuthorUsername = p.Author.UserName ?? string.Empty,
                AuthorAvatar = p.Author.ProfilePicturePath,
                AuthorBio = p.Author.Bio,
                p.Visibility,
                p.PublicationStatus,
                p.IsFeatured,
                p.AllowComments,
                p.ViewCount,
                p.LikeCount,
                p.CommentCount,
                p.PublishedAt,
                p.CreatedAt,
                p.UpdatedAt,
                Tags = p.PoemTags.Select(pt => pt.Tag.Name).OrderBy(n => n).ToList()
            })
            .ToListAsync(cancellationToken);

        return rows.Select(p => new PoemSummaryDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            ShortDescription = p.ShortDescription,
            Excerpt = CreateExcerpt(p.ShortDescription, p.Content),
            ContentType = p.ContentType,
            Language = p.Language,
            CoverImageUrl = p.CoverImagePath,
            CategoryId = p.CategoryId,
            CategoryName = p.CategoryName,
            CategorySlug = p.CategorySlug,
            Author = new PoemAuthorSummaryDto
            {
                Id = p.AuthorId,
                FullName = p.AuthorFullName,
                Username = p.AuthorUsername,
                ProfilePictureUrl = p.AuthorAvatar,
                Bio = p.AuthorBio
            },
            Visibility = p.Visibility,
            PublicationStatus = p.PublicationStatus,
            IsFeatured = p.IsFeatured,
            AllowComments = p.AllowComments,
            ViewCount = p.ViewCount,
            LikeCount = p.LikeCount,
            CommentCount = p.CommentCount,
            ReadingTimeMinutes = EstimateReadingMinutes(p.Content),
            PublishedAt = p.PublishedAt,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Tags = p.Tags
        }).ToList();
    }

    private static string CreateExcerpt(string? shortDescription, string content)
    {
        if (!string.IsNullOrWhiteSpace(shortDescription))
        {
            return shortDescription;
        }

        var normalized = content.Replace("\r\n", "\n").Trim();
        return normalized.Length <= 180 ? normalized : normalized[..177].TrimEnd() + "...";
    }

    private static int EstimateReadingMinutes(string content)
    {
        var words = content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, (int)Math.Ceiling(words / 180.0));
    }
}
