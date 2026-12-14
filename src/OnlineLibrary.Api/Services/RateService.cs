using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class RateService(
    IRateRepository rateRepository,
    IActorGuard actorGuard) : IRateService
{
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "createdAt",
        "rating"
    };

    public async Task<PagedResult<RateDto>> GetApprovedByBookAsync(
        string isbn,
        BookRatesQuery query,
        CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = NormalizeAndValidateIsbn(isbn);
        ValidatePaging(query.Page, query.PageSize);

        if (query.Type.HasValue && !Enum.IsDefined(query.Type.Value))
        {
            throw new DomainValidationException("Вказано некоректний тип відгуку.");
        }

        var sortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "createdAt" : query.SortBy.Trim();
        if (!AllowedSortFields.Contains(sortBy))
        {
            throw new DomainValidationException(
                "Некоректне поле сортування. Дозволені значення: createdAt, rating.");
        }

        var sortDirection = string.IsNullOrWhiteSpace(query.SortDirection) ? "desc" : query.SortDirection.Trim();
        bool descending;
        if (string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase))
        {
            descending = true;
        }
        else if (string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase))
        {
            descending = false;
        }
        else
        {
            throw new DomainValidationException("Некоректний напрямок сортування. Дозволені значення: asc, desc.");
        }

        _ = await rateRepository.GetActiveBookAsync(normalizedIsbn, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        var (items, totalCount) = await rateRepository.GetApprovedByBookPagedAsync(
            normalizedIsbn,
            query.Type,
            sortBy,
            descending,
            query.Page,
            query.PageSize,
            cancellationToken);

        var dtoItems = await MapRatesWithNicknamesAsync(items, cancellationToken);
        return new PagedResult<RateDto>(dtoItems, query.Page, query.PageSize, totalCount);
    }

    public async Task<PagedResult<RateDto>> GetByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var user = await actorGuard.EnsureActiveUserAsync(userId, cancellationToken);
        ValidatePaging(page, pageSize);

        var (items, totalCount) = await rateRepository.GetByUserPagedAsync(
            user.Id,
            page,
            pageSize,
            cancellationToken);

        var nicknames = new Dictionary<Guid, string> { [user.Id] = user.Nickname };
        var dtoItems = items.ToDtoList(nicknames);
        return new PagedResult<RateDto>(dtoItems, page, pageSize, totalCount);
    }

    public async Task<PagedResult<RateDto>> GetModerationQueueAsync(
        Guid moderatorUserId,
        RateStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureModeratorOrAdminAsync(moderatorUserId, cancellationToken);

        if (!Enum.IsDefined(status))
        {
            throw new DomainValidationException("Вказано некоректний статус модерації.");
        }

        ValidatePaging(page, pageSize);

        var (items, totalCount) = await rateRepository.GetModerationQueuePagedAsync(
            status,
            page,
            pageSize,
            cancellationToken);

        var dtoItems = await MapRatesWithNicknamesAsync(items, cancellationToken);
        return new PagedResult<RateDto>(dtoItems, page, pageSize, totalCount);
    }

    public async Task<RateDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureValidRateId(id);

        var rate = await rateRepository.GetByIdAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        var nicknames = await rateRepository.GetUserNicknamesAsync([rate.UserId], cancellationToken);
        var nickname = nicknames.TryGetValue(rate.UserId, out var resolved) ? resolved : "unknown";
        return rate.ToDto(nickname);
    }

    public async Task<RateDto> CreateAsync(CreateRateRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);
        var normalizedIsbn = NormalizeAndValidateIsbn(request.BookIsbn);

        var book = await rateRepository.GetActiveBookAsync(normalizedIsbn, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        if (book.Status == BookStatus.Draft)
        {
            throw new ConflictException("Не можна залишати відгуки на неопубліковану чернетку книги.");
        }

        if (!Enum.IsDefined(request.Type))
        {
            throw new DomainValidationException("Вказано некоректний тип відгуку.");
        }

        var normalizedText = ValidateAndNormalizeContent(request.Type, request.Text, request.Rating);

        var initialStatus = request.Type == RateType.Comment
            ? RateStatus.Approved
            : RateStatus.Pending;

        var now = DateTimeOffset.UtcNow;
        var rate = new Rate
        {
            Id = Guid.NewGuid(),
            UserId = actor.Id,
            BookIsbn = normalizedIsbn,
            Type = request.Type,
            Status = initialStatus,
            Text = normalizedText,
            Rating = request.Rating,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null
        };

        await rateRepository.AddAsync(rate, cancellationToken);
        return rate.ToDto(actor.Nickname);
    }

    public async Task<RateDto> UpdateAsync(
        Guid id,
        UpdateRateRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);
        EnsureValidRateId(id);

        var existing = await rateRepository.GetByIdAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        if (existing.UserId != actor.Id)
        {
            throw new ForbiddenException("Редагувати відгук може лише його автор.");
        }

        var normalizedText = ValidateAndNormalizeContent(existing.Type, request.Text, request.Rating);

        if (existing.Version != request.ExpectedVersion)
        {
            throw new ConflictException(
                $"Версія відгуку '{id}' застаріла (очікувалась {request.ExpectedVersion}, поточна {existing.Version}). Оновіть дані та повторіть спробу.");
        }

        var resultingStatus = existing.Type == RateType.Review
            ? RateStatus.Pending
            : RateStatus.Approved;

        var updated = await rateRepository.UpdateContentWithOptimisticLockAsync(
            id,
            request.ExpectedVersion,
            normalizedText,
            request.Rating,
            resultingStatus,
            cancellationToken);

        return updated.ToDto(actor.Nickname);
    }

    public async Task<RateDto> ModerateAsync(
        Guid id,
        ModerateRateRequest request,
        CancellationToken cancellationToken = default)
    {
        await actorGuard.EnsureModeratorOrAdminAsync(request.ModeratorUserId, cancellationToken);
        EnsureValidRateId(id);

        if (request.NewStatus is not (RateStatus.Approved or RateStatus.Rejected))
        {
            throw new DomainValidationException("Модератор може перевести відгук лише у статус 'approved' або 'rejected'.");
        }

        var existing = await rateRepository.GetByIdAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        if (existing.Version != request.ExpectedVersion)
        {
            throw new ConflictException(
                $"Версія відгуку '{id}' застаріла (очікувалась {request.ExpectedVersion}, поточна {existing.Version}). Оновіть дані та повторіть спробу.");
        }

        if (existing.Status == request.NewStatus)
        {
            throw new ConflictException("Відгук вже має вказаний статус модерації.");
        }

        var updated = await rateRepository.ModerateWithOptimisticLockAsync(
            id,
            request.ExpectedVersion,
            request.NewStatus,
            cancellationToken);

        var nicknames = await rateRepository.GetUserNicknamesAsync([updated.UserId], cancellationToken);
        var nickname = nicknames.TryGetValue(updated.UserId, out var resolved) ? resolved : "unknown";
        return updated.ToDto(nickname);
    }

    public async Task SoftDeleteAsync(
        Guid id,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        EnsureValidRateId(id);
        var actor = await actorGuard.EnsureActiveUserAsync(actorUserId, cancellationToken);

        var existing = await rateRepository.GetByIdAsync(id, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активний відгук з ідентифікатором '{id}' не знайдено.");

        if (actor.Id != existing.UserId && actor.Role is not (UserRole.Mod or UserRole.Admin))
        {
            throw new ForbiddenException("Видаляти відгук можуть лише його автор, модератор або адміністратор.");
        }

        await rateRepository.SoftDeleteAsync(id, cancellationToken);
    }

    private async Task<IReadOnlyList<RateDto>> MapRatesWithNicknamesAsync(
        IReadOnlyList<Rate> rates,
        CancellationToken cancellationToken)
    {
        if (rates.Count == 0)
        {
            return [];
        }

        var userIds = rates.Select(r => r.UserId).Distinct().ToList();
        var nicknames = await rateRepository.GetUserNicknamesAsync(userIds, cancellationToken);
        return rates.ToDtoList(nicknames);
    }

    private static string? ValidateAndNormalizeContent(RateType type, string? rawText, int? rating)
    {
        var text = string.IsNullOrWhiteSpace(rawText) ? null : rawText.Trim();

        if (rating is < 1 or > 5)
        {
            throw new DomainValidationException("Оцінка має бути в межах від 1 до 5.");
        }

        if (type == RateType.Comment && text is null && !rating.HasValue)
        {
            throw new DomainValidationException("Коментар повинен містити текст або оцінку від 1 до 5.");
        }

        if (type == RateType.Review && (text is null || !rating.HasValue))
        {
            throw new DomainValidationException("Повноцінна рецензія повинна містити одночасно текст і оцінку від 1 до 5.");
        }

        return text;
    }

    private static void EnsureValidRateId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор відгуку не може бути порожнім.");
        }
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1)
        {
            throw new DomainValidationException("Номер сторінки має бути не меншим за 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new DomainValidationException("Розмір сторінки має бути в межах від 1 до 100.");
        }
    }

    private static string NormalizeAndValidateIsbn(string isbn)
    {
        var normalized = isbn?.Trim() ?? string.Empty;
        if (normalized.Length is < 10 or > 20)
        {
            throw new DomainValidationException("ISBN книги має містити від 10 до 20 символів.");
        }

        return normalized;
    }
}
