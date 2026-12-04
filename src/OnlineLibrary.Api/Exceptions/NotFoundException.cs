using Microsoft.AspNetCore.Http;

namespace OnlineLibrary.Api.Exceptions;

public class NotFoundException(string message, Exception? innerException = null)
    : DomainException(message, StatusCodes.Status404NotFound, "Ресурс не знайдено", innerException);
