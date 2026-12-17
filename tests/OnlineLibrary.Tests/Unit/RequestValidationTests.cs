using System.ComponentModel.DataAnnotations;
using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.DTOs.Users;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Tests.Unit;

[TestClass]
public sealed class RequestValidationTests
{
    private static (bool IsValid, List<ValidationResult> Results) Validate(object model)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model);
        var isValid = Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        return (isValid, results);
    }

    [TestMethod]
    public void RegisterUserRequest_ValidatesDataAnnotations()
    {
        var valid = new RegisterUserRequest
        {
            Nickname = "reader_01",
            Email = "reader01@example.com",
            Password = "Str0ngPassword!",
            Phone = "+380501234567",
            Plan = SubscriptionPlan.Basic,
            DurationMonths = 12
        };

        var (isValid, results) = Validate(valid);
        Assert.IsTrue(isValid);
        Assert.IsEmpty(results);

        var invalid = new RegisterUserRequest
        {
            Nickname = "ab",
            Email = "not-an-email",
            Password = "short",
            Phone = new string('1', 21),
            DurationMonths = 25
        };

        var (isInvalidValid, invalidResults) = Validate(invalid);
        Assert.IsFalse(isInvalidValid);
        Assert.IsTrue(invalidResults.Any(r => r.MemberNames.Contains(nameof(RegisterUserRequest.Nickname))));
        Assert.IsTrue(invalidResults.Any(r => r.MemberNames.Contains(nameof(RegisterUserRequest.Email))));
        Assert.IsTrue(invalidResults.Any(r => r.MemberNames.Contains(nameof(RegisterUserRequest.Password))));
        Assert.IsTrue(invalidResults.Any(r => r.MemberNames.Contains(nameof(RegisterUserRequest.Phone))));
        Assert.IsTrue(invalidResults.Any(r => r.MemberNames.Contains(nameof(RegisterUserRequest.DurationMonths))));
    }

    [TestMethod]
    public void CreateAndUpdateBookRequests_ValidateDataAnnotations()
    {
        var authorId = Guid.NewGuid();
        var genreId = Guid.NewGuid();

        var validCreate = new CreateBookRequest
        {
            ActorUserId = authorId,
            Isbn = "978-966-01-0001-1",
            Title = "Кобзар",
            Pages = 350,
            AuthorIds = [authorId],
            GenreIds = [genreId]
        };

        Assert.IsTrue(Validate(validCreate).IsValid);

        var invalidCreate = new CreateBookRequest
        {
            ActorUserId = authorId,
            Isbn = "123",
            Title = string.Empty,
            Pages = 0,
            AuthorIds = [],
            GenreIds = []
        };

        var (createValid, createResults) = Validate(invalidCreate);
        Assert.IsFalse(createValid);
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateBookRequest.Isbn))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateBookRequest.Title))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateBookRequest.Pages))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateBookRequest.AuthorIds))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateBookRequest.GenreIds))));

        var validUpdate = new UpdateBookRequest
        {
            ActorUserId = authorId,
            ExpectedVersion = 1,
            Title = "Кобзар (оновлене видання)",
            Pages = 400,
            AuthorIds = [authorId],
            GenreIds = [genreId]
        };

        Assert.IsTrue(Validate(validUpdate).IsValid);

        var invalidUpdate = new UpdateBookRequest
        {
            ActorUserId = authorId,
            ExpectedVersion = 0,
            Title = string.Empty,
            Pages = 50_001,
            AuthorIds = [],
            GenreIds = []
        };

        var (updateValid, updateResults) = Validate(invalidUpdate);
        Assert.IsFalse(updateValid);
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateBookRequest.ExpectedVersion))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateBookRequest.Title))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateBookRequest.Pages))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateBookRequest.AuthorIds))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateBookRequest.GenreIds))));
    }

    [TestMethod]
    public void CreateAndUpdateRateRequests_ValidateDataAnnotations()
    {
        var userId = Guid.NewGuid();

        var validCreate = new CreateRateRequest
        {
            ActorUserId = userId,
            BookIsbn = "978-966-01-0001-1",
            Type = RateType.Review,
            Text = "Дуже сильний твір.",
            Rating = 5
        };

        Assert.IsTrue(Validate(validCreate).IsValid);

        var invalidCreate = new CreateRateRequest
        {
            ActorUserId = userId,
            BookIsbn = "12345",
            Text = new string('a', 10_001),
            Rating = 6
        };

        var (createValid, createResults) = Validate(invalidCreate);
        Assert.IsFalse(createValid);
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateRateRequest.BookIsbn))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateRateRequest.Text))));
        Assert.IsTrue(createResults.Any(r => r.MemberNames.Contains(nameof(CreateRateRequest.Rating))));

        var validUpdate = new UpdateRateRequest
        {
            ActorUserId = userId,
            ExpectedVersion = 2,
            Text = "Оновлений відгук.",
            Rating = 4
        };

        Assert.IsTrue(Validate(validUpdate).IsValid);

        var invalidUpdate = new UpdateRateRequest
        {
            ActorUserId = userId,
            ExpectedVersion = 0,
            Text = new string('b', 10_001),
            Rating = 0
        };

        var (updateValid, updateResults) = Validate(invalidUpdate);
        Assert.IsFalse(updateValid);
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateRateRequest.ExpectedVersion))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateRateRequest.Text))));
        Assert.IsTrue(updateResults.Any(r => r.MemberNames.Contains(nameof(UpdateRateRequest.Rating))));
    }

    [TestMethod]
    public void UpdateUserSubscriptionRequest_ValidatesDataAnnotations()
    {
        var valid = new UpdateUserSubscriptionRequest
        {
            ActorUserId = Guid.NewGuid(),
            Plan = SubscriptionPlan.Premium,
            DurationMonths = 6
        };

        Assert.IsTrue(Validate(valid).IsValid);

        var invalidZero = new UpdateUserSubscriptionRequest
        {
            ActorUserId = Guid.NewGuid(),
            Plan = SubscriptionPlan.Premium,
            DurationMonths = 0
        };

        var (zeroValid, zeroResults) = Validate(invalidZero);
        Assert.IsFalse(zeroValid);
        Assert.IsTrue(zeroResults.Any(r => r.MemberNames.Contains(nameof(UpdateUserSubscriptionRequest.DurationMonths))));

        var invalidTooLong = new UpdateUserSubscriptionRequest
        {
            ActorUserId = Guid.NewGuid(),
            Plan = SubscriptionPlan.Basic,
            DurationMonths = 25
        };

        var (tooLongValid, tooLongResults) = Validate(invalidTooLong);
        Assert.IsFalse(tooLongValid);
        Assert.IsTrue(tooLongResults.Any(r => r.MemberNames.Contains(nameof(UpdateUserSubscriptionRequest.DurationMonths))));
    }
}
