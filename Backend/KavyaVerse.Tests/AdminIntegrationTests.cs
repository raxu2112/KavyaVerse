using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Tests;

public class AdminIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public AdminIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginAdminAsync()
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = "testadmin@kavyaverse.local",
            password = "AdminPass@123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var doc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<(HttpClient Client, int UserId)> RegisterWriterAsync(string username, string email)
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent($"Writer {username}"), "FullName" },
            { new StringContent(username), "Username" },
            { new StringContent(email), "Email" },
            { new StringContent("AdminTest@123"), "Password" },
            { new StringContent("AdminTest@123"), "ConfirmPassword" }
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
    public async Task Admin_UserSuspension_CategoryCrud_ReportResolution_And_PrivateContentProtection()
    {
        var adminClient = await LoginAdminAsync();
        var (writerClient, writerId) = await RegisterWriterAsync("mod_writer", "mod_writer@kavyaverse.test");
        var (reporterClient, _) = await RegisterWriterAsync("mod_reporter", "mod_reporter@kavyaverse.test");

        // 1. Admin creates a new category
        var catCreate = await adminClient.PostAsJsonAsync("/api/admin/categories", new
        {
            name = "Ghazals & Nazm",
            description = "Classical ghazals",
            displayOrder = 20,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Created, catCreate.StatusCode);
        using var catDoc = JsonDocument.Parse(await catCreate.Content.ReadAsStringAsync());
        var categoryId = catDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // 2. Writer creates a PUBLIC poem and a PRIVATE poem
        var pubPoemRes = await writerClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Public Poem For Moderation",
            content = "Public content text",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = new[] { "ghazal" }
        });
        using var pubDoc = JsonDocument.Parse(await pubPoemRes.Content.ReadAsStringAsync());
        var pubPoemId = pubDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        var privPoemRes = await writerClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Writer Secret Diary",
            content = "SUPER_PRIVATE_ADMIN_CANNOT_READ_THIS",
            contentType = (int)ContentType.Thoughts,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Private,
            publishImmediately = true,
            allowComments = false,
            tags = Array.Empty<string>()
        });
        using var privDoc = JsonDocument.Parse(await privPoemRes.Content.ReadAsStringAsync());
        var privPoemId = privDoc.RootElement.GetProperty("data").GetProperty("id").GetInt32();

        // Privacy rule: Admin poem listing MUST redact private poem content, and Admin cannot read Private poem body
        var adminPoemsBody = await (await adminClient.GetAsync("/api/admin/poems")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("SUPER_PRIVATE_ADMIN_CANNOT_READ_THIS", adminPoemsBody);
        Assert.Contains("[Private/Unlisted content protected]", adminPoemsBody);
        Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.GetAsync($"/api/poems/{privPoemId}")).StatusCode);

        // 3. Report public poem -> Admin views and resolves report -> Admin removes poem
        Assert.Equal(HttpStatusCode.Created, (await reporterClient.PostAsJsonAsync("/api/reports", new
        {
            targetType = (int)ReportTargetType.Poem,
            targetPoemId = pubPoemId,
            reason = "Inappropriate content test"
        })).StatusCode);

        var reportsBody = await (await adminClient.GetAsync("/api/admin/reports?status=1")).Content.ReadAsStringAsync();
        using var reportsDoc = JsonDocument.Parse(reportsBody);
        var reportId = reportsDoc.RootElement.GetProperty("data").GetProperty("items")[0].GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync($"/api/admin/reports/{reportId}/resolve", new
        {
            status = (int)ReportStatus.Resolved,
            resolutionNote = "Reviewed and removed."
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await adminClient.DeleteAsync($"/api/admin/poems/{pubPoemId}")).StatusCode);

        // 4. Scenarios #13 & #14: Admin suspends writer -> writer cannot publish new poem
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PutAsJsonAsync($"/api/admin/users/{writerId}/status", new
        {
            isActive = true,
            isSuspended = true,
            suspensionReason = "Repeated violations"
        })).StatusCode);

        var blockedPublish = await writerClient.PostAsJsonAsync("/api/poems", new
        {
            title = "Attempt After Suspension",
            content = "Blocked",
            contentType = (int)ContentType.Kavita,
            language = "English",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.Forbidden, blockedPublish.StatusCode);
    }
}
