namespace KavyaVerse.Core.Exceptions;

/// <summary>
/// Base domain/application exception mapped to HTTP status codes by global middleware.
/// </summary>
public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public object? Metadata { get; }

    protected AppException(string message, int statusCode, object? metadata = null) : base(message)
    {
        StatusCode = statusCode;
        Metadata = metadata;
    }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, 404) { }
}

public class ForbiddenAccessException : AppException
{
    public ForbiddenAccessException(string message, object? metadata = null) : base(message, 403, metadata) { }
}

public class BadRequestException : AppException
{
    public BadRequestException(string message) : base(message, 400) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message) : base(message, 409) { }
}

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message, 401) { }
}
