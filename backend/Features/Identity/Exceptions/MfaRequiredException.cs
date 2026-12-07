namespace Tersivanta.Api.Features.Identity.Exceptions;

public sealed class MfaRequiredException(string message) : Exception(message);
