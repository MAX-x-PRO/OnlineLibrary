namespace OnlineLibrary.Api.Exceptions;

public abstract class DomainException(string message, int statusCode, string title, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}
