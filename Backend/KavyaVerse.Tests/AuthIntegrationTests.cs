using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KavyaVerse.Core.Entities;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KavyaVerse.Tests;

public class KavyaVerseApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbName = $"KavyaVerseTest_{Guid.NewGuid():N}";
    public string ConnectionString =>
        $"Server=(localdb)\\MSSQLLocalDB;Database={_dbName};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("JwtSettings:Issuer", "KavyaVerse.Tests");
        builder.UseSetting("JwtSettings:Audience", "KavyaVerse.Tests.Client");
        builder.UseSetting("JwtSettings:SecretKey", "KavyaVerseTestSuperSecretKeyMinimum32Chars!");
        builder.UseSetting("SeedAdmin:Enabled", "true");
        builder.UseSetting("SeedAdmin:Email", "testadmin@kavyaverse.local");
        builder.UseSetting("SeedAdmin:Username", "testadmin");
        builder.UseSetting("SeedAdmin:FullName", "Test Admin");
        builder.UseSetting("SeedAdmin:Password", "AdminPass@123");
        builder.UseSetting("StorageSettings:UploadRootPath", Path.Combine(Path.GetTempPath(), $"kavyaverse_test_uploads_{_dbName}"));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KavyaVerseDbContext>();
        var currentDbName = db.Database.GetDbConnection().Database;
        if (currentDbName.StartsWith("KavyaVerseTest_", StringComparison.OrdinalIgnoreCase))
        {
            await db.Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync();
    }
}

public class AuthIntegrationTests : IClassFixture<KavyaVerseApiFactory>
{
    private readonly KavyaVerseApiFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AuthIntegrationTests(KavyaVerseApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Login_Refresh_Logout_Workflow_Works_And_Protects_RefreshToken()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        using var regForm = new MultipartFormDataContent
        {
            { new StringContent("Meera Joshi"), "FullName" },
            { new StringContent("meera_poet"), "Username" },
            { new StringContent("meera@kavyaverse.test"), "Email" },
            { new StringContent("Writer@1234"), "Password" },
            { new StringContent("Writer@1234"), "ConfirmPassword" },
            { new StringContent("Gujarati and Hindi poetry enthusiast."), "Bio" }
        };

        var regResponse = await client.PostAsync("/api/auth/register", regForm);
        Assert.Equal(HttpStatusCode.Created, regResponse.StatusCode);

        var regJson = await regResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("refreshToken", regJson, StringComparison.OrdinalIgnoreCase);

        var setCookie = regResponse.Headers.GetValues("Set-Cookie").FirstOrDefault(c => c.StartsWith("kavyaverse_rt="));
        Assert.NotNull(setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        // Login with username and verify /api/auth/me
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = "meera_poet",
            password = "Writer@1234"
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        using var loginDoc = JsonDocument.Parse(await loginRes.Content.ReadAsStringAsync());
        var accessToken = loginDoc.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var meRes = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);

        // Refresh token rotation
        var refreshRes = await client.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);

        // Logout revokes token; subsequent refresh must fail with 401
        var logoutRes = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutRes.StatusCode);

        var postLogoutRefresh = await client.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, postLogoutRefresh.StatusCode);
    }

    [Fact]
    public async Task InvalidLogin_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = "testadmin@kavyaverse.local",
            password = "WrongPassword!99"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminRoute_BlocksAnonymousAndRegularUser_AllowsAdmin()
    {
        var anonClient = _factory.CreateClient();
        var anonRes = await anonClient.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

        // Register regular user
        var userClient = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Kabir Sharma"), "FullName" },
            { new StringContent("kabir_writer"), "Username" },
            { new StringContent("kabir@kavyaverse.test"), "Email" },
            { new StringContent("Kabir@1234"), "Password" },
            { new StringContent("Kabir@1234"), "ConfirmPassword" }
        };
        var regRes = await userClient.PostAsync("/api/auth/register", form);
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        using var regDoc = JsonDocument.Parse(await regRes.Content.ReadAsStringAsync());
        var userToken = regDoc.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);

        var userAdminAttempt = await userClient.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, userAdminAttempt.StatusCode);

        // Seeded admin login
        var adminClient = _factory.CreateClient();
        var adminLogin = await adminClient.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = "testadmin@kavyaverse.local",
            password = "AdminPass@123"
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        using var adminDoc = JsonDocument.Parse(await adminLogin.Content.ReadAsStringAsync());
        var adminToken = adminDoc.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var adminRes = await adminClient.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, adminRes.StatusCode);
    }

    [Fact]
    public async Task SuspendedUser_CannotLogin_Or_UpdateProfileWithExistingToken()
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("Suspended Writer"), "FullName" },
            { new StringContent("susp_writer"), "Username" },
            { new StringContent("susp@kavyaverse.test"), "Email" },
            { new StringContent("Writer@1234"), "Password" },
            { new StringContent("Writer@1234"), "ConfirmPassword" }
        };
        var regRes = await client.PostAsync("/api/auth/register", form);
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        using var doc = JsonDocument.Parse(await regRes.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Suspend user directly in DB
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KavyaVerseDbContext>();
            var user = await db.Users.FirstAsync(u => u.UserName == "susp_writer");
            user.IsSuspended = true;
            user.SuspensionReason = "Policy violation test";
            await db.SaveChangesAsync();
        }

        // Existing token must be blocked on protected write action
        using var updateForm = new MultipartFormDataContent
        {
            { new StringContent("Updated Name"), "FullName" }
        };
        var updateRes = await client.PutAsync("/api/users/profile", updateForm);
        Assert.Equal(HttpStatusCode.Forbidden, updateRes.StatusCode);

        // Login must also return 403 Forbidden
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            emailOrUsername = "susp_writer",
            password = "Writer@1234"
        });
        Assert.Equal(HttpStatusCode.Forbidden, loginRes.StatusCode);
    }
}
