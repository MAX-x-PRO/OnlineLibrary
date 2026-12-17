using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using OnlineLibrary.Api.Exceptions;

namespace OnlineLibrary.Tests.Unit;

[TestClass]
public sealed class GlobalExceptionHandlerTests
{
    [TestMethod]
    public async Task TryHandleAsync_MapsDomainExceptionsAndConcurrencyExceptionToExpectedStatusCodes()
    {
        var cases = new (Exception Exception, int ExpectedStatus)[]
        {
            (new DomainValidationException("Некоректні дані", new Dictionary<string, string[]> { ["field"] = ["err"] }), StatusCodes.Status400BadRequest),
            (new ForbiddenException("Заборонено"), StatusCodes.Status403Forbidden),
            (new NotFoundException("Не знайдено"), StatusCodes.Status404NotFound),
            (new ConflictException("Конфлікт"), StatusCodes.Status409Conflict),
            (new DbUpdateConcurrencyException("Конфлікт версій"), StatusCodes.Status409Conflict)
        };

        foreach (var (exception, expectedStatus) in cases)
        {
            var problemService = new CapturingProblemDetailsService();
            var handler = CreateHandler(problemService, Environments.Production);
            var httpContext = CreateHttpContext();

            var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

            Assert.IsTrue(handled);
            Assert.AreEqual(expectedStatus, httpContext.Response.StatusCode);
            Assert.IsNotNull(problemService.CapturedContext);
            Assert.AreEqual(expectedStatus, problemService.CapturedContext.ProblemDetails.Status);

            if (exception is DomainValidationException)
            {
                Assert.IsTrue(problemService.CapturedContext.ProblemDetails.Extensions.ContainsKey("errors"));
            }
        }
    }

    [TestMethod]
    public async Task TryHandleAsync_MapsPostgresUniqueViolationForActiveReviewTo409()
    {
        var problemService = new CapturingProblemDetailsService();
        var handler = CreateHandler(problemService, Environments.Production);
        var httpContext = CreateHttpContext();
        var pgException = CreatePostgresException(PostgresErrorCodes.UniqueViolation, "uq_rate_active_review");

        var handled = await handler.TryHandleAsync(httpContext, pgException, CancellationToken.None);

        Assert.IsTrue(handled);
        Assert.AreEqual(StatusCodes.Status409Conflict, httpContext.Response.StatusCode);
        Assert.IsNotNull(problemService.CapturedContext);
        Assert.AreEqual(StatusCodes.Status409Conflict, problemService.CapturedContext.ProblemDetails.Status);
        Assert.AreEqual(
            "Користувач вже має активну рецензію на цю книгу.",
            problemService.CapturedContext.ProblemDetails.Detail);
    }

    [TestMethod]
    public async Task TryHandleAsync_MapsPostgresForeignKeyAndCheckViolationsTo400()
    {
        var fkProblemService = new CapturingProblemDetailsService();
        var fkHandler = CreateHandler(fkProblemService, Environments.Production);
        var fkContext = CreateHttpContext();
        var fkException = CreatePostgresException(PostgresErrorCodes.ForeignKeyViolation, "fk_rate_book");

        Assert.IsTrue(await fkHandler.TryHandleAsync(fkContext, fkException, CancellationToken.None));
        Assert.AreEqual(StatusCodes.Status400BadRequest, fkContext.Response.StatusCode);
        Assert.IsNotNull(fkProblemService.CapturedContext);
        Assert.AreEqual(StatusCodes.Status400BadRequest, fkProblemService.CapturedContext.ProblemDetails.Status);

        var checkProblemService = new CapturingProblemDetailsService();
        var checkHandler = CreateHandler(checkProblemService, Environments.Production);
        var checkContext = CreateHttpContext();
        var checkException = CreatePostgresException(PostgresErrorCodes.CheckViolation, "chk_rate_rating");

        Assert.IsTrue(await checkHandler.TryHandleAsync(checkContext, checkException, CancellationToken.None));
        Assert.AreEqual(StatusCodes.Status400BadRequest, checkContext.Response.StatusCode);
        Assert.IsNotNull(checkProblemService.CapturedContext);
        Assert.AreEqual(StatusCodes.Status400BadRequest, checkProblemService.CapturedContext.ProblemDetails.Status);
        Assert.Contains("chk_rate_rating", checkProblemService.CapturedContext.ProblemDetails.Detail ?? string.Empty);
    }

    [TestMethod]
    public async Task TryHandleAsync_UnexpectedException_HidesDetailInProductionAndShowsInDevelopment()
    {
        const string secretMessage = "Внутрішній секрет з'єднання з БД";
        var exception = new InvalidOperationException(secretMessage);

        var prodService = new CapturingProblemDetailsService();
        var prodHandler = CreateHandler(prodService, Environments.Production);
        var prodContext = CreateHttpContext();

        Assert.IsTrue(await prodHandler.TryHandleAsync(prodContext, exception, CancellationToken.None));
        Assert.AreEqual(StatusCodes.Status500InternalServerError, prodContext.Response.StatusCode);
        Assert.IsNotNull(prodService.CapturedContext);
        Assert.DoesNotContain(secretMessage, prodService.CapturedContext.ProblemDetails.Detail ?? string.Empty);

        var devService = new CapturingProblemDetailsService();
        var devHandler = CreateHandler(devService, Environments.Development);
        var devContext = CreateHttpContext();

        Assert.IsTrue(await devHandler.TryHandleAsync(devContext, exception, CancellationToken.None));
        Assert.AreEqual(StatusCodes.Status500InternalServerError, devContext.Response.StatusCode);
        Assert.IsNotNull(devService.CapturedContext);
        Assert.AreEqual(secretMessage, devService.CapturedContext.ProblemDetails.Detail);
    }

    private static GlobalExceptionHandler CreateHandler(
        CapturingProblemDetailsService problemService,
        string environmentName) =>
        new(problemService, new FakeHostEnvironment(environmentName), NullLogger<GlobalExceptionHandler>.Instance);

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static PostgresException CreatePostgresException(string sqlState, string? constraintName) =>
        new(
            "PostgreSQL error", // messageText
            "ERROR",            // severity
            "ERROR",            // invariantSeverity
            sqlState,           // sqlState
            null,               // detail
            null,               // hint
            0,                  // position
            0,                  // internalPosition
            null,               // internalQuery
            null,               // where
            null,               // schemaName
            null,               // tableName
            null,               // columnName
            null,               // dataTypeName
            constraintName,     // constraintName
            null,               // file
            null,               // line
            null);              // routine

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? CapturedContext { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            CapturedContext = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            CapturedContext = context;
            return ValueTask.FromResult(true);
        }
    }

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "OnlineLibrary.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
