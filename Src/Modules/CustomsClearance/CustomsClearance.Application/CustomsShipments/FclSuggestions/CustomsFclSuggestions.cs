using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.FclSuggestions;

// FCL Customs Suggestions: Ocean Import shipments that reached the inspection-report stage, offered to FCL.
// The Api composes these with the Operations module (create FCL Import) without coupling the DbContexts.

public sealed record CustomsFclSuggestionContainerDto(short Ordinal, string ContainerType);

// Ready = the house itself reached the suggestion stage (the first one that does brings the whole shipment here).
public sealed record CustomsFclSuggestionHouseDto(
    short Ordinal,
    Guid ClientId,
    string? Factory,
    string? AcidNumber,
    string? CertificateNumber,
    string? CurrentStage,
    bool Ready);

// CertificateNumber joins the certificates of all the houses ("111 / 222 / 333").
public sealed record CustomsFclSuggestionDto(
    Guid ShipmentId,
    string? ShipmentNumber,
    string? CertificateNumber,
    Guid ClientId,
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
    OceanImportShipmentType? ShipmentType,
    IReadOnlyList<CustomsFclSuggestionHouseDto> Houses);

internal static class CustomsFclSuggestionMapping
{
    public static CustomsFclSuggestionDto ToDto(CustomsShipment shipment)
    {
        var d = shipment.OceanImportDetails!;
        var houses = shipment.Houses.OrderBy(h => h.Ordinal).ToList();
        var certificates = houses
            .Select(h => h.CertificateNumber?.Trim())
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new CustomsFclSuggestionDto(
            shipment.Id,
            shipment.ShipmentNumber,
            certificates.Count == 0 ? null : string.Join(" / ", certificates),
            shipment.ClientId,
            d.Mbl,
            d.ShippingLine,
            d.Pod,
            d.Terminal,
            d.NumberOfContainers,
            d.ContainerType,
            shipment.Containers
                .OrderBy(c => c.Ordinal)
                .Select(c => new CustomsFclSuggestionContainerDto(c.Ordinal, c.ContainerType))
                .ToList(),
            d.EtaDate,
            d.AtaDate,
            d.DateOfFreeTimeEnd,
            houses.Single(h => h.IsFirst).InspectionDate,
            d.FclSuggestedAtUtc,
            d.ShipmentType,
            houses
                .Select(h => new CustomsFclSuggestionHouseDto(
                    h.Ordinal, h.ClientId, h.Factory?.Name, h.AcidNumber, h.CertificateNumber, h.CurrentStage,
                    OceanImportStage.SuggestsFcl(h.CurrentStage)))
                .ToList());
    }

    public static bool IsPendingSuggestion(CustomsShipment? shipment) =>
        shipment is { IsDeleted: false, ReportType: ReportType.OceanImport } &&
        shipment.OceanImportDetails is { FclSuggestionStatus: FclSuggestionStatus.Pending };
}

// ---------- List (pending only) ----------
public sealed record GetPendingCustomsFclSuggestionsQuery
    : IRequest<Result<IReadOnlyList<CustomsFclSuggestionDto>>>;

public sealed class GetPendingCustomsFclSuggestionsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetPendingCustomsFclSuggestionsQuery, Result<IReadOnlyList<CustomsFclSuggestionDto>>>
{
    public async Task<Result<IReadOnlyList<CustomsFclSuggestionDto>>> Handle(
        GetPendingCustomsFclSuggestionsQuery query,
        CancellationToken ct)
    {
        var shipments = await customsShipmentRepository.GetPendingFclSuggestionsAsync(ct);
        IReadOnlyList<CustomsFclSuggestionDto> items = shipments
            .Select(CustomsFclSuggestionMapping.ToDto)
            .ToList();
        return Result.Success(items);
    }
}

// ---------- Count (FCL tab badge) ----------
public sealed record CountPendingCustomsFclSuggestionsQuery : IRequest<Result<int>>;

public sealed class CountPendingCustomsFclSuggestionsQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<CountPendingCustomsFclSuggestionsQuery, Result<int>>
{
    public async Task<Result<int>> Handle(
        CountPendingCustomsFclSuggestionsQuery query,
        CancellationToken ct) =>
        Result.Success(await customsShipmentRepository.CountPendingFclSuggestionsAsync(ct));
}

// ---------- One pending suggestion (approve pre-check) ----------
public sealed record GetPendingCustomsFclSuggestionQuery(Guid ShipmentId)
    : IRequest<Result<CustomsFclSuggestionDto>>;

public sealed class GetPendingCustomsFclSuggestionQueryHandler(
    ICustomsShipmentRepository customsShipmentRepository)
    : IRequestHandler<GetPendingCustomsFclSuggestionQuery, Result<CustomsFclSuggestionDto>>
{
    public async Task<Result<CustomsFclSuggestionDto>> Handle(
        GetPendingCustomsFclSuggestionQuery query,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetByIdAsync(query.ShipmentId, ct);
        if (!CustomsFclSuggestionMapping.IsPendingSuggestion(shipment))
            return Result.Failure<CustomsFclSuggestionDto>(CustomsFclSuggestionErrors.NotPending);

        return Result.Success(CustomsFclSuggestionMapping.ToDto(shipment!));
    }
}

public static class CustomsFclSuggestionErrors
{
    public const string NotPending = "Customs suggestion was not found or has already been decided.";
}

// ---------- Approve (after the FCL Import operation was created) ----------
public sealed record ApproveCustomsFclSuggestionCommand(Guid ShipmentId, Guid OperationId) : IRequest<Result>;

public sealed class ApproveCustomsFclSuggestionCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<ApproveCustomsFclSuggestionCommand, Result>
{
    public async Task<Result> Handle(ApproveCustomsFclSuggestionCommand cmd, CancellationToken ct)
    {
        if (cmd.OperationId == Guid.Empty)
            return Result.Failure("FCL operation is required.");

        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.ShipmentId, ct);
        if (!CustomsFclSuggestionMapping.IsPendingSuggestion(shipment))
            return Result.Failure(CustomsFclSuggestionErrors.NotPending);

        var details = shipment!.OceanImportDetails!;
        details.FclSuggestionStatus = FclSuggestionStatus.Approved;
        details.FclDecidedAtUtc = clock.GetUtcNow().UtcDateTime;
        details.FclDecidedByName = await DecidedByNameAsync(currentUser, ct);
        details.FclOperationId = cmd.OperationId;

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    internal static async Task<string> DecidedByNameAsync(ICurrentUser currentUser, CancellationToken ct)
    {
        var name = (await currentUser.GetUserNameAsync(ct))?.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return "User";
        return name.Length > 200 ? name[..200] : name;
    }
}

// ---------- Dismiss (permanent: never reappears) ----------
public sealed record DismissCustomsFclSuggestionCommand(Guid ShipmentId) : IRequest<Result>;

public sealed class DismissCustomsFclSuggestionCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<DismissCustomsFclSuggestionCommand, Result>
{
    public async Task<Result> Handle(DismissCustomsFclSuggestionCommand cmd, CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetForUpdateAsync(cmd.ShipmentId, ct);
        if (!CustomsFclSuggestionMapping.IsPendingSuggestion(shipment))
            return Result.Failure(CustomsFclSuggestionErrors.NotPending);

        var details = shipment!.OceanImportDetails!;
        details.FclSuggestionStatus = FclSuggestionStatus.Dismissed;
        details.FclDecidedAtUtc = clock.GetUtcNow().UtcDateTime;
        details.FclDecidedByName = await ApproveCustomsFclSuggestionCommandHandler.DecidedByNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
