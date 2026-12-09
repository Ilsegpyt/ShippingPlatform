
using FluentValidation;
using Operations.Domain.Entities.Fcl;
using Operations.Domain.Enums;

namespace Operations.Application.Operations.UpdateExport;

public sealed class UpdateExportValidator : AbstractValidator<UpdateExportCommand>
{
    public UpdateExportValidator()
    {
        RuleFor(x => x.OperationId)
            .NotEmpty()
            .WithMessage("Operation is required.");

        RuleFor(x => x.TerminalId)
            .Must(id => id != Guid.Empty)
            .When(x => x.TerminalId.HasValue)
            .WithMessage("Invalid terminal ID.");

        RuleFor(x => x)
            .Must(x => !(x.TerminalId.HasValue && x.ClearTerminal))
            .WithMessage("Cannot specify TerminalId and ClearTerminal at the same time.");

        RuleFor(x => x.ShipmentNumber)
            .MaximumLength(120)
            .When(x => x.ShipmentNumber is not null)
            .WithMessage("Shipment Number cannot exceed 120 characters.");

        RuleFor(x => x.Containers)
            .NotNull()
            .WithMessage("Containers are required.");

        RuleFor(x => x.Containers)
            .Must(items =>
                items is not null &&
                items.Select(x => x.ContainerId).Distinct().Count() == items.Count)
            .WithMessage("A container can only appear once in the request.");

        RuleForEach(x => x.Containers)
            .SetValidator(new UpdateExportContainerItemValidator());
    }
}

public sealed class UpdateExportContainerItemValidator
    : AbstractValidator<UpdateExportContainerItem>
{
    public UpdateExportContainerItemValidator()
    {
        RuleFor(x => x.ContainerId)
            .NotEmpty()
            .WithMessage("Container is required.");

        RuleFor(x => x.ContainerType)
            .IsInEnum()
            .When(x => x.ContainerType.HasValue)
            .WithMessage("Invalid container type.");

        RuleFor(x => x.ContainerNumber)
            .MaximumLength(11)
            .When(x => !string.IsNullOrWhiteSpace(x.ContainerNumber))
            .WithMessage(OperationContainer.InvalidNumberMessage);

        RuleFor(x => x.DriverName)
            .MaximumLength(200)
            .WithMessage("Driver name cannot exceed 200 characters.");

        RuleFor(x => x.DriverMobile)
            .MaximumLength(50)
            .WithMessage("Driver mobile cannot exceed 50 characters.");

        RuleFor(x => x.Destination)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .When(x => x.Destination is not null)
            .WithMessage("Destination cannot be empty.");

        RuleFor(x => x.Destination)
            .MaximumLength(200)
            .When(x => x.Destination is not null)
            .WithMessage("Destination cannot exceed 200 characters.");
    }
}
