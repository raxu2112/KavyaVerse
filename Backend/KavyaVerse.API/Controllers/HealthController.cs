using KavyaVerse.Application.Common;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;

    public HealthController(KavyaVerseDbContext dbContext, IWebHostEnvironment environment)
    {
        _dbContext = dbContext;
        _environment = environment;
    }

    /// <summary>
    /// Verifies API availability and SQL Server database connectivity.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
        var categoriesCount = canConnect ? await _dbContext.Categories.CountAsync(cancellationToken) : 0;

        var data = new
        {
            status = canConnect ? "Healthy" : "Degraded",
            environment = _environment.EnvironmentName,
            databaseConnected = canConnect,
            seededCategoriesCount = categoriesCount,
            utcTime = DateTime.UtcNow
        };

        if (!canConnect)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                ApiResponse<object>.Fail("Database connection check failed.", new[] { "SQL Server unreachable" }));
        }

        return Ok(ApiResponse<object>.Ok(data, "KavyaVerse API is running."));
    }
}
