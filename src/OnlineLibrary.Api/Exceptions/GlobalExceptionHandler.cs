using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace OnlineLibrary.Api.Exceptions;

public class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, errors) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Непередбачена помилка під час обробки запиту {Method} {Path}.",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning("Оброблено виняток {ExceptionType} ({StatusCode}) для {Method} {Path}: {Message}",
                exception.GetType().Name, statusCode, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        if (errors is { Count: > 0 })
        {
            problemDetails.Extensions["errors"] = errors;
        }

        httpContext.Response.StatusCode = statusCode;

        var written = await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });

        if (!written)
        {
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        }

        return true;
    }

    private (int StatusCode, string Title, string Detail, IDictionary<string, string[]>? Errors) MapException(Exception exception)
    {
        if (exception is DomainValidationException validationException)
        {
            return (validationException.StatusCode, validationException.Title, validationException.Message, validationException.Errors);
        }

        if (exception is DomainException domainException)
        {
            return (domainException.StatusCode, domainException.Title, domainException.Message, null);
        }

        if (exception is DbUpdateConcurrencyException)
        {
            return (
                StatusCodes.Status409Conflict,
                "Конфлікт версій запису",
                "Запис було змінено або видалено іншим запитом. Оновіть дані та повторіть спробу з актуальною версією.",
                null
            );
        }

        var postgresException = FindPostgresException(exception);
        if (postgresException is not null)
        {
            return MapPostgresException(postgresException);
        }

        var serverDetail = environment.IsDevelopment()
            ? exception.Message
            : "Сталася непередбачена помилка під час обробки запиту.";

        return (
            StatusCodes.Status500InternalServerError,
            "Внутрішня помилка сервера",
            serverDetail,
            null
        );
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        var current = exception;
        while (current is not null)
        {
            if (current is PostgresException pgEx)
            {
                return pgEx;
            }

            current = current.InnerException;
        }

        return null;
    }

    private static (int StatusCode, string Title, string Detail, IDictionary<string, string[]>? Errors) MapPostgresException(PostgresException pgEx)
    {
        return pgEx.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => (
                StatusCodes.Status409Conflict,
                "Порушення унікальності даних",
                MapUniqueConstraintMessage(pgEx.ConstraintName),
                null
            ),
            PostgresErrorCodes.ForeignKeyViolation => (
                StatusCodes.Status400BadRequest,
                "Помилка зв'язаних даних",
                "Пов'язаний запис не існує або операція порушує цілісність зовнішніх ключів.",
                null
            ),
            PostgresErrorCodes.CheckViolation => (
                StatusCodes.Status400BadRequest,
                "Порушення обмежень даних",
                string.IsNullOrWhiteSpace(pgEx.ConstraintName)
                    ? "Передані дані не відповідають обмеженням бази даних."
                    : $"Передані дані порушують обмеження цілісності '{pgEx.ConstraintName}'.",
                null
            ),
            PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected => (
                StatusCodes.Status409Conflict,
                "Конфлікт конкурентної транзакції",
                "Транзакцію скасовано через конкурентне блокування. Повторіть запит.",
                null
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Помилка бази даних",
                "Не вдалося виконати операцію в базі даних.",
                null
            )
        };
    }

    private static string MapUniqueConstraintMessage(string? constraintName) => constraintName switch
    {
        "uq_rate_active_review" => "Користувач вже має активну рецензію на цю книгу.",
        "uq_users_email" => "Користувач із такою електронною поштою вже існує.",
        "uq_users_nickname" => "Користувач із таким нікнеймом вже існує.",
        "uq_user_profile_phone" => "Цей номер телефону вже використовується іншим користувачем.",
        "uq_book_title" => "Книга з такою назвою вже існує в каталозі.",
        "uq_genre_root_title" or "uq_genre_child_title" => "Жанр із такою назвою вже існує на цьому рівні ієрархії.",
        "uq_shelf_user_title" or "uq_shelf_system_title" => "Полиця з такою назвою вже існує.",
        "uq_book_author" => "Цей автор уже прив'язаний до вказаної книги.",
        "uq_book_genre" => "Цей жанр уже призначено вказаній книзі.",
        "uq_book_on_shelf" => "Ця книга вже додана на вказану полицю.",
        "uq_user_subscription" => "Підписка на цього автора вже оформлена.",
        "uq_genre_subscription" => "Підписка на цей жанр вже оформлена.",
        _ => "Запис із такими унікальними даними вже існує."
    };
}
