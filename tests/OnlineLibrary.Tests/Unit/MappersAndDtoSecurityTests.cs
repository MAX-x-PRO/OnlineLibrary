using System.Reflection;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Tests.Unit;

[TestClass]
public sealed class MappersAndDtoSecurityTests
{
    private static readonly string[] ForbiddenPropertyNames =
    [
        "Password",
        "PassHash",
        "Pass_Hash",
        "DeletedAt",
        "Deleted_At"
    ];

    [TestMethod]
    public void OutputDtos_DoNotExposeSensitiveOrSoftDeleteProperties()
    {
        var apiAssembly = typeof(UserMapper).Assembly;

        var outputDtoTypes = apiAssembly.GetTypes()
            .Where(t =>
                t.IsClass &&
                t.Namespace is not null &&
                t.Namespace.StartsWith("OnlineLibrary.Api.DTOs", StringComparison.Ordinal) &&
                !t.Name.EndsWith("Request", StringComparison.Ordinal) &&
                !t.Name.EndsWith("Query", StringComparison.Ordinal) &&
                !t.Name.Contains('<'))
            .ToList();

        Assert.IsNotEmpty(outputDtoTypes, "Список вихідних DTO для перевірки безпеки не може бути порожнім.");

        foreach (var dtoType in outputDtoTypes)
        {
            var properties = dtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var property in properties)
            {
                var isForbidden = ForbiddenPropertyNames.Any(forbidden =>
                    string.Equals(property.Name, forbidden, StringComparison.OrdinalIgnoreCase));

                Assert.IsFalse(
                    isForbidden,
                    $"Вихідний DTO '{dtoType.FullName}' не повинен містити службову властивість '{property.Name}'.");
            }
        }
    }

    [TestMethod]
    public void UserMapper_MapsSummaryProfileSubscriptionAndDetails()
    {
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var user = new User
        {
            Id = userId,
            Nickname = "reader_ua",
            Email = "reader@example.com",
            PassHash = "secret-hash-must-not-leak",
            Role = UserRole.Mod,
            CreatedAt = now.AddDays(-10),
            UpdatedAt = now,
            DeletedAt = now,
            Profile = new UserProfile
            {
                UserId = userId,
                Name = "Тарас",
                Surname = "Шевченко",
                Phone = "+380501112233",
                AvatarImageUrl = "https://example.com/avatar.png",
                ProfileDescription = "Люблю українську літературу",
                UpdatedAt = now
            },
            Subscription = new UserSubscription
            {
                UserId = userId,
                Plan = SubscriptionPlan.Premium,
                SubscriptionDate = now.AddMonths(-1),
                NextPay = now.AddMonths(1),
                UpdatedAt = now,
                Version = 3
            }
        };

        var summary = user.ToSummaryDto();
        Assert.AreEqual(userId, summary.Id);
        Assert.AreEqual("reader_ua", summary.Nickname);
        Assert.AreEqual("reader@example.com", summary.Email);
        Assert.AreEqual(UserRole.Mod, summary.Role);
        Assert.AreEqual(user.CreatedAt, summary.CreatedAt);

        var details = user.ToDetailsDto();
        Assert.AreEqual(userId, details.Id);
        Assert.AreEqual("reader_ua", details.Nickname);
        Assert.AreEqual(user.UpdatedAt, details.UpdatedAt);
        Assert.IsNotNull(details.Profile);
        Assert.AreEqual("Тарас", details.Profile.Name);
        Assert.AreEqual("Шевченко", details.Profile.Surname);
        Assert.AreEqual("+380501112233", details.Profile.Phone);
        Assert.IsNotNull(details.Subscription);
        Assert.AreEqual(SubscriptionPlan.Premium, details.Subscription.Plan);
        Assert.AreEqual(3, details.Subscription.Version);
    }

    [TestMethod]
    public void GenreMapper_BuildTree_BuildsThreeLevelHierarchyAndGuardsAgainstCycles()
    {
        var rootId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var grandChildId = Guid.NewGuid();

        var hierarchyRows = new List<GenreTreeRow>
        {
            new() { Id = rootId, ParentGenreId = null, Title = "Художня література", Description = "Корінь", Depth = 0 },
            new() { Id = childId, ParentGenreId = rootId, Title = "Фантастика", Description = "Рівень 1", Depth = 1 },
            new() { Id = grandChildId, ParentGenreId = childId, Title = "Кіберпанк", Description = "Рівень 2", Depth = 2 },
            new() { Id = rootId, ParentGenreId = grandChildId, Title = "Цикл", Depth = 3 }
        };

        var tree = GenreMapper.BuildTree(hierarchyRows);

        Assert.HasCount(1, tree);
        Assert.AreEqual(rootId, tree[0].Id);
        Assert.AreEqual(0, tree[0].Depth);

        Assert.HasCount(1, tree[0].Children);
        Assert.AreEqual(childId, tree[0].Children[0].Id);
        Assert.AreEqual(1, tree[0].Children[0].Depth);

        Assert.HasCount(1, tree[0].Children[0].Children);
        Assert.AreEqual(grandChildId, tree[0].Children[0].Children[0].Id);
        Assert.AreEqual(2, tree[0].Children[0].Children[0].Depth);
        Assert.IsEmpty(tree[0].Children[0].Children[0].Children);

        var cycleA = Guid.NewGuid();
        var cycleB = Guid.NewGuid();
        var mutualCycleRows = new List<GenreTreeRow>
        {
            new() { Id = cycleA, ParentGenreId = cycleB, Title = "A", Depth = 0 },
            new() { Id = cycleB, ParentGenreId = cycleA, Title = "B", Depth = 1 }
        };

        var subtree = GenreMapper.BuildTree(mutualCycleRows, rootParentId: cycleA);
        Assert.HasCount(1, subtree);
        Assert.AreEqual(cycleB, subtree[0].Id);
        Assert.HasCount(1, subtree[0].Children);
        Assert.AreEqual(cycleA, subtree[0].Children[0].Id);
        Assert.IsEmpty(subtree[0].Children[0].Children);
    }
}
