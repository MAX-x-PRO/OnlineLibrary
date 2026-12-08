using OnlineLibrary.Api.DTOs.Books;
using OnlineLibrary.Api.DTOs.Common;

namespace OnlineLibrary.Api.Services;

public interface IBookService
{
    Task<PagedResult<BookSummaryDto>> GetCatalogAsync(BookCatalogQuery query, CancellationToken cancellationToken = default);
    Task<BookDetailsDto> GetByIsbnAsync(string isbn, CancellationToken cancellationToken = default);
    Task<BookDetailsDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);
    Task<BookDetailsDto> UpdateAsync(string isbn, UpdateBookRequest request, CancellationToken cancellationToken = default);
    Task<BookDetailsDto> ChangeStatusAsync(string isbn, ChangeBookStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(string isbn, Guid actorUserId, CancellationToken cancellationToken = default);
}
