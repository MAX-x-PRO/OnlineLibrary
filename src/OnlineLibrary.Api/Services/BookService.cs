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
}
