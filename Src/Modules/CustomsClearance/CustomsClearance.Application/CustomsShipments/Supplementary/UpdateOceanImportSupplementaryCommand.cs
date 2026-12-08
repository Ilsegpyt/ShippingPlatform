using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using FluentValidation;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Supplementary;

// Allowed on Open and Closed shipments (the main data stays locked after Close), not on Inactive ones.
public sealed record UpdateOceanImportSupplementaryCommand(
    Guid ShipmentId,
    int Version, // The version the user was editing
    string? Incoterms,
    string? Pol,
    DateOnly? CustomsStartDate,
    DateOnly? CustomsReleasedDate,
    DateOnly? DeliverToFactoryDate,
    DateOnly? DthcPaidDate,
    IReadOnlyList<UpdateOceanImportHouseSupplementary> Houses)
    : IRequest<Result>;

public sealed record UpdateOceanImportHouseSupplementary(
    Guid HouseId,
    string? Shipper,
    string? Invoice,
    decimal? CiValueUsd,
    string? ReceivedDocs,
    DateOnly? ReceivedForm4Date,
    string? UnreceivedDocs);

public sealed class UpdateOceanImportSupplementaryCommandValidator
    : AbstractValidator<UpdateOceanImportSupplementaryCommand>
{
    public static readonly IReadOnlyList<string> Incoterms =
        ["EXW", "FCA", "FAS", "FOB", "CFR", "CIF", "CPT", "CIP", "DAP", "DPU", "DDP"];

    public UpdateOceanImportSupplementaryCommandValidator()
    {
        RuleFor(x => x.ShipmentId)
            .NotEmpty();

        RuleFor(x => x.Incoterms)
            .Must(x => string.IsNullOrWhiteSpace(x) || Incoterms.Contains(x.Trim()))
            .WithMessage("Incoterms must be one of: " + string.Join(", ", Incoterms) + ".");

        RuleFor(x => x.Pol)
            .MaximumLength(200);

        RuleFor(x => x.CustomsReleasedDate)
            .GreaterThanOrEqualTo(x => x.CustomsStartDate)
            .When(x => x.CustomsStartDate is not null && x.CustomsReleasedDate is not null)
            .WithMessage("Customs released date cannot be before the customs start date.");

        RuleFor(x => x.Houses)
            .NotNull();

        RuleForEach(x => x.Houses)
            .NotNull()
            .ChildRules(house =>
            {
                house.RuleFor(x => x.Shipper).MaximumLength(300);
                house.RuleFor(x => x.Invoice).MaximumLength(200);
                house.RuleFor(x => x.CiValueUsd)
                    .InclusiveBetween(0, 9_999_999_999_999.99m)
                    .WithMessage("CI value (USD) must be between 0 and 9,999,999,999,999.99.")
                    .PrecisionScale(15, 2, true)
                    .WithMessage("CI value (USD) can have up to 2 decimals.");
                house.RuleFor(x => x.ReceivedDocs).MaximumLength(2000);
                house.RuleFor(x => x.UnreceivedDocs).MaximumLength(2000);
            });
    }
}

public sealed class UpdateOceanImportSupplementaryCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    IOceanImportHouseRepository oceanImportHouseRepository,
    IOceanImportSupplementaryRepository supplementaryRepository,
    ICurrentUser currentUser)
    : IRequestHandler<UpdateOceanImportSupplementaryCommand, Result>
{
    public async Task<Result> Handle(
        UpdateOceanImportSupplementaryCommand cmd,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetByIdAsync(cmd.ShipmentId, ct);

        if (shipment is not { ReportType: ReportType.OceanImport })
            return Result.Failure("Ocean Import shipment was not found.");

        if (shipment.IsDeleted)
            return Result.Failure("Inactive customs shipments are read-only.");

        var houseIds = await oceanImportHouseRepository.GetHouseIdsAsync(shipment.Id, ct);

        if (cmd.Houses.Count != houseIds.Count || !houseIds.ToHashSet().SetEquals(cmd.Houses.Select(x => x.HouseId)))
            return Result.Failure("The houses sent do not match the houses of this shipment.");

        var supplementary = new OceanImportSupplementary
        {
            ShipmentId = shipment.Id,
            Incoterms = Clean(cmd.Incoterms),
            Pol = Clean(cmd.Pol),
            CustomsStartDate = cmd.CustomsStartDate,
            CustomsReleasedDate = cmd.CustomsReleasedDate,
            DeliverToFactoryDate = cmd.DeliverToFactoryDate,
            DthcPaidDate = cmd.DthcPaidDate,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedBy = await currentUser.GetUserNameAsync(ct),
            Houses = cmd.Houses
                .Select(x => new OceanImportHouseSupplementary
                {
                    HouseId = x.HouseId,
                    Shipper = Clean(x.Shipper),
                    Invoice = Clean(x.Invoice),
                    CiValueUsd = x.CiValueUsd,
                    ReceivedDocs = Clean(x.ReceivedDocs),
                    ReceivedForm4Date = x.ReceivedForm4Date,
                    UnreceivedDocs = Clean(x.UnreceivedDocs)
                })
                .ToList()
        };

        return await supplementaryRepository.TrySaveAsync(supplementary, cmd.Version, ct)
            ? Result.Success()
            : Result.Failure("Another user saved this shipment's supplementary data after you opened it. Reload it, then enter your changes again.");
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
