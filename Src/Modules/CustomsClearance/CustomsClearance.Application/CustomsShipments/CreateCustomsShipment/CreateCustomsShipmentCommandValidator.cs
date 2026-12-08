using System.Text.RegularExpressions;
using CustomsClearance.Domain.Enums;
using FluentValidation;

namespace CustomsClearance.Application.CustomsShipments.CreateCustomsShipment;

public sealed class CreateCustomsShipmentCommandValidator
    : AbstractValidator<CreateCustomsShipmentCommand>
{
    public CreateCustomsShipmentCommandValidator()
    {
        RuleFor(x => x.ReportType)
            .IsInEnum();

        RuleFor(x => x.ClientId)
            .NotEmpty();

        // ---------- Ocean Import ----------
        When(x => x.ReportType == ReportType.OceanImport, () =>
        {
            RuleFor(x => x.OceanImportDetails)
                .NotNull();

            RuleFor(x => x.OceanExportDetails)
                .Null();

            RuleFor(x => x.DomesticImportDetails)
                .Null();

            When(x => x.OceanImportDetails is not null, () =>
            {
                RuleFor(x => x.OceanImportDetails!.ClearanceType)
                    .IsInEnum();

                RuleFor(x => x.OceanImportDetails!.AcidNumber)
                    .NotEmpty()
                    .Matches(@"^\d{19}$")
                    .WithMessage("ACID must contain exactly 19 digits.");

                RuleFor(x => x.OceanImportDetails!.Mbl)
                    .NotEmpty()
                    .MaximumLength(120);

                RuleFor(x => x.OceanImportDetails!.EtaDate)
                    .NotEmpty();

                RuleFor(x => x.OceanImportDetails!.ShipmentType)
                    .IsInEnum();

                When(x => x.OceanImportDetails!.ShipmentType == OceanImportShipmentType.Consolidation, () =>
                {
                    RuleFor(x => x.OceanImportDetails!.Houses)
                        .Cascade(CascadeMode.Stop)
                        .Must(houses => houses is { Count: >= 2 and <= 50 })
                        .WithMessage("Consolidation needs between 2 and 50 houses.")
                        .Must(houses => houses!.All(h => h is not null && h.ClientId != Guid.Empty))
                        .WithMessage("Every house needs a client.")
                        .Must(houses => houses!.All(h => Regex.IsMatch(h.AcidNumber?.Trim() ?? "", @"^\d{19}$")))
                        .WithMessage("The ACID of every house must contain exactly 19 digits.")
                        .Must(houses => houses!.Select(h => h.AcidNumber.Trim()).Distinct().Count() == houses!.Count)
                        .WithMessage("Every house needs its own ACID.")
                        .Must((x, houses) =>
                            houses![0].ClientId == x.ClientId &&
                            houses[0].AcidNumber.Trim() == x.OceanImportDetails!.AcidNumber?.Trim())
                        .WithMessage("The shipment client and ACID must be those of the first house.");
                }).Otherwise(() =>
                {
                    RuleFor(x => x.OceanImportDetails!.Houses)
                        .Must(houses => houses is null or { Count: 0 })
                        .WithMessage("Only Consolidation shipments have several houses.");
                });
            });
        });

        // ---------- Ocean Export ----------
        When(x => x.ReportType == ReportType.OceanExport, () =>
        {
            RuleFor(x => x.OceanExportDetails)
                .NotNull();

            RuleFor(x => x.OceanImportDetails)
                .Null();

            RuleFor(x => x.DomesticImportDetails)
                .Null();

            When(x => x.OceanExportDetails is not null, () =>
            {
                RuleFor(x => x.OceanExportDetails!.CertificationType)
                    .IsInEnum();

                RuleFor(x => x.OceanExportDetails!.ClearanceType)
                    .IsInEnum();

                RuleFor(x => x.OceanExportDetails!.Pol)
                    .NotEmpty()
                    .MaximumLength(200);

                RuleFor(x => x.OceanExportDetails!.Pod)
                    .NotEmpty()
                    .MaximumLength(200);

                RuleFor(x => x.OceanExportDetails!.BookingNumber)
                    .NotEmpty()
                    .MaximumLength(120);

                RuleFor(x => x.OceanExportDetails!.CommercialInvoiceNumber)
                    .NotEmpty()
                    .MaximumLength(120);

                RuleFor(x => x.OceanExportDetails!.NumberOfContainers)
                    .InclusiveBetween(1, 10000);
            });
        });

        // ---------- Domestic Import ----------
        When(x => x.ReportType == ReportType.Domestic, () =>
        {
            RuleFor(x => x.DomesticImportDetails)
                .NotNull();

            RuleFor(x => x.OceanImportDetails)
                .Null();

            RuleFor(x => x.OceanExportDetails)
                .Null();

            When(x => x.DomesticImportDetails is not null, () =>
            {
                RuleFor(x => x.DomesticImportDetails!.CommercialInvoiceNumber)
                    .NotEmpty()
                    .MaximumLength(120);

                RuleFor(x => x.DomesticImportDetails!.NumberOfPieces)
                    .GreaterThanOrEqualTo(1);
            });
        });
    }
}
