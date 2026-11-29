using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Operations.Application.Operations.GetFclFilterOptions;

namespace Api.Modules.Operations.Fcl.GetFclFilterOptions;

// Dropdown values that exist on FCL operations of one tab (mirrors GET /api/operations/ftl/filter-options).
public static class GetFclFilterOptionsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/operations/fcl/filter-options", async (
            string? operationType,
            string? status,
            bool? onlyActive,
            bool? isDeleted,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetFclFilterOptionsQuery(
                OperationType: operationType,
                Status: status,
                OnlyActive: onlyActive ?? false,
                IsDeleted: isDeleted ?? false), ct);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error });
        })
        .RequirePermission(PermissionCatalog.OperationsView);
    }
}
