using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using FluentValidation;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Supplementary;

// Appends one "Received DOCS" daily update to a house. Entries are never edited or removed.
public sealed record AddOceanImportDocsUpdateCommand(
    Guid ShipmentId,
    Guid HouseId,
    string UpdateText)
    : IRequest<Result>;

public sealed class AddOceanImportDocsUpdateCommandValidator
    : AbstractValidator<AddOceanImportDocsUpdateCommand>
{
    public AddOceanImportDocsUpdateCommandValidator()
    {
        RuleFor(x => x.ShipmentId)
            .NotEmpty();

        RuleFor(x => x.HouseId)
            .NotEmpty();

        RuleFor(x => x.UpdateText)
            .NotEmpty()
            .MaximumLength(4000);
    }
}

public sealed class AddOceanImportDocsUpdateCommandHandler(
    ICustomsShipmentRepository customsShipmentRepository,
    IOceanImportHouseRepository oceanImportHouseRepository,
    IOceanImportSupplementaryRepository supplementaryRepository,
    ICurrentUser currentUser)
    : IRequestHandler<AddOceanImportDocsUpdateCommand, Result>
{
    public async Task<Result> Handle(
        AddOceanImportDocsUpdateCommand cmd,
        CancellationToken ct)
    {
        var shipment = await customsShipmentRepository.GetByIdAsync(cmd.ShipmentId, ct);

        if (shipment is not { ReportType: ReportType.OceanImport })
            return Result.Failure("Ocean Import shipment was not found.");

        if (shipment.IsDeleted)
            return Result.Failure("Inactive customs shipments are read-only.");

        var houseIds = await oceanImportHouseRepository.GetHouseIdsAsync(shipment.Id, ct);

        if (!houseIds.Contains(cmd.HouseId))
            return Result.Failure("House was not found.");

        await supplementaryRepository.AddDocsUpdateAsync(
            new OceanImportDocsUpdate
            {
                Id = Guid.NewGuid(),
                ShipmentId = shipment.Id,
                HouseId = cmd.HouseId,
                UpdateText = cmd.UpdateText.Trim(),
                UpdatedAtUtc = DateTime.UtcNow,
                UpdatedBy = await currentUser.GetUserNameAsync(ct)
            },
            ct);

        return Result.Success();
    }
}
