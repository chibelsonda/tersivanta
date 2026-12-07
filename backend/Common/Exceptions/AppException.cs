using System.Net;

namespace Tersivanta.Api.Common.Exceptions;

public abstract class AppException(string message, HttpStatusCode statusCode, object? errors = null) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public object? Errors { get; } = errors;
}
