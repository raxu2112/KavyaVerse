using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Enums;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KavyaVerse.Tests;

public class PoemIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public PoemIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, string Username, int UserId)> RegisterAuthenticatedClientAsync(string username, string email)
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent($"Author {username}"), "FullName" },
            { new StringContent(username), "Username" },
            { new StringContent(email), "Email" },
            { new StringContent("Poet@1234"), "Password" },
            { new StringContent("Poet@1234"), "ConfirmPassword" }
        };

        var res = await client.PostAsync("/api/auth/register", form);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        var token = data.GetProperty("accessToken").GetString()!;
        var userId = data.GetProperty("user").GetProperty("id").GetInt32();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, username, userId);
    }

    private async Task<int> GetFirstCategoryIdAsync(HttpClient client)
    {
        var res = await client.GetAsync("/api/categories");
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Draft_And_PublishedPublic_Poems_Enforce_Lifecycle_And_Search_Visibility()
    {
        var (authorClient, username, _) = await RegisterAuthenticatedClientAsync("narmad_kavi", "narmad@kavyaverse.test");
        var anonClient = _factory.CreateClient();
        var categoryId = await GetFirstCategoryIdAsync(anonClient);

        // 1. Create Draft poem (Hindi + Gujarati + English Unicode check)
        var createRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "મન ની વાત • मन की बात",
            shortDescription = "Quiet evening reflection",
            content = "યાદ આવે છે સાંજની એ હવા,\nदिल में बसता है एक अनकहा सफ़र।",
            contentType = (int)ContentType.Kavita,
            language = "Gujarati",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = false,
            allowComments = true,
            tags = new[] { "monsoon", "saanjh" }
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var createDoc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        var poemId = createDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var slug = createDoc.RootElement.GetProperty("data").GetProperty("slug").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(slug));

        // 2. Public visitor MUST NOT see Draft poem or find it in search
        var anonDraftRead = await anonClient.GetAsync($"/api/poems/{poemId}");
        Assert.Equal(HttpStatusCode.NotFound, anonDraftRead.StatusCode);

        var draftSearch = await anonClient.GetAsync("/api/poems?search=saanjh");
        var draftSearchBody = await draftSearch.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Quiet evening reflection", draftSearchBody);

        // 3. Publish poem -> Public visitor can read & search
        var pubRes = await authorClient.PostAsync($"/api/poems/{poemId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, pubRes.StatusCode);

        var anonPublicRead = await anonClient.GetAsync($"/api/poems/{poemId}");
        Assert.Equal(HttpStatusCode.OK, anonPublicRead.StatusCode);
        var publicBody = await anonPublicRead.Content.ReadAsStringAsync();
        Assert.Contains("યાદ આવે છે સાંજની એ હવા", publicBody);

        var searchByAuthor = await anonClient.GetAsync($"/api/poems?author={username}");
        Assert.Contains("Quiet evening reflection", await searchByAuthor.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Private_And_Unlisted_Poems_Do_Not_Leak_And_Enforce_Access_Rules()
    {
        var (authorClient, username, _) = await RegisterAuthenticatedClientAsync("mirabai_v", "mirabai@kavyaverse.test");
        var (otherClient, _, _) = await RegisterAuthenticatedClientAsync("curious_reader", "reader@kavyaverse.test");
        var anonClient = _factory.CreateClient();
        var categoryId = await GetFirstCategoryIdAsync(anonClient);

        // Create published PRIVATE poem
        var privateRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Secret Notebook Entry",
            shortDescription = "Confidential excerpt",
            content = "TOP_SECRET_POEM_BODY_12345",
            contentType = (int)ContentType.Thoughts,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Private,
            publishImmediately = true,
            allowComments = false,
            tags = new[] { "secret-tag" }
        });
        Assert.Equal(HttpStatusCode.Created, privateRes.StatusCode);
        using var privDoc = JsonDocument.Parse(await privateRes.Content.ReadAsStringAsync());
        var privateId = privDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Create published UNLISTED poem
        var unlistedRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Unlisted Draft Letter",
            shortDescription = "Unlisted excerpt",
            content = "UNLISTED_POEM_BODY_999",
            contentType = (int)ContentType.Articles,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Unlisted,
            publishImmediately = true,
            allowComments = true,
            tags = new[] { "unlisted-tag" }
        });
        Assert.Equal(HttpStatusCode.Created, unlistedRes.StatusCode);
        using var unlDoc = JsonDocument.Parse(await unlistedRes.Content.ReadAsStringAsync());
        var unlistedId = unlDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var unlistedToken = unlDoc.RootElement.GetProperty("data").GetProperty("unlistedToken").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(unlistedToken));

        // Neither Private nor Unlisted may appear in public search or author public profile
        var searchBody = await (await anonClient.GetAsync("/api/poems")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Secret Notebook Entry", searchBody);
        Assert.DoesNotContain("Unlisted Draft Letter", searchBody);

        var profilePoemsBody = await (await anonClient.GetAsync($"/api/users/{username}/poems")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Secret Notebook Entry", profilePoemsBody);
        Assert.DoesNotContain("Unlisted Draft Letter", profilePoemsBody);

        // Unauthorized read of Private poem returns 403 locked metadata WITHOUT content
        var lockedRes = await otherClient.GetAsync($"/api/poems/{privateId}");
        Assert.Equal(HttpStatusCode.Forbidden, lockedRes.StatusCode);
        var lockedBody = await lockedRes.Content.ReadAsStringAsync();
        Assert.Contains("Secret Notebook Entry", lockedBody);
        Assert.DoesNotContain("TOP_SECRET_POEM_BODY_12345", lockedBody);
        Assert.DoesNotContain("Confidential excerpt", lockedBody);

        // Unlisted without token fails; WITH token succeeds
        var unlistedNoToken = await anonClient.GetAsync($"/api/poems/{unlistedId}");
        Assert.Equal(HttpStatusCode.Forbidden, unlistedNoToken.StatusCode);

        var unlistedWithToken = await anonClient.GetAsync($"/api/poems/{unlistedId}?token={Uri.EscapeDataString(unlistedToken)}");
        Assert.Equal(HttpStatusCode.OK, unlistedWithToken.StatusCode);
        Assert.Contains("UNLISTED_POEM_BODY_999", await unlistedWithToken.Content.ReadAsStringAsync());

        // Scenario #15: Another user CANNOT edit or delete owner's poem
        var editAttempt = await otherClient.PutAsJsonAsync($"/api/poems/{privateId}", new
        {
            title = "Hijacked",
            content = "Hijacked content",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            allowComments = true,
            tags = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.Forbidden, editAttempt.StatusCode);

        var deleteAttempt = await otherClient.DeleteAsync($"/api/poems/{privateId}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteAttempt.StatusCode);
    }

    [Fact]
    public async Task SuspendedUser_Cannot_Create_Or_Publish_Poem()
    {
        var (client, username, _) = await RegisterAuthenticatedClientAsync("suspended_poet", "susp_poet@kavyaverse.test");
        var categoryId = await GetFirstCategoryIdAsync(client);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KavyaVerseDbContext>();
            var user = await db.Users.FirstAsync(u => u.UserName == username);
            user.IsSuspended = true;
            user.SuspensionReason = "Spam";
            await db.SaveChangesAsync();
        }

        var attempt = await client.PostAsJsonAsync("/api/poems", new
        {
            title = "Blocked Poem",
            content = "Should not be allowed while suspended.",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = Array.Empty<string>()
        });

        Assert.Equal(HttpStatusCode.Forbidden, attempt.StatusCode);
    }

    [Fact]
    public async Task Repeated_Views_By_Same_User_Or_Visitor_Only_Count_Once()
    {
        var (authorClient, _, _) = await RegisterAuthenticatedClientAsync("view_author", "view_author@kavyaverse.test");
        var (reader1Client, _, _) = await RegisterAuthenticatedClientAsync("view_reader1", "view_reader1@kavyaverse.test");
        var (reader2Client, _, _) = await RegisterAuthenticatedClientAsync("view_reader2", "view_reader2@kavyaverse.test");

        var categoryId = await GetFirstCategoryIdAsync(authorClient);
        var createRes = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Unique View Shayari",
            content = "Ek baar dekha, dil mein utar gaya.",
            contentType = (int)ContentType.Shayari,
            language = "Hindi",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = new[] { "shayari" }
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var createDoc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        var poemId = createDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
        var slug = createDoc.RootElement.GetProperty("data").GetProperty("slug").GetString()!;

        static async Task<int> ReadViewCountAsync(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return doc.RootElement.GetProperty("data").GetProperty("viewCount").GetInt32();
        }

        // Author's own reads never increment viewCount
        Assert.Equal(0, await ReadViewCountAsync(await authorClient.GetAsync($"/api/poems/{poemId}")));
        Assert.Equal(0, await ReadViewCountAsync(await authorClient.GetAsync($"/api/poems/slug/{slug}")));

        // Reader 1 reading repeatedly by ID and Slug increments only once (to 1)
        Assert.Equal(1, await ReadViewCountAsync(await reader1Client.GetAsync($"/api/poems/{poemId}")));
        Assert.Equal(1, await ReadViewCountAsync(await reader1Client.GetAsync($"/api/poems/{poemId}")));
        Assert.Equal(1, await ReadViewCountAsync(await reader1Client.GetAsync($"/api/poems/slug/{slug}")));

        // Reader 2 (different user) increments by 1 (to 2) and stays 2 on repeat views
        Assert.Equal(2, await ReadViewCountAsync(await reader2Client.GetAsync($"/api/poems/slug/{slug}")));
        Assert.Equal(2, await ReadViewCountAsync(await reader2Client.GetAsync($"/api/poems/{poemId}")));

        // Anonymous browser (cookie + X-Visitor-Id, including concurrent StrictMode-style calls) increments only once (to 3)
        var anonClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        anonClient.DefaultRequestHeaders.Add("X-Visitor-Id", "browser_visitor_token_123456");

        var concurrentReads = await Task.WhenAll(
            anonClient.GetAsync($"/api/poems/slug/{slug}"),
            anonClient.GetAsync($"/api/poems/slug/{slug}"));
        var anonCount1 = await ReadViewCountAsync(concurrentReads[0]);
        var anonCount2 = await ReadViewCountAsync(concurrentReads[1]);
        Assert.Equal(3, Math.Max(anonCount1, anonCount2));

        // Subsequent refreshes by the same anonymous visitor keep count at 3
        Assert.Equal(3, await ReadViewCountAsync(await anonClient.GetAsync($"/api/poems/{poemId}")));
        Assert.Equal(3, await ReadViewCountAsync(await anonClient.GetAsync($"/api/poems/slug/{slug}")));
    }
}
