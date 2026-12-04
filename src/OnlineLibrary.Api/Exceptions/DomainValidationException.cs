using Microsoft.AspNetCore.Http;

namespace OnlineLibrary.Api.Exceptions;

public class DomainValidationException : DomainException
{
    public IDictionary<string, string[]>? Errors { get; }

    public DomainValidationException(string message, IDictionary<string, string[]>? errors = null, Exception? innerException = null)
        : base(message, StatusCodes.Status400BadRequest, "Помилка валідації даних", innerException)
    {
        Errors = errors;
    }
}
