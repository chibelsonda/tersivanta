using System.Net;

namespace Tersivanta.Api.Common.Exceptions;

public sealed class RequestValidationException(IDictionary<string, string[]> errors)
    : AppException("The request payload is invalid.", HttpStatusCode.UnprocessableEntity, errors);
