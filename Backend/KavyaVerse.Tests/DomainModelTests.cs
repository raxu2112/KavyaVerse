using KavyaVerse.Application.Common;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Tests;

public class DomainModelTests
{
    [Fact]
    public void ApiResponse_Ok_SetsSuccessAndData()
    {
        var response = ApiResponse<string>.Ok("hello", "Done");
        Assert.True(response.Success);
        Assert.Equal("hello", response.Data);
        Assert.Equal("Done", response.Message);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void DbContext_ModelBuildsWithoutCascadeOrConfigurationErrors()
    {
        var options = new DbContextOptionsBuilder<KavyaVerseDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=KavyaVerseModelTest;Trusted_Connection=True;")
            .Options;

        using var context = new KavyaVerseDbContext(options);
        var entityTypes = context.Model.GetEntityTypes().Select(e => e.ClrType.Name).ToList();

        Assert.Contains("Poem", entityTypes);
        Assert.Contains("PoemAccessRequest", entityTypes);
        Assert.Contains("PoemAccessGrant", entityTypes);
        Assert.Contains("UploadedFile", entityTypes);
        Assert.Contains("ActivityLog", entityTypes);
    }
}
