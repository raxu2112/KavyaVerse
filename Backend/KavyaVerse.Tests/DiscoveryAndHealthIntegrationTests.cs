using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Tests;

public class DiscoveryAndHealthIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;

    public DiscoveryAndHealthIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> LoginSeededAdminAsync()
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

    [Fact]
    public async Task Health_Endpoint_Reports_Healthy_Database_And_SeededCategories()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());

        var data = root.GetProperty("data");
        Assert.Equal("Healthy", data.GetProperty("status").GetString());
        Assert.True(data.GetProperty("databaseConnected").GetBoolean());
        Assert.True(data.GetProperty("seededCategoriesCount").GetInt32() >= 8);
    }

    [Fact]
    public async Task Seeded_Hindi_Gujarati_And_Shayari_Discovery_Endpoints_Return_Content()
    {
        var client = _factory.CreateClient();

        var categoriesRes = await client.GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.OK, categoriesRes.StatusCode);
        using var catDoc = JsonDocument.Parse(await categoriesRes.Content.ReadAsStringAsync());
        Assert.True(catDoc.RootElement.GetProperty("data").GetArrayLength() >= 8);

        var homeRes = await client.GetAsync("/api/poems/home");
        Assert.Equal(HttpStatusCode.OK, homeRes.StatusCode);

        var hindiRes = await client.GetAsync("/api/poems?language=Hindi");
        Assert.Equal(HttpStatusCode.OK, hindiRes.StatusCode);
        using var hindiDoc = JsonDocument.Parse(await hindiRes.Content.ReadAsStringAsync());
        Assert.True(hindiDoc.RootElement.GetProperty("data").GetProperty("totalCount").GetInt32() >= 1);

        var gujaratiRes = await client.GetAsync("/api/poems?language=Gujarati");
        Assert.Equal(HttpStatusCode.OK, gujaratiRes.StatusCode);
        using var gujDoc = JsonDocument.Parse(await gujaratiRes.Content.ReadAsStringAsync());
        Assert.True(gujDoc.RootElement.GetProperty("data").GetProperty("totalCount").GetInt32() >= 1);

        var shayariRes = await client.GetAsync($"/api/poems?contentType={(int)ContentType.Shayari}");
        Assert.Equal(HttpStatusCode.OK, shayariRes.StatusCode);
        using var shayariDoc = JsonDocument.Parse(await shayariRes.Content.ReadAsStringAsync());
        Assert.True(shayariDoc.RootElement.GetProperty("data").GetProperty("totalCount").GetInt32() >= 3);

        var tagsRes = await client.GetAsync("/api/categories/tags");
        Assert.Equal(HttpStatusCode.OK, tagsRes.StatusCode);

        var writersRes = await client.GetAsync("/api/users/writers");
        Assert.Equal(HttpStatusCode.OK, writersRes.StatusCode);
    }

    [Fact]
    public async Task Contact_Submission_Enforces_Validation_And_Persists_Valid_Inquiry()
    {
        var client = _factory.CreateClient();

        var invalidRes = await client.PostAsJsonAsync("/api/contact", new
        {
            name = "Visitor",
            email = "not-an-email",
            subject = "Hi",
            message = "Short"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        var validRes = await client.PostAsJsonAsync("/api/contact", new
        {
            name = "Kavi Mitr",
            email = "mitr@kavyaverse.test",
            subject = "Publishing Inquiry",
            message = "Requesting details about submitting Gujarati ghazals to KavyaVerse."
        });
        Assert.Equal(HttpStatusCode.Created, validRes.StatusCode);
    }

    [Fact]
    public async Task Admin_Can_Publish_Gujarati_Shayari_And_View_WriterDashboard()
    {
        var adminClient = await LoginSeededAdminAsync();
        var anonClient = _factory.CreateClient();

        var catRes = await anonClient.GetAsync("/api/categories");
        using var catDoc = JsonDocument.Parse(await catRes.Content.ReadAsStringAsync());
        var categoryId = catDoc.RootElement.GetProperty("data")[0].GetProperty("id").GetInt32();

        var createRes = await adminClient.PostAsJsonAsync("/api/poems", new
        {
            title = "ઝરૂખે ચાંદની શાયરી",
            shortDescription = "સાંજની હળવી ગુજરાતી શાયરી.",
            content = "સાંજના આકાશમાં ચમકતો તારો,\nકાગળ પર ઉતર્યો છે શબ્દ અમારો.",
            contentType = (int)ContentType.Shayari,
            language = "Gujarati",
            categoryId,
            visibility = (int)PoemVisibility.Public,
            publishImmediately = true,
            allowComments = true,
            tags = new[] { "gujarati", "shayari" }
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var createdDoc = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        var slug = createdDoc.RootElement.GetProperty("data").GetProperty("slug").GetString()!;

        var publicRead = await anonClient.GetAsync($"/api/poems/slug/{slug}");
        Assert.Equal(HttpStatusCode.OK, publicRead.StatusCode);
        Assert.Contains("સાંજના આકાશમાં ચમકતો તારો", await publicRead.Content.ReadAsStringAsync());

        var dashRes = await adminClient.GetAsync("/api/dashboard/writer");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);
        using var dashDoc = JsonDocument.Parse(await dashRes.Content.ReadAsStringAsync());
        Assert.True(dashDoc.RootElement.GetProperty("data").GetProperty("totalPoems").GetInt32() >= 1);
    }
}
