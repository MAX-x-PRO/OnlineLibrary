using OnlineLibrary.Api.DTOs.Common;
using OnlineLibrary.Api.DTOs.Rates;
using OnlineLibrary.Api.Models.Enums;

namespace OnlineLibrary.Api.Services;

public interface IRateService
{
    Task<PagedResult<RateDto>> GetApprovedByBookAsync(
        string isbn,
        BookRatesQuery query,
        CancellationToken cancellationToken = default);

    Task<PagedResult<RateDto>> GetByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResult<RateDto>> GetModerationQueueAsync(
        Guid moderatorUserId,
        RateStatus status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<RateDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RateDto> CreateAsync(CreateRateRequest request, CancellationToken cancellationToken = default);

    Task<RateDto> UpdateAsync(Guid id, UpdateRateRequest request, CancellationToken cancellationToken = default);

    Task<RateDto> ModerateAsync(Guid id, ModerateRateRequest request, CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken = default);
}
