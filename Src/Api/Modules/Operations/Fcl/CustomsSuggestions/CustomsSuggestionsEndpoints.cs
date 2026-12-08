using Customers.Contracts;
using CustomsClearance.Application.CustomsShipments.FclSuggestions;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Authorization;
using MediatR;
using Operations.Application.Abstractions;
using Operations.Application.Operations.CreateOperation;
using Operations.Application.Operations.UpdateImport;
using Operations.Domain.Common;
using Operations.Domain.Enums;

namespace Api.Modules.Operations.Fcl.CustomsSuggestions;

// FCL "Customs Suggestions" tab: Ocean Import shipments from Customs Clearance offered to FCL as Import operations.
// Composition point between CustomsClearance and Operations (each module keeps its own DbContext; only MediatR crosses).
public static class CustomsSuggestionsEndpoints
{
    private const string Route = "/api/operations/fcl/customs-suggestions";

    private const int MaxCertificateLength = 80; // Operations.CertificateNumber column

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(Route, async (
            ISender sender,
            ICustomerQueries customerQueries,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPendingCustomsFclSuggestionsQuery(), ct);
            if (result.IsFailure)
                return Results.BadRequest(new { Error = result.Error });

            var clientIds = result.Value.SelectMany(x => x.Houses).Select(h => h.ClientId).Distinct().ToList();
            var clients = clientIds.Count == 0
                ? new Dictionary<Guid, string>()
                : (await customerQueries.GetByIdsAsync(clientIds, ct))
                    .GroupBy(x => x.CustomerId)
                    .ToDictionary(g => g.Key, g => g.First().CompanyName);

            var items = result.Value.Select(x => new CustomsSuggestionResponse(
                x.ShipmentId,
                x.ShipmentNumber,
                x.CertificateNumber,
                x.ClientId,
                clients.GetValueOrDefault(x.ClientId),
                x.Mbl,
                x.ShippingLine,
                x.Pod,
                x.Terminal,
                x.NumberOfContainers,
                x.ContainerType,
                x.Containers,
                x.EtaDate,
                x.AtaDate,
                x.DateOfFreeTimeEnd,
                x.InspectionDate,
                x.SuggestedAtUtc,
                x.ShipmentType?.ToString(),
                x.Houses.Select(h => new CustomsSuggestionHouseResponse(
                    h.Ordinal,
                    h.ClientId,
                    clients.GetValueOrDefault(h.ClientId),
                    h.Factory,
                    h.AcidNumber,
                    h.CertificateNumber,
                    h.CurrentStage,
                    h.Ready)).ToList())).ToList();

            return Results.Ok(new { items, totalCount = items.Count });
        })
        .RequirePermission(PermissionCatalog.OperationsView);

        // Lightweight count for the FCL tab badge.
        app.MapGet($"{Route}/count", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CountPendingCustomsFclSuggestionsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(new { totalCount = result.Value })
                : Results.BadRequest(new { Error = result.Error });
        })
        .RequirePermission(PermissionCatalog.OperationsView);

        app.MapPost($"{Route}/{{shipmentId:guid}}/approve", async (
            Guid shipmentId,
            ApproveCustomsSuggestionRequest request,
            ISender sender,
            IOperationRepository operationRepository,
            IOperationsUnitOfWork operationsUnitOfWork,
            CancellationToken ct) =>
        {
            // 1. The suggestion must still be Pending (prevents duplicate FCL operations).
            var suggestion = await sender.Send(new GetPendingCustomsFclSuggestionQuery(shipmentId), ct);
            if (suggestion.IsFailure)
                return Results.BadRequest(new { Error = suggestion.Error });

            // A shipment with several houses goes to FCL under one of its own clients.
            var houses = suggestion.Value.Houses;
            if (houses.Count > 1 && houses.All(h => h.ClientId != request.ClientId))
                return Results.BadRequest(new { Error = "Choose one of the clients of this shipment." });

            if (IdentifierNormalizer.Normalize(request.CertificateNumber)?.Length > MaxCertificateLength)
                return Results.BadRequest(new { Error = $"Certificate # cannot exceed {MaxCertificateLength} characters in FCL." });

            // Per-container types / numbers (merged = one type repeated, split = one row per container).
            var containers = request.Containers ?? [];
            if (containers.Count > 0 && containers.Count != request.NumberOfContainers)
                return Results.BadRequest(new { Error = "Container rows must match the number of containers." });

            var parsedTypes = new List<ContainerType?>(containers.Count);
            foreach (var container in containers)
            {
                ContainerType? type = null;
                if (!string.IsNullOrWhiteSpace(container.ContainerType))
                {
                    type = ParseContainerType(container.ContainerType);
                    if (type is null)
                        return Results.BadRequest(new { Error = $"Unsupported container type '{container.ContainerType}'." });
                }

                if (container.ContainerNumber?.Trim().Length > 11)
                    return Results.BadRequest(new { Error = "Container number cannot exceed 11 characters." });

                parsedTypes.Add(type);
            }

            await operationsUnitOfWork.BeginTransactionAsync(ct);
            try
            {
                // 2. Same validation and creation as a manual FCL Import.
                var created = await sender.Send(new CreateOperationCommand(
                    request.ClientId,
                    request.ShippingLineId,
                    OperationType.Import,
                    request.NumberOfContainers,
                    Clean(request.MblNumber),
                    Clean(request.Destination),
                    request.PodId,
                    request.FreeTimeTill,
                    request.RequiredOffloadingDate,
                    request.RequiredOffloadingTime,
                    null, null, null, null, null, null,
                    request.TerminalId), ct);

                if (created.IsFailure)
                {
                    await operationsUnitOfWork.RollbackTransactionAsync(CancellationToken.None);
                    return Results.BadRequest(new { Error = created.Error });
                }

                var operationId = created.Value;
                var operation = await operationRepository.GetByIdForUpdateAsync(operationId, ct);
                if (operation is null)
                {
                    await operationsUnitOfWork.RollbackTransactionAsync(CancellationToken.None);
                    return Results.BadRequest(new { Error = "Newly created operation could not be reloaded." });
                }

                operation.MarkAsCustomsClearance();
                await operationsUnitOfWork.SaveChangesAsync(ct);

                // Shipment # / Certificate # and container types/numbers go through the normal Import update.
                var orderedContainers = operation.Containers.OrderBy(x => x.Ordinal).ToList();
                var containerItems = containers.Count == 0
                    ? []
                    : orderedContainers.Select((c, index) => new UpdateImportContainerItem(
                        c.Id,
                        null, null, null, null,
                        parsedTypes[index],
                        Clean(containers[index].ContainerNumber),
                        null, null, null, null, null, null, null, null)).ToList();

                var shipmentNumber = Clean(request.ShipmentNumber);
                var certificateNumber = Clean(request.CertificateNumber);
                if (shipmentNumber is not null || certificateNumber is not null || containerItems.Count > 0)
                {
                    var updated = await sender.Send(new UpdateImportCommand(
                        operationId,
                        shipmentNumber,
                        certificateNumber,
                        null,
                        containerItems), ct);

                    if (updated.IsFailure)
                    {
                        await operationsUnitOfWork.RollbackTransactionAsync(CancellationToken.None);
                        return Results.BadRequest(new { Error = updated.Error });
                    }
                }

                // 3. Mark the Customs suggestion Approved (re-checks Pending); a failure undoes the FCL operation.
                var approved = await sender.Send(new ApproveCustomsFclSuggestionCommand(shipmentId, operationId), ct);
                if (approved.IsFailure)
                {
                    await operationsUnitOfWork.RollbackTransactionAsync(CancellationToken.None);
                    return Results.BadRequest(new { Error = approved.Error });
                }

                await operationsUnitOfWork.CommitTransactionAsync(ct);
                return Results.Ok(new { operationId });
            }
            catch (Exception)
            {
                await operationsUnitOfWork.RollbackTransactionAsync(CancellationToken.None);
                throw;
            }
        })
        .RequirePermission(PermissionCatalog.OperationsCreate);

        app.MapPost($"{Route}/{{shipmentId:guid}}/dismiss", async (
            Guid shipmentId,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new DismissCustomsFclSuggestionCommand(shipmentId), ct);
            return result.IsSuccess
                ? Results.Ok()
                : Results.BadRequest(new { Error = result.Error });
        })
        .RequirePermission(PermissionCatalog.OperationsCreate);
    }

    // Customs stores the 14 FCL type names plus 4 legacy sizes.
    private static ContainerType? ParseContainerType(string value)
    {
        var text = value.Trim();
        return text.ToUpperInvariant() switch
        {
            "20" => ContainerType.DryStandard20,
            "40" => ContainerType.DryStandard40,
            "40 HC" => ContainerType.DryHigh40,
            "45 HC" => ContainerType.DryHigh45,
            _ => Enum.TryParse<ContainerType>(text, true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null
        };
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record CustomsSuggestionResponse(
    Guid ShipmentId,
    string? ShipmentNumber,
    string? CertificateNumber,
    Guid ClientId,
    string? ClientName,
    string Mbl,
    string? ShippingLine,
    string? Pod,
    string? Terminal,
    int? NumberOfContainers,
    string? ContainerType,
    IReadOnlyList<CustomsFclSuggestionContainerDto> Containers,
    DateOnly EtaDate,
    DateOnly? AtaDate,
    DateOnly? DateOfFreeTimeEnd,
    DateOnly? InspectionDate,
    DateTime? SuggestedAtUtc,
    string? ShipmentType,
    IReadOnlyList<CustomsSuggestionHouseResponse> Houses);

public sealed record CustomsSuggestionHouseResponse(
    short Ordinal,
    Guid ClientId,
    string? ClientName,
    string? Factory,
    string? AcidNumber,
    string? CertificateNumber,
    string? CurrentStage,
    bool Ready);

public sealed record ApproveCustomsSuggestionRequest(
    Guid ClientId,
    Guid ShippingLineId,
    Guid? PodId,
    Guid? TerminalId,
    string? MblNumber,
    string? ShipmentNumber,
    string? CertificateNumber,
    int NumberOfContainers,
    string? Destination,
    DateOnly? FreeTimeTill,
    DateOnly? RequiredOffloadingDate,
    TimeOnly? RequiredOffloadingTime,
    IReadOnlyList<ApproveCustomsSuggestionContainer>? Containers);

public sealed record ApproveCustomsSuggestionContainer(string? ContainerType, string? ContainerNumber);
