using Microsoft.AspNetCore.Http;

namespace OnlineLibrary.Api.Exceptions;

public class ConflictException(string message, Exception? innerException = null)
    : DomainException(message, StatusCodes.Status409Conflict, "Конфлікт стану ресурсу", innerException);
