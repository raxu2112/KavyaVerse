using System.Text.Json;
using FluentValidation;
using KavyaVerse.Application.Common;
using KavyaVerse.Core.Exceptions;

namespace KavyaVerse.API.Middleware;

/// <summary>
/// Converts unhandled and domain exceptions into consistent JSON ApiResponse envelopes.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = StatusCodes.Status500InternalServerError;
        var message = "An unexpected error occurred.";
        object? dataPayload = null;
        IReadOnlyList<string> errors = Array.Empty<string>();

        switch (exception)
        {
            case AppException appEx:
                statusCode = appEx.StatusCode;
                message = appEx.Message;
                dataPayload = appEx.Metadata;
                break;

            case ValidationException validationEx:
                statusCode = StatusCodes.Status400BadRequest;
                message = "One or more validation errors occurred.";
                errors = validationEx.Errors.Select(e => e.ErrorMessage).Distinct().ToList();
                break;

            default:
                _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                    context.Request.Method, context.Request.Path);
                if (_environment.IsDevelopment())
                {
                    errors = new[] { exception.Message };
                }
                break;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = new ApiResponse<object>
        {
            Success = false,
            Message = message,
            Data = dataPayload,
            Errors = errors
        };
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
