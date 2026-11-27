using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Tests;

public class SocialIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public SocialIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, int UserId)> RegisterClientAsync(string username, string email)
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent($"Writer {username}"), "FullName" },
            { new StringContent(username), "Username" },
            { new StringContent(email), "Email" },
            { new StringContent("Social@1234"), "Password" },
            { new StringContent("Social@1234"), "ConfirmPassword" }
        };
        var res = await client.PostAsync("/api/auth/register", form);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        var token = data.GetProperty("accessToken").GetString()!;
        var userId = data.GetProperty("user").GetProperty("id").GetInt32();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    [Fact]
    public async Task Likes_Bookmarks_Follow_Comments_Notifications_Work_And_Enforce_Rules()
    {
        var (authorClient, authorId) = await RegisterClientAsync("soc_author", "soc_author@kavyaverse.test");
        var (readerClient, readerId) = await RegisterClientAsync("soc_reader", "soc_reader@kavyaverse.test");

        var catRes = await authorClient.GetAsync("/api/categories");
        using var catDoc = JsonDocument.Parse(await catRes.Content.ReadAsStringAsync());
        var categoryId = catDoc.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32();

        // Create two public poems: one allowing comments, one disabling comments
        var openRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Open Social Poem",
            content = "Lines shared openly for discussion.",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = Array.Empty<string>()
        });
        using var openDoc = JsonDocument.Parse(await openRes.Content.ReadAsStringAsync());
        var openPoemId = openDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        var closedRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Comments Disabled Poem",
            content = "No comments permitted here.",
            contentType = (int)ContentType.Thoughts,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = false,
            tags = Array.Empty<string>()
        });
        using var closedDoc = JsonDocument.Parse(await closedRes.Content.ReadAsStringAsync());
        var closedPoemId = closedDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // 1. Like idempotency + Unlike
        var like1 = await readerClient.PostAsync($"/api/poems/{openPoemId}/like", null);
        Assert.Equal(HttpStatusCode.OK, like1.StatusCode);
        var like2 = await readerClient.PostAsync($"/api/poems/{openPoemId}/like", null);
        using var like2Doc = JsonDocument.Parse(await like2.Content.ReadAsStringAsync());
        Assert.Equal(1, like2Doc.RootElement.GetProperty("data").GetProperty("likeCount").GetInt32());

        // 2. Bookmark + Bookmarks list
        Assert.Equal(HttpStatusCode.OK, (await readerClient.PostAsync($"/api/poems/{openPoemId}/bookmark", null)).StatusCode);
        var bookmarksRes = await readerClient.GetAsync("/api/poems/bookmarks");
        Assert.Contains("Open Social Poem", await bookmarksRes.Content.ReadAsStringAsync());

        // 3. Follow author + Prevent self-follow
        Assert.Equal(HttpStatusCode.BadRequest, (await authorClient.PostAsync($"/api/users/{authorId}/follow", null)).StatusCode);
        var followRes = await readerClient.PostAsync($"/api/users/{authorId}/follow", null);
        Assert.Equal(HttpStatusCode.OK, followRes.StatusCode);

        // 4. Comments: allowed on openPoem, rejected on closedPoem, spam cooldown check, author moderation
        var blockedComment = await readerClient.PostAsJsonAsync($"/api/poems/{closedPoemId}/comments", new { content = "Nice thought!" });
        Assert.Equal(HttpStatusCode.Forbidden, blockedComment.StatusCode);

        var addCommentRes = await readerClient.PostAsJsonAsync($"/api/poems/{openPoemId}/comments", new { content = "Beautiful verses!" });
        Assert.Equal(HttpStatusCode.Created, addCommentRes.StatusCode);
        using var commentDoc = JsonDocument.Parse(await addCommentRes.Content.ReadAsStringAsync());
        var commentId = commentDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Duplicate anti-spam comment within 30s rejected
        var spamComment = await readerClient.PostAsJsonAsync($"/api/poems/{openPoemId}/comments", new { content = "Beautiful verses!" });
        Assert.Equal(HttpStatusCode.BadRequest, spamComment.StatusCode);

        // Author receives notifications for Like, Follow, and Comment; mark all read
        var unreadRes = await authorClient.GetAsync("/api/notifications/unread-count");
        using var unreadDoc = JsonDocument.Parse(await unreadRes.Content.ReadAsStringAsync());
        Assert.True(unreadDoc.RootElement.GetProperty("data").GetProperty("unreadCount").GetInt32() >= 3);

        Assert.Equal(HttpStatusCode.OK, (await authorClient.PostAsync("/api/notifications/read-all", null)).StatusCode);

        // Author deletes reader's comment (comment management)
        Assert.Equal(HttpStatusCode.OK, (await authorClient.DeleteAsync($"/api/poems/{openPoemId}/comments/{commentId}")).StatusCode);

        // Unlike & Unfollow cleanup
        Assert.Equal(HttpStatusCode.OK, (await readerClient.DeleteAsync($"/api/poems/{openPoemId}/like")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await readerClient.DeleteAsync($"/api/users/{authorId}/follow")).StatusCode);
    }
}
