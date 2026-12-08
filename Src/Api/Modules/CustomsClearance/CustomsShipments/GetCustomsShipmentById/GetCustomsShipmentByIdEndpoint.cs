using System.Text.Json;
using CustomsClearance.Application.CustomsShipments.GetCustomsShipmentById;
using CustomsClearance.Application.CustomsShipments.Houses;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Api.Modules.CustomsClearance.CustomsShipments.GetCustomsShipmentById;

public static class GetCustomsShipmentByIdEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "/api/customs-clearance/shipments/{id:guid}",
            async (
                Guid id,
                ISender sender,
                IOptions<HttpJsonOptions> jsonOptions,
                HttpContext http,
                CancellationToken ct) =>
            {
                if (await CustomsReportAccess.ForbidIfShipmentNotAllowedAsync(http, sender, id, ct) is { } forbidden)
                    return forbidden;

                if (await CustomsReportAccess.ForbidIfClosedNotOwnedAsync(http, sender, id, ct) is { } notOwned)
                    return notOwned;

                var result = await sender.Send(
                    new GetCustomsShipmentByIdQuery(id),
                    ct);

                if (!result.IsSuccess)
                    return Results.NotFound(result.Error);

                var options = jsonOptions.Value.SerializerOptions;
                var breakdowns = await sender.Send(new GetOceanImportBreakdownsQuery([result.Value]), ct);

                return Results.Ok(JsonSerializer.SerializeToNode(result.Value, options)!.AsObject()
                    .AddBreakdown(breakdowns.GetValueOrDefault(id), options));
            }).RequirePermission(PermissionCatalog.CustomsShipmentsView);
    }
}
