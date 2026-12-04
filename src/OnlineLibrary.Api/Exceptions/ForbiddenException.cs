using Microsoft.AspNetCore.Http;

namespace OnlineLibrary.Api.Exceptions;

public class ForbiddenException(string message, Exception? innerException = null)
    : DomainException(message, StatusCodes.Status403Forbidden, "Доступ заборонено", innerException);
