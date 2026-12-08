using Customers.Contracts;
using CustomsClearance.Application.CustomsShipments.GetCustomsFilterOptions;
using CustomsClearance.Domain.Enums;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsFilterOptions;

// Rule dropdown values for one tab, taken only from existing shipments (not the master lookups).
// Mirrors GET /api/operations/ftl/filter-options. Client ids are resolved to names here (Customers module).
public static class GetCustomsFilterOptionsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/filter-options",
            async (
                ISender sender,
                ICustomerQueries customerQueries,
                HttpContext http,
                CancellationToken ct,
                ReportType? reportType = null,
                CustomsShipmentStatus? status = null,
                bool isDeleted = false) =>
            {
                if (reportType is { } rt &&
                    await CustomsReportAccess.ForbidIfReportNotAllowedAsync(http, rt) is { } forbidden)
                    return forbidden;

                var result = await sender.Send(
                    new GetCustomsFilterOptionsQuery(
                        reportType,
                        status,
                        isDeleted,
                        await CustomsReportAccess.GetReportFilterAsync(http),
                        isDeleted ? null : await CustomsReportAccess.GetClosedCreatorFilterAsync(http, status, ct)),
                    ct);

                if (!result.IsSuccess)
                    return Results.BadRequest(result.Error);

                var o = result.Value;
                var names = o.ClientIds.Count == 0
                    ? new Dictionary<Guid, string>()
                    : (await customerQueries.GetAllForOperationsAsync(ct))
                        .GroupBy(x => x.CustomerId)
                        .ToDictionary(g => g.Key, g => g.First().CompanyName);

                return Results.Ok(new
                {
                    // name is null when the client is no longer in the customers list (the UI falls back to its own label).
                    clients = o.ClientIds
                        .Select(id => new { id, name = names.GetValueOrDefault(id) })
                        .OrderBy(x => x.name ?? "￿", StringComparer.OrdinalIgnoreCase),
                    pods = o.Pods,
                    pols = o.Pols,
                    shippingLines = o.ShippingLines,
                    terminals = o.Terminals,
                    containerTypes = o.ContainerTypes,
                    clearanceTypes = o.ClearanceTypes,
                    tracks = o.Tracks,
                    currentStages = o.CurrentStages,
                    customsAreas = o.CustomsAreas,
                    certificationTypes = o.CertificationTypes,
                    shipmentTypes = o.ShipmentTypes,
                    factories = o.Factories,
                });
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
