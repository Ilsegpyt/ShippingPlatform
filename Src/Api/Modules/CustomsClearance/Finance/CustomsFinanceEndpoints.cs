using BuildingBlocks.Application;
using CustomsClearance.Application.CustomsShipments.Finance;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.Finance;

// Customs Finance screen (Open Ocean Import shipments, Cairo dates), per kind: Arrival (DTHC) | Release.
// {id} / ids are the row ids of the lists: the shipment id for Arrival, the house id for Release.
// Temporarily restricted to Super Admin via dedicated finance permissions.
public static class CustomsFinanceEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        // kind = Arrival | Release; tab = Forecast | Request | Approved | Excluded; paged (pageNumber, pageSize <= 100, search).
        app.MapGet(
            "/api/customs-clearance/finance",
            async (
                [AsParameters] PaginationRequest pagination,
                ISender sender,
                CancellationToken ct,
                CustomsFinanceTab tab = CustomsFinanceTab.Forecast,
                CustomsFinanceKind kind = CustomsFinanceKind.Arrival) =>
            {
                var result = await sender.Send(new GetCustomsFinanceQuery(kind, tab, pagination), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceView);

        app.MapGet(
            "/api/customs-clearance/finance/counts",
            async (ISender sender, CancellationToken ct, CustomsFinanceKind kind = CustomsFinanceKind.Arrival) =>
            {
                var result = await sender.Send(new GetCustomsFinanceCountsQuery(kind), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceView);

        // History (approval batches), newest first; search by reference #, shipment #, MB/L or approver;
        // optional fromDate / toDate (yyyy-MM-dd, Cairo days, inclusive) filter on the approval date.
        app.MapGet(
            "/api/customs-clearance/finance/history",
            async (
                [AsParameters] PaginationRequest pagination,
                ISender sender,
                CancellationToken ct,
                CustomsFinanceKind kind = CustomsFinanceKind.Arrival,
                DateOnly? fromDate = null,
                DateOnly? toDate = null) =>
            {
                var result = await sender.Send(new GetCustomsFinanceHistoryQuery(kind, pagination, fromDate, toDate), ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceView);

        app.MapPost(
            "/api/customs-clearance/finance/{id:guid}/approve",
            async (Guid id, ApproveCustomsFinanceRequest? request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new ApproveCustomsFinanceCommand(id, request?.Kind ?? CustomsFinanceKind.Arrival, request?.Note),
                    ct);

                return result.IsSuccess
                    ? Results.NoContent()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceEdit);

        app.MapPost(
            "/api/customs-clearance/finance/{id:guid}/exclude",
            async (Guid id, ExcludeCustomsFinanceRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new ExcludeCustomsFinanceCommand(
                        id,
                        request.Kind ?? CustomsFinanceKind.Arrival,
                        request.Mode,
                        request.DeferredUntilDate,
                        request.Note),
                    ct);

                return result.IsSuccess
                    ? Results.NoContent()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceEdit);

        // { kind, items: [{ itemName, egp, eur, usd, extraAmounts: [{ currencyCode, amount }] }] }: blank / null clears
        // an amount; the list replaces the stored items (Arrival: one DTHC item). Not allowed on approved (or disbursed) requests.
        app.MapPut(
            "/api/customs-clearance/finance/{id:guid}/amounts",
            async (Guid id, UpdateCustomsFinanceAmountsRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new UpdateCustomsFinanceAmountsCommand(
                        id,
                        request.Kind ?? CustomsFinanceKind.Arrival,
                        request.Items),
                    ct);

                return result.IsSuccess
                    ? Results.NoContent()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceEdit);

        app.MapPost(
            "/api/customs-clearance/finance/{id:guid}/restore",
            async (Guid id, RestoreCustomsFinanceRequest? request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new RestoreCustomsFinanceCommand(id, request?.Kind ?? CustomsFinanceKind.Arrival),
                    ct);

                return result.IsSuccess
                    ? Results.NoContent()
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceEdit);

        // Approved Requests -> History: { kind, ids, note? }; returns the batch with its referenceNumber.
        app.MapPost(
            "/api/customs-clearance/finance/batches/approve",
            async (ApproveCustomsFinanceBatchRequest request, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(
                    new ApproveCustomsFinanceBatchCommand(request.Kind, request.Ids ?? [], request.Note),
                    ct);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(result.Error);
            }).RequirePermission(PermissionCatalog.CustomsFinanceEdit);
    }
}

public sealed record ApproveCustomsFinanceRequest(string? Note, CustomsFinanceKind? Kind = null);

public sealed record RestoreCustomsFinanceRequest(CustomsFinanceKind? Kind = null);

public sealed record UpdateCustomsFinanceAmountsRequest(
    CustomsFinanceKind? Kind = null,
    IReadOnlyList<CustomsFinanceItemInput>? Items = null);

public sealed record ExcludeCustomsFinanceRequest(
    CustomsFinanceExcludeMode Mode,
    DateOnly? DeferredUntilDate,
    string? Note,
    CustomsFinanceKind? Kind = null);

public sealed record ApproveCustomsFinanceBatchRequest(
    CustomsFinanceKind Kind,
    IReadOnlyList<Guid>? Ids,
    string? Note);
