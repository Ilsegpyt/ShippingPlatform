using BuildingBlocks.Application;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Finance;

// One tab of the Customs Finance screen for one kind (Arrival / Release), paged (page size 1..100).
public sealed record GetCustomsFinanceQuery(
    CustomsFinanceKind Kind,
    CustomsFinanceTab Tab,
    PaginationRequest Pagination)
    : IRequest<Result<CustomsFinanceList>>;

public sealed class GetCustomsFinanceQueryHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    TimeProvider clock)
    : IRequestHandler<GetCustomsFinanceQuery, Result<CustomsFinanceList>>
{
    public async Task<Result<CustomsFinanceList>> Handle(
        GetCustomsFinanceQuery query,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(query.Kind))
            return Result.Failure<CustomsFinanceList>("Unknown finance kind.");

        var today = CustomsCairoTime.Today(clock);
        var page = Math.Max(1, query.Pagination.PageNumber);
        var size = Math.Clamp(query.Pagination.PageSize, 1, 100);

        var (items, totalCount, totals) = await customsFinanceRepository.GetPagedAsync(
            query.Kind,
            query.Tab,
            today,
            query.Pagination.Search,
            page,
            size,
            ct);

        // Extra currency columns: every code present anywhere in the tab (not just this page).
        var activeExtras = totals.ExtraTotals.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();

        return Result.Success(
            new CustomsFinanceList(items, totalCount, page, size, today, query.Kind, totals, activeExtras));
    }
}

// Badge counts for the 4 lists + History of one kind.
public sealed record GetCustomsFinanceCountsQuery(CustomsFinanceKind Kind = CustomsFinanceKind.Arrival)
    : IRequest<Result<CustomsFinanceCounts>>;

public sealed class GetCustomsFinanceCountsQueryHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    TimeProvider clock)
    : IRequestHandler<GetCustomsFinanceCountsQuery, Result<CustomsFinanceCounts>>
{
    public async Task<Result<CustomsFinanceCounts>> Handle(
        GetCustomsFinanceCountsQuery query,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(query.Kind))
            return Result.Failure<CustomsFinanceCounts>("Unknown finance kind.");

        var today = CustomsCairoTime.Today(clock);
        var kind = query.Kind;

        // Sequential: one DbContext cannot run queries in parallel.
        var forecast = await customsFinanceRepository.CountAsync(kind, CustomsFinanceTab.Forecast, today, ct);
        var request = await customsFinanceRepository.CountAsync(kind, CustomsFinanceTab.Request, today, ct);
        var approved = await customsFinanceRepository.CountAsync(kind, CustomsFinanceTab.Approved, today, ct);
        var excluded = await customsFinanceRepository.CountAsync(kind, CustomsFinanceTab.Excluded, today, ct);
        var history = await customsFinanceRepository.CountHistoryAsync(kind, ct);
        var returnedRequest = await customsFinanceRepository.CountReturnedAsync(kind, CustomsFinanceTab.Request, today, ct);
        var returnedExcluded = await customsFinanceRepository.CountReturnedAsync(kind, CustomsFinanceTab.Excluded, today, ct);

        return Result.Success(
            new CustomsFinanceCounts(
                today, kind, forecast, request, approved, excluded, history, returnedRequest, returnedExcluded));
    }
}

// History (Screen 4): approval batches newest first, with their shipment snapshots.
// Search matches ReferenceNumber, ApprovedByName, or an item's ShipmentNumber / Mbl.
// FromDate / ToDate (optional, inclusive Cairo days) filter on the batch approval date.
public sealed record GetCustomsFinanceHistoryQuery(
    CustomsFinanceKind Kind,
    PaginationRequest Pagination,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null)
    : IRequest<Result<CustomsFinanceHistoryList>>;

public sealed class GetCustomsFinanceHistoryQueryHandler(
    ICustomsFinanceRepository customsFinanceRepository)
    : IRequestHandler<GetCustomsFinanceHistoryQuery, Result<CustomsFinanceHistoryList>>
{
    public async Task<Result<CustomsFinanceHistoryList>> Handle(
        GetCustomsFinanceHistoryQuery query,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(query.Kind))
            return Result.Failure<CustomsFinanceHistoryList>("Unknown finance kind.");

        if (query.FromDate is { } from && query.ToDate is { } to && from > to)
            return Result.Failure<CustomsFinanceHistoryList>("The From date must be on or before the To date.");

        DateTime? approvedFromUtc = query.FromDate is { } f ? CustomsCairoTime.DayStartUtc(f) : null;
        DateTime? approvedToUtcExclusive = query.ToDate is { } t ? CustomsCairoTime.DayStartUtc(t.AddDays(1)) : null;

        var page = Math.Max(1, query.Pagination.PageNumber);
        var size = Math.Clamp(query.Pagination.PageSize, 1, 100);

        var (batches, totalCount) = await customsFinanceRepository.GetHistoryPagedAsync(
            query.Kind,
            query.Pagination.Search,
            approvedFromUtc,
            approvedToUtcExclusive,
            page,
            size,
            ct);

        var clientIds = await customsFinanceRepository.GetHouseClientIdsAsync(
            batches.SelectMany(b => b.Items).Select(i => i.ShipmentId).Distinct().ToList(), ct);

        var items = batches
            .Select(b => CustomsFinanceBatchMapping.ToDto(b, clientIds))
            .ToList();

        var activeExtras = items
            .SelectMany(b => b.ExtraTotals.Keys.Concat(b.Items.SelectMany(i => i.ExtraAmounts.Keys)))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        return Result.Success(
            new CustomsFinanceHistoryList(items, totalCount, page, size, query.Kind, activeExtras));
    }
}
