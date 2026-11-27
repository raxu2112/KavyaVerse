using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Enums;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KavyaVerse.Tests;

public class AccessRequestIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public AccessRequestIntegrationTests(KavyaVerseApiFactory factory)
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
            { new StringContent("Access@1234"), "Password" },
            { new StringContent("Access@1234"), "ConfirmPassword" }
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

    private async Task<int> CreatePrivatePoemAsync(HttpClient authorClient, string title, string content)
    {
        var catRes = await authorClient.GetAsync("/api/categories");
        using var catDoc = JsonDocument.Parse(await catRes.Content.ReadAsStringAsync());
        var categoryId = catDoc.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32();

        var res = await authorClient.PostAsJsonAsync("/api/poems", new
        {
            title,
            content,
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Private,
            publishImmediately = true,
            allowComments = false,
            tags = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Full_Private_Access_Workflow_Approve_PerPoemIsolation_And_Revoke()
    {
        var (ownerClient, ownerId) = await RegisterClientAsync("priv_owner", "priv_owner@kavyaverse.test");
        var (requesterClient, _) = await RegisterClientAsync("priv_reader", "priv_reader@kavyaverse.test");
        var (strangerClient, _) = await RegisterClientAsync("priv_stranger", "priv_stranger@kavyaverse.test");

        var poem1Id = await CreatePrivatePoemAsync(ownerClient, "Private Poem One", "SECRET_BODY_ONE_XYZ");
        var poem2Id = await CreatePrivatePoemAsync(ownerClient, "Private Poem Two", "SECRET_BODY_TWO_ABC");

        // Attach PDF to Poem 1 to test file grant inheritance
        using var pdfContent = new ByteArrayContent("%PDF-1.4\n%%EOF\n"u8.ToArray());
        pdfContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        using var uploadForm = new MultipartFormDataContent
        {
            { pdfContent, "file", "private_poem_one.pdf" },
            { new StringContent(poem1Id.ToString()), "poemId" }
        };
        var uploadRes = await ownerClient.PostAsync("/api/uploads", uploadForm);
        Assert.Equal(HttpStatusCode.Created, uploadRes.StatusCode);
        using var upDoc = JsonDocument.Parse(await uploadRes.Content.ReadAsStringAsync());
        var fileId = upDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Scenario #10: Unauthorized user cannot read Private Poem 1 or its PDF
        Assert.Equal(HttpStatusCode.Forbidden, (await requesterClient.GetAsync($"/api/poems/{poem1Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await requesterClient.GetAsync($"/api/uploads/{fileId}/download")).StatusCode);

        // Scenario #7: Requester sends access request
        var reqRes = await requesterClient.PostAsJsonAsync("/api/access-requests", new
        {
            poemId = poem1Id,
            message = "I admire your work and would love to read this."
        });
        Assert.Equal(HttpStatusCode.Created, reqRes.StatusCode);
        using var reqDoc = JsonDocument.Parse(await reqRes.Content.ReadAsStringAsync());
        var requestId = reqDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Owner receives notification in DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KavyaVerseDbContext>();
            var notifExists = await db.Notifications.AnyAsync(n =>
                n.RecipientUserId == ownerId &&
                n.Type == NotificationType.AccessRequestReceived &&
                n.ReferenceId == requestId);
            Assert.True(notifExists);
        }

        // Security rule: Only owner can approve/reject (requester & stranger get 403)
        Assert.Equal(HttpStatusCode.Forbidden, (await requesterClient.PutAsync($"/api/access-requests/{requestId}/approve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await strangerClient.PutAsync($"/api/access-requests/{requestId}/approve", null)).StatusCode);

        // Scenario #8: Owner approves request
        var approveRes = await ownerClient.PutAsJsonAsync($"/api/access-requests/{requestId}/approve", new { decisionNote = "Welcome!" });
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);

        // Scenario #9: Approved requester can read Poem 1 and download its PDF
        var grantedRead = await requesterClient.GetAsync($"/api/poems/{poem1Id}");
        Assert.Equal(HttpStatusCode.OK, grantedRead.StatusCode);
        Assert.Contains("SECRET_BODY_ONE_XYZ", await grantedRead.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await requesterClient.GetAsync($"/api/uploads/{fileId}/download")).StatusCode);

        // Per-poem isolation: Approved requester STILL CANNOT read owner's Private Poem 2!
        var poem2Attempt = await requesterClient.GetAsync($"/api/poems/{poem2Id}");
        Assert.Equal(HttpStatusCode.Forbidden, poem2Attempt.StatusCode);
        Assert.DoesNotContain("SECRET_BODY_TWO_ABC", await poem2Attempt.Content.ReadAsStringAsync());

        // Stranger still cannot read Poem 1
        Assert.Equal(HttpStatusCode.Forbidden, (await strangerClient.GetAsync($"/api/poems/{poem1Id}")).StatusCode);

        // Scenario #11: Owner revokes access -> requester loses access immediately
        var revokeRes = await ownerClient.DeleteAsync($"/api/access-requests/{requestId}/revoke");
        Assert.Equal(HttpStatusCode.OK, revokeRes.StatusCode);

        var postRevokeRead = await requesterClient.GetAsync($"/api/poems/{poem1Id}");
        Assert.Equal(HttpStatusCode.Forbidden, postRevokeRead.StatusCode);
        Assert.DoesNotContain("SECRET_BODY_ONE_XYZ", await postRevokeRead.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await requesterClient.GetAsync($"/api/uploads/{fileId}/download")).StatusCode);
    }

    [Fact]
    public async Task Reject_Request_Keeps_Poem_Inaccessible()
    {
        var (ownerClient, _) = await RegisterClientAsync("rej_owner", "rej_owner@kavyaverse.test");
        var (requesterClient, _) = await RegisterClientAsync("rej_reader", "rej_reader@kavyaverse.test");

        var poemId = await CreatePrivatePoemAsync(ownerClient, "Rejected Access Poem", "HIDDEN_CONTENT_777");

        var reqRes = await requesterClient.PostAsJsonAsync("/api/access-requests", new { poemId });
        using var reqDoc = JsonDocument.Parse(await reqRes.Content.ReadAsStringAsync());
        var requestId = reqDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        var rejectRes = await ownerClient.PutAsync($"/api/access-requests/{requestId}/reject", null);
        Assert.Equal(HttpStatusCode.OK, rejectRes.StatusCode);

        var readRes = await requesterClient.GetAsync($"/api/poems/{poemId}");
        Assert.Equal(HttpStatusCode.Forbidden, readRes.StatusCode);
        Assert.DoesNotContain("HIDDEN_CONTENT_777", await readRes.Content.ReadAsStringAsync());
    }
}
