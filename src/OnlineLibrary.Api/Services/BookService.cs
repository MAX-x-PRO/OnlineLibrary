using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.Exceptions;
using OnlineLibrary.Api.Mappers;
using OnlineLibrary.Api.Models;
using OnlineLibrary.Api.Models.Enums;
using OnlineLibrary.Api.Repositories;

namespace OnlineLibrary.Api.Services;

public sealed class BookService(
    IBookRepository bookRepository,
    IGenreRepository genreRepository,
    IActorGuard actorGuard) : IBookService
{
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "createdAt",
        "title",
        "publicationDate",
        "pages"
    };

    public async Task<PagedResult<BookSummaryDto>> GetCatalogAsync(
        BookCatalogQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1)
        {
            throw new DomainValidationException("Номер сторінки має бути не меншим за 1.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new DomainValidationException("Розмір сторінки має бути в межах від 1 до 100.");
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new DomainValidationException("Вказано некоректний статус книги.");
        }

        if (query.SubscriptionLevel.HasValue && !Enum.IsDefined(query.SubscriptionLevel.Value))
        {
            throw new DomainValidationException("Вказано некоректний рівень підписки.");
        }

        if (query.Language.HasValue && !Enum.IsDefined(query.Language.Value))
        {
            throw new DomainValidationException("Вказано некоректну мову книги.");
        }

        if (query.AuthorId.HasValue && query.AuthorId.Value == Guid.Empty)
        {
            throw new DomainValidationException("Ідентифікатор автора не може бути порожнім.");
        }

        if (query.MinPages is <= 0)
        {
            throw new DomainValidationException("Мінімальна кількість сторінок має бути більшою за 0.");
        }

        if (query.MaxPages is <= 0)
        {
            throw new DomainValidationException("Максимальна кількість сторінок має бути більшою за 0.");
        }

        if (query.MinPages.HasValue && query.MaxPages.HasValue && query.MinPages.Value > query.MaxPages.Value)
        {
            throw new DomainValidationException("Мінімальна кількість сторінок не може перевищувати максимальну.");
        }

        if (query.PublishedFrom.HasValue && query.PublishedTo.HasValue && query.PublishedFrom.Value > query.PublishedTo.Value)
        {
            throw new DomainValidationException("Початкова дата публікації не може бути пізнішою за кінцеву.");
        }

        var sortBy = string.IsNullOrWhiteSpace(query.SortBy) ? "createdAt" : query.SortBy.Trim();
        if (!AllowedSortFields.Contains(sortBy))
        {
            throw new DomainValidationException(
                "Некоректне поле сортування. Дозволені значення: createdAt, title, publicationDate, pages.");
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

        IReadOnlyCollection<Guid>? resolvedGenreIds = null;
        if (query.GenreId.HasValue)
        {
            var genreId = query.GenreId.Value;
            if (genreId == Guid.Empty)
            {
                throw new DomainValidationException("Ідентифікатор жанру не може бути порожнім.");
            }

            if (query.IncludeSubgenres)
            {
                var subtree = await genreRepository.GetSubtreeRowsAsync(genreId, cancellationToken);
                if (subtree.Count == 0)
                {
                    throw new NotFoundException($"Жанр із ідентифікатором '{genreId}' не знайдено.");
                }

                resolvedGenreIds = subtree.Select(g => g.Id).ToList();
            }
            else
            {
                if (!await genreRepository.ExistsAsync(genreId, cancellationToken))
                {
                    throw new NotFoundException($"Жанр із ідентифікатором '{genreId}' не знайдено.");
                }

                resolvedGenreIds = [genreId];
            }
        }

        var filter = new BookCatalogFilter(
            query.Search,
            query.Status,
            query.SubscriptionLevel,
            query.Language,
            resolvedGenreIds,
            query.AuthorId,
            query.MinPages,
            query.MaxPages,
            query.PublishedFrom,
            query.PublishedTo,
            sortBy,
            descending,
            query.Page,
            query.PageSize);

        var (items, totalCount, authorNicknames) = await bookRepository.GetCatalogPagedAsync(filter, cancellationToken);
        var dtoItems = items.Select(b => b.ToSummaryDto(authorNicknames)).ToList();

        return new PagedResult<BookSummaryDto>(dtoItems, query.Page, query.PageSize, totalCount);
    }

    public async Task<BookDetailsDto> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = NormalizeAndValidateIsbn(isbn);
        return await LoadDetailsDtoAsync(normalizedIsbn, cancellationToken);
    }

    public async Task<BookDetailsDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);

        var normalizedIsbn = NormalizeAndValidateIsbn(request.Isbn);
        var normalizedTitle = NormalizeAndValidateTitle(request.Title);

        ValidateEnums(request.Status, request.SubscriptionLevel, request.Language);

        if (request.Status == BookStatus.Archived)
        {
            throw new DomainValidationException("Нову книгу не можна створити одразу в архівному статусі.");
        }

        if (request.Pages is <= 0)
        {
            throw new DomainValidationException("Кількість сторінок має бути більшою за 0.");
        }

        var distinctAuthorIds = NormalizeDistinctIds(request.AuthorIds, "автора");
        var distinctGenreIds = NormalizeDistinctIds(request.GenreIds, "жанру");

        if (actor.Role == UserRole.User && !distinctAuthorIds.Contains(actor.Id))
        {
            throw new ForbiddenException("Звичайний користувач може створювати книгу лише за власного авторства або співавторства.");
        }

        await EnsureAuthorsExistAsync(distinctAuthorIds, cancellationToken);
        await EnsureGenresExistAsync(distinctGenreIds, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var publicationDate = request.PublicationDate;
        if (request.Status == BookStatus.Published && publicationDate is null)
        {
            publicationDate = DateOnly.FromDateTime(now.UtcDateTime);
        }

        var book = new Book
        {
            Isbn = normalizedIsbn,
            Title = normalizedTitle,
            Status = request.Status,
            SubscriptionLevel = request.SubscriptionLevel,
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null,
            Version = 1
        };

        var metadata = new BookMetadata
        {
            BookIsbn = normalizedIsbn,
            Description = NormalizeOptional(request.Description),
            PublicationDate = publicationDate,
            Pages = request.Pages,
            Language = request.Language
        };

        await bookRepository.CreateWithDetailsAsync(book, metadata, distinctAuthorIds, distinctGenreIds, cancellationToken);
        return await LoadDetailsDtoAsync(normalizedIsbn, cancellationToken);
    }

    public async Task<BookDetailsDto> UpdateAsync(string isbn, UpdateBookRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = NormalizeAndValidateIsbn(isbn);
        var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);

        var existing = await bookRepository.GetByIsbnWithRelationsAsync(normalizedIsbn, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        EnsureCanManageBook(actor, existing);

        if (existing.Version != request.ExpectedVersion)
        {
            throw new ConflictException(
                $"Версія книги '{normalizedIsbn}' застаріла (очікувалась {request.ExpectedVersion}, поточна {existing.Version}). Оновіть дані та повторіть спробу.");
        }

        var normalizedTitle = NormalizeAndValidateTitle(request.Title);
        ValidateEnums(request.Status, request.SubscriptionLevel, request.Language);

        if (request.Pages is <= 0)
        {
            throw new DomainValidationException("Кількість сторінок має бути більшою за 0.");
        }

        ValidateStatusTransition(existing.Status, request.Status);

        var distinctAuthorIds = NormalizeDistinctIds(request.AuthorIds, "автора");
        var distinctGenreIds = NormalizeDistinctIds(request.GenreIds, "жанру");

        await EnsureAuthorsExistAsync(distinctAuthorIds, cancellationToken);
        await EnsureGenresExistAsync(distinctGenreIds, cancellationToken);

        var publicationDate = request.PublicationDate;
        if (request.Status == BookStatus.Published && publicationDate is null)
        {
            publicationDate = existing.Metadata?.PublicationDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        }

        var updateData = new BookUpdateData(
            normalizedTitle,
            request.Status,
            request.SubscriptionLevel,
            NormalizeOptional(request.Description),
            publicationDate,
            request.Pages,
            request.Language,
            distinctAuthorIds,
            distinctGenreIds);

        await bookRepository.UpdateWithOptimisticLockAsync(
            normalizedIsbn,
            request.ExpectedVersion,
            updateData,
            cancellationToken);

        return await LoadDetailsDtoAsync(normalizedIsbn, cancellationToken);
    }

    public async Task<BookDetailsDto> ChangeStatusAsync(
        string isbn,
        ChangeBookStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = NormalizeAndValidateIsbn(isbn);
        var actor = await actorGuard.EnsureActiveUserAsync(request.ActorUserId, cancellationToken);

        if (!Enum.IsDefined(request.NewStatus))
        {
            throw new DomainValidationException("Вказано некоректний статус книги.");
        }

        var existing = await bookRepository.GetByIsbnWithRelationsAsync(normalizedIsbn, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        EnsureCanManageBook(actor, existing);

        if (existing.Version != request.ExpectedVersion)
        {
            throw new ConflictException(
                $"Версія книги '{normalizedIsbn}' застаріла (очікувалась {request.ExpectedVersion}, поточна {existing.Version}). Оновіть дані та повторіть спробу.");
        }

        if (existing.Status == request.NewStatus)
        {
            throw new ConflictException($"Книга '{normalizedIsbn}' вже перебуває у статусі '{FormatStatus(existing.Status)}'.");
        }

        ValidateStatusTransition(existing.Status, request.NewStatus);

        DateOnly? publicationDate = null;
        if (request.NewStatus == BookStatus.Published && existing.Metadata?.PublicationDate is null)
        {
            publicationDate = DateOnly.FromDateTime(DateTime.UtcNow);
        }

        await bookRepository.ChangeStatusWithOptimisticLockAsync(
            normalizedIsbn,
            request.ExpectedVersion,
            request.NewStatus,
            publicationDate,
            cancellationToken);

        return await LoadDetailsDtoAsync(normalizedIsbn, cancellationToken);
    }

    public async Task DeleteAsync(string isbn, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var normalizedIsbn = NormalizeAndValidateIsbn(isbn);
        var actor = await actorGuard.EnsureActiveUserAsync(actorUserId, cancellationToken);

        var existing = await bookRepository.GetByIsbnWithRelationsAsync(normalizedIsbn, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{normalizedIsbn}' не знайдено.");

        EnsureCanManageBook(actor, existing);

        await bookRepository.DeleteHybridAsync(normalizedIsbn, cancellationToken);
    }

    private async Task<BookDetailsDto> LoadDetailsDtoAsync(string isbn, CancellationToken cancellationToken)
    {
        var book = await bookRepository.GetByIsbnWithRelationsAsync(isbn, asNoTracking: true, cancellationToken)
            ?? throw new NotFoundException($"Активну книгу з ISBN '{isbn}' не знайдено.");

        var authorIds = book.BookAuthors.Select(ba => ba.UserId).Distinct().ToList();
        var authorNicknames = await bookRepository.GetAuthorNicknamesAsync(authorIds, cancellationToken);
        return book.ToDetailsDto(authorNicknames);
    }

    private async Task EnsureAuthorsExistAsync(IReadOnlyCollection<Guid> authorIds, CancellationToken cancellationToken)
    {
        var existingAuthorIds = await bookRepository.GetActiveAuthorIdsAsync(authorIds, cancellationToken);
        var missingAuthorId = authorIds.FirstOrDefault(id => !existingAuthorIds.Contains(id));
        if (missingAuthorId != Guid.Empty)
        {
            throw new NotFoundException($"Активного автора з ідентифікатором '{missingAuthorId}' не знайдено.");
        }
    }

    private async Task EnsureGenresExistAsync(IReadOnlyCollection<Guid> genreIds, CancellationToken cancellationToken)
    {
        var existingGenreIds = await bookRepository.GetExistingGenreIdsAsync(genreIds, cancellationToken);
        var missingGenreId = genreIds.FirstOrDefault(id => !existingGenreIds.Contains(id));
        if (missingGenreId != Guid.Empty)
        {
            throw new NotFoundException($"Жанр із ідентифікатором '{missingGenreId}' не знайдено.");
        }
    }

    private static void EnsureCanManageBook(User actor, Book book)
    {
        var isPrivileged = actor.Role is UserRole.Mod or UserRole.Admin;
        var isAuthor = book.BookAuthors.Any(ba => ba.UserId == actor.Id);

        if (!isPrivileged && !isAuthor)
        {
            throw new ForbiddenException("Редагувати або видаляти книгу можуть лише її автори, модератори або адміністратори.");
        }
    }

    private static void ValidateStatusTransition(BookStatus current, BookStatus next)
    {
        if (current == next)
        {
            return;
        }

        switch (current, next)
        {
            case (BookStatus.Draft, BookStatus.Published):
            case (BookStatus.Published, BookStatus.Archived):
            case (BookStatus.Archived, BookStatus.Published):
                return;
            case (BookStatus.Published, BookStatus.Draft):
                throw new ConflictException("Опубліковану книгу не можна повернути у статус чернетки; використайте архівацію.");
            case (BookStatus.Archived, BookStatus.Draft):
                throw new ConflictException("Архівовану книгу не можна повернути у статус чернетки.");
            case (BookStatus.Draft, BookStatus.Archived):
                throw new ConflictException("Неопубліковану чернетку не можна архівувати без попередньої публікації.");
            default:
                throw new ConflictException($"Перехід статусу книги з '{FormatStatus(current)}' у '{FormatStatus(next)}' заборонено.");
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

    private static string NormalizeAndValidateTitle(string title)
    {
        var normalized = title?.Trim() ?? string.Empty;
        if (normalized.Length is < 1 or > 255)
        {
            throw new DomainValidationException("Назва книги має містити від 1 до 255 символів.");
        }

        return normalized;
    }

    private static void ValidateEnums(BookStatus status, SubscriptionLevel subscriptionLevel, BookLanguage language)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainValidationException("Вказано некоректний статус книги.");
        }

        if (!Enum.IsDefined(subscriptionLevel))
        {
            throw new DomainValidationException("Вказано некоректний рівень підписки.");
        }

        if (!Enum.IsDefined(language))
        {
            throw new DomainValidationException("Вказано некоректну мову книги.");
        }
    }

    private static List<Guid> NormalizeDistinctIds(IReadOnlyList<Guid>? ids, string entityLabelGenitive)
    {
        if (ids is null || ids.Count == 0)
        {
            throw new DomainValidationException($"Потрібно вказати щонайменше одного {entityLabelGenitive}.");
        }

        if (ids.Any(id => id == Guid.Empty))
        {
            throw new DomainValidationException($"Ідентифікатор {entityLabelGenitive} не може бути порожнім.");
        }

        return ids.Distinct().ToList();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string FormatStatus(BookStatus status) => status switch
    {
        BookStatus.Draft => "draft",
        BookStatus.Published => "published",
        BookStatus.Archived => "archived",
        _ => status.ToString().ToLowerInvariant()
    };
}
