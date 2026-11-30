using System.Globalization;
using System.Text.RegularExpressions;
using BuildingBlocks.Application;
using BuildingBlocks.Application.Abstractions;
using CustomsClearance.Application.Abstractions;
using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using FluentValidation;
using MediatR;

namespace CustomsClearance.Application.CustomsShipments.Finance;

// All commands work on the (ShipmentId, Kind) finance request: Arrival and Release are independent.

// Approve: the shipment leaves the finance request list and moves to Approved Requests.
public sealed record ApproveCustomsFinanceCommand(Guid ShipmentId, CustomsFinanceKind Kind, string? Note) : IRequest<Result>;

// Exclude: Defer (back on the request list on DeferredUntilDate) or OnHold (until restored by hand).
public sealed record ExcludeCustomsFinanceCommand(
    Guid ShipmentId,
    CustomsFinanceKind Kind,
    CustomsFinanceExcludeMode Mode,
    DateOnly? DeferredUntilDate,
    string? Note)
    : IRequest<Result>;

// Restore: an excluded (Deferred / OnHold) shipment goes back to the request list as Pending.
public sealed record RestoreCustomsFinanceCommand(Guid ShipmentId, CustomsFinanceKind Kind) : IRequest<Result>;

// Amounts: editable from Forecast, Finance Request and Excluded (blank = null). Not on Approved / Disbursed requests.
// ItemName: forced to "DTHC" for Arrival; the chosen expense type (optional) for Release.
// ExtraAmounts: any currency besides EGP / EUR / USD; the list replaces the stored extras.
public sealed record UpdateCustomsFinanceAmountsCommand(
    Guid ShipmentId,
    CustomsFinanceKind Kind,
    decimal? Egp,
    decimal? Eur,
    decimal? Usd,
    string? ItemName,
    IReadOnlyList<CustomsFinanceExtraAmountInput>? ExtraAmounts)
    : IRequest<Result>;

// Batch approval (Approved Requests -> History): the selected Approved requests become Disbursed under one reference.
public sealed record ApproveCustomsFinanceBatchCommand(
    CustomsFinanceKind Kind,
    IReadOnlyList<Guid> ShipmentIds,
    string? Note)
    : IRequest<Result<CustomsFinanceBatchDto>>;

public sealed partial class UpdateCustomsFinanceAmountsCommandValidator : AbstractValidator<UpdateCustomsFinanceAmountsCommand>
{
    private static readonly string[] BaseCurrencies = ["EGP", "EUR", "USD"];

    [GeneratedRegex("^[A-Z0-9]{2,6}$")]
    private static partial Regex CurrencyCodePattern();

    public UpdateCustomsFinanceAmountsCommandValidator()
    {
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.ItemName).MaximumLength(150);

        RuleFor(x => x.Egp)
            .GreaterThanOrEqualTo(0).WithMessage("EGP cannot be negative.")
            .PrecisionScale(18, 2, true).WithMessage("EGP allows up to 2 decimal places.")
            .When(x => x.Egp is not null);

        RuleFor(x => x.Eur)
            .GreaterThanOrEqualTo(0).WithMessage("EUR cannot be negative.")
            .PrecisionScale(18, 2, true).WithMessage("EUR allows up to 2 decimal places.")
            .When(x => x.Eur is not null);

        RuleFor(x => x.Usd)
            .GreaterThanOrEqualTo(0).WithMessage("USD cannot be negative.")
            .PrecisionScale(18, 2, true).WithMessage("USD allows up to 2 decimal places.")
            .When(x => x.Usd is not null);

        RuleFor(x => x.ExtraAmounts)
            .Must(list => list!.Count <= 20).WithMessage("Up to 20 extra currencies are allowed.")
            .Must(list => list!
                    .Select(e => CustomsFinanceRules.NormalizeCurrency(e.CurrencyCode))
                    .Distinct(StringComparer.Ordinal)
                    .Count() == list!.Count)
            .WithMessage("Each extra currency can appear only once.")
            .When(x => x.ExtraAmounts is not null);

        RuleForEach(x => x.ExtraAmounts).ChildRules(extra =>
        {
            extra.RuleFor(e => e.CurrencyCode)
                .Must(code => CurrencyCodePattern().IsMatch(CustomsFinanceRules.NormalizeCurrency(code)))
                .WithMessage("Currency codes must be 2 to 6 letters or digits (e.g. GBP).")
                .Must(code => !BaseCurrencies.Contains(CustomsFinanceRules.NormalizeCurrency(code)))
                .WithMessage("EGP, EUR and USD have their own fields; use them instead of an extra currency.");

            extra.RuleFor(e => e.Amount)
                .GreaterThanOrEqualTo(0).WithMessage("Amounts cannot be negative.")
                .PrecisionScale(18, 2, true).WithMessage("Amounts allow up to 2 decimal places.");
        });
    }
}

public sealed class UpdateCustomsFinanceAmountsCommandHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<UpdateCustomsFinanceAmountsCommand, Result>
{
    public async Task<Result> Handle(UpdateCustomsFinanceAmountsCommand cmd, CancellationToken ct)
    {
        if (!await customsFinanceRepository.IsOpenOceanImportAsync(cmd.ShipmentId, ct))
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await customsFinanceRepository.GetForUpdateAsync(cmd.ShipmentId, cmd.Kind, ct);
        if (request is null)
        {
            // Draft, not Pending: Pending is reserved for Restore and would put the shipment on the request list early.
            request = CustomsFinanceRules.New(cmd.ShipmentId, cmd.Kind, CustomsFinanceStatus.Draft);
            customsFinanceRepository.Add(request);
        }
        else if (request.Status is CustomsFinanceStatus.Approved or CustomsFinanceStatus.Disbursed)
        {
            return Result.Failure("Approved finance requests cannot have amounts edited; exclude the request first.");
        }

        // Status (Draft / Pending / Deferred / OnHold) stays as it is.
        request.Egp = cmd.Egp;
        request.Eur = cmd.Eur;
        request.Usd = cmd.Usd;
        request.ItemName = cmd.Kind == CustomsFinanceKind.Arrival
            ? CustomsFinanceItem.Arrival
            : CustomsFinanceRules.Clean(cmd.ItemName);

        // Replace extras: update matching codes in place (keeps the unique index happy), drop the rest, add new ones.
        var wanted = (cmd.ExtraAmounts ?? [])
            .ToDictionary(e => CustomsFinanceRules.NormalizeCurrency(e.CurrencyCode), e => e.Amount, StringComparer.Ordinal);

        foreach (var existing in request.ExtraAmounts.ToList())
        {
            if (wanted.Remove(existing.CurrencyCode, out var amount))
            {
                existing.Amount = amount;
            }
            else
            {
                request.ExtraAmounts.Remove(existing);
                customsFinanceRepository.RemoveExtraAmount(existing);
            }
        }

        foreach (var (code, amount) in wanted)
        {
            var extra = new CustomsFinanceExtraAmount
            {
                Id = Guid.NewGuid(),
                FinanceRequestId = request.Id,
                CurrencyCode = code,
                Amount = amount,
            };
            request.ExtraAmounts.Add(extra);
            customsFinanceRepository.AddExtraAmount(extra);
        }

        request.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        request.UpdatedByName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

public sealed class ApproveCustomsFinanceCommandValidator : AbstractValidator<ApproveCustomsFinanceCommand>
{
    public ApproveCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);
    }
}

public sealed class ExcludeCustomsFinanceCommandValidator : AbstractValidator<ExcludeCustomsFinanceCommand>
{
    public ExcludeCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);

        RuleFor(x => x.DeferredUntilDate)
            .NotNull()
            .When(x => x.Mode == CustomsFinanceExcludeMode.Defer)
            .WithMessage("Choose the date to defer the request to.");

        RuleFor(x => x.DeferredUntilDate)
            .Null()
            .When(x => x.Mode == CustomsFinanceExcludeMode.OnHold)
            .WithMessage("On hold has no defer date.");
    }
}

public sealed class RestoreCustomsFinanceCommandValidator : AbstractValidator<RestoreCustomsFinanceCommand>
{
    public RestoreCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
    }
}

public sealed class ApproveCustomsFinanceBatchCommandValidator : AbstractValidator<ApproveCustomsFinanceBatchCommand>
{
    public ApproveCustomsFinanceBatchCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);

        RuleFor(x => x.ShipmentIds)
            .NotNull()
            .Must(ids => ids.Count > 0).WithMessage("Select at least one shipment.")
            .Must(ids => ids.Count <= 500).WithMessage("Up to 500 shipments can be approved at once.");

        RuleForEach(x => x.ShipmentIds).NotEmpty();
    }
}

public sealed class ApproveCustomsFinanceCommandHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<ApproveCustomsFinanceCommand, Result>
{
    public async Task<Result> Handle(ApproveCustomsFinanceCommand cmd, CancellationToken ct)
    {
        if (!await customsFinanceRepository.IsOpenOceanImportAsync(cmd.ShipmentId, ct))
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await CustomsFinanceRules.GetOrAddAsync(customsFinanceRepository, cmd.ShipmentId, cmd.Kind, ct);
        if (request.Status == CustomsFinanceStatus.Approved)
            return Result.Failure("This finance request is already approved.");
        if (request.Status == CustomsFinanceStatus.Disbursed)
            return Result.Failure(CustomsFinanceRules.AlreadyDisbursed);

        var now = clock.GetUtcNow().UtcDateTime;
        var userName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        request.Status = CustomsFinanceStatus.Approved;
        request.DeferredUntilDate = null;
        request.Note = CustomsFinanceRules.Clean(cmd.Note);
        request.ApprovedAtUtc = now;
        request.ApprovedByName = userName;
        request.UpdatedAtUtc = now;
        request.UpdatedByName = userName;

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

public sealed class ExcludeCustomsFinanceCommandHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<ExcludeCustomsFinanceCommand, Result>
{
    public async Task<Result> Handle(ExcludeCustomsFinanceCommand cmd, CancellationToken ct)
    {
        if (cmd.Mode == CustomsFinanceExcludeMode.Defer &&
            cmd.DeferredUntilDate <= CustomsCairoTime.Today(clock))
            return Result.Failure("The defer date must be after today (Cairo date).");

        if (!await customsFinanceRepository.IsOpenOceanImportAsync(cmd.ShipmentId, ct))
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await CustomsFinanceRules.GetOrAddAsync(customsFinanceRepository, cmd.ShipmentId, cmd.Kind, ct);
        if (request.Status == CustomsFinanceStatus.Disbursed)
            return Result.Failure(CustomsFinanceRules.AlreadyDisbursed);

        var now = clock.GetUtcNow().UtcDateTime;

        request.Status = cmd.Mode == CustomsFinanceExcludeMode.Defer
            ? CustomsFinanceStatus.Deferred
            : CustomsFinanceStatus.OnHold;
        request.DeferredUntilDate = cmd.Mode == CustomsFinanceExcludeMode.Defer ? cmd.DeferredUntilDate : null;
        request.ApprovedAtUtc = null;
        request.ApprovedByName = null;
        request.Note = CustomsFinanceRules.Clean(cmd.Note);
        request.UpdatedAtUtc = now;
        request.UpdatedByName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

public sealed class RestoreCustomsFinanceCommandHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<RestoreCustomsFinanceCommand, Result>
{
    public async Task<Result> Handle(RestoreCustomsFinanceCommand cmd, CancellationToken ct)
    {
        if (!await customsFinanceRepository.IsOpenOceanImportAsync(cmd.ShipmentId, ct))
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await customsFinanceRepository.GetForUpdateAsync(cmd.ShipmentId, cmd.Kind, ct);
        if (request is null ||
            request.Status is not (CustomsFinanceStatus.Deferred or CustomsFinanceStatus.OnHold))
            return Result.Failure("Only a deferred or on-hold finance request can be restored.");

        request.Status = CustomsFinanceStatus.Pending;
        request.DeferredUntilDate = null;
        request.Note = null;
        request.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        request.UpdatedByName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}

public sealed class ApproveCustomsFinanceBatchCommandHandler(
    ICustomsFinanceRepository customsFinanceRepository,
    ICustomsClearanceUnitOfWork customsClearanceUnitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<ApproveCustomsFinanceBatchCommand, Result<CustomsFinanceBatchDto>>
{
    public async Task<Result<CustomsFinanceBatchDto>> Handle(ApproveCustomsFinanceBatchCommand cmd, CancellationToken ct)
    {
        var ids = cmd.ShipmentIds.Distinct().ToList();

        var shipments = await customsFinanceRepository.GetOpenOceanImportShipmentsAsync(ids, ct);
        if (shipments.Count != ids.Count)
            return Result.Failure<CustomsFinanceBatchDto>(
                "Some selected shipments are no longer open Ocean Import shipments; refresh the list and try again.");

        var requests = await customsFinanceRepository.GetManyForUpdateAsync(ids, cmd.Kind, ct);
        if (requests.Count != ids.Count || requests.Any(r => r.Status != CustomsFinanceStatus.Approved))
            return Result.Failure<CustomsFinanceBatchDto>(
                "Some selected requests are no longer in Approved Requests; refresh the list and try again.");

        var now = clock.GetUtcNow().UtcDateTime;
        var today = CustomsCairoTime.Today(clock);
        var userName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        var prefix = $"{(cmd.Kind == CustomsFinanceKind.Arrival ? "ARR" : "REL")}-{today.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-";
        var used = await customsFinanceRepository.GetBatchReferencesAsync(prefix, ct);
        var next = used
            .Select(r => int.TryParse(r.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var shipmentsById = shipments.ToDictionary(s => s.ShipmentId);
        var batch = new CustomsFinanceApprovalBatch
        {
            Id = Guid.NewGuid(),
            ReferenceNumber = prefix + next.ToString("D3", CultureInfo.InvariantCulture),
            Kind = cmd.Kind,
            ApprovedAtUtc = now,
            ApprovedByUserId = CustomsFinanceRules.UserId(currentUser),
            ApprovedByName = userName,
            Note = CustomsFinanceRules.Clean(cmd.Note),
            ShipmentCount = requests.Count,
            TotalEgp = CustomsFinanceRules.SumOrNull(requests.Select(r => r.Egp)),
            TotalEur = CustomsFinanceRules.SumOrNull(requests.Select(r => r.Eur)),
            TotalUsd = CustomsFinanceRules.SumOrNull(requests.Select(r => r.Usd)),
            ExtraTotalsJson = CustomsFinanceAmountsJson.Write(
                requests
                    .SelectMany(r => r.ExtraAmounts)
                    .GroupBy(e => e.CurrencyCode, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount), StringComparer.Ordinal)),
        };

        foreach (var request in requests)
        {
            var shipment = shipmentsById[request.ShipmentId];

            batch.Items.Add(new CustomsFinanceApprovalBatchItem
            {
                Id = Guid.NewGuid(),
                BatchId = batch.Id,
                ShipmentId = shipment.ShipmentId,
                ShipmentNumber = shipment.ShipmentNumber,
                ClientId = shipment.ClientId,
                Mbl = shipment.Mbl,
                ShippingLine = shipment.ShippingLine,
                ItemName = cmd.Kind == CustomsFinanceKind.Arrival ? CustomsFinanceItem.Arrival : request.ItemName,
                ReferenceDate = cmd.Kind == CustomsFinanceKind.Arrival ? shipment.EtaDate : shipment.AtaDate,
                Egp = request.Egp,
                Eur = request.Eur,
                Usd = request.Usd,
                ExtraAmountsJson = CustomsFinanceAmountsJson.Write(
                    request.ExtraAmounts.ToDictionary(e => e.CurrencyCode, e => e.Amount, StringComparer.Ordinal)),
            });

            // Approved timestamp / user are kept; the request leaves Approved Requests for History.
            request.Status = CustomsFinanceStatus.Disbursed;
            request.UpdatedAtUtc = now;
            request.UpdatedByName = userName;
        }

        customsFinanceRepository.AddBatch(batch);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success(new CustomsFinanceBatchDto(
            batch.Id,
            batch.ReferenceNumber,
            batch.Kind,
            batch.ApprovedAtUtc,
            batch.ApprovedByUserId,
            batch.ApprovedByName,
            batch.Note,
            batch.ShipmentCount,
            batch.TotalEgp,
            batch.TotalEur,
            batch.TotalUsd,
            CustomsFinanceAmountsJson.Read(batch.ExtraTotalsJson),
            batch.Items
                .OrderBy(i => i.ShipmentNumber)
                .ThenBy(i => i.Mbl)
                .Select(i => new CustomsFinanceBatchItemDto(
                    i.Id,
                    i.ShipmentId,
                    i.ShipmentNumber,
                    i.ClientId,
                    i.Mbl,
                    i.ShippingLine,
                    i.ItemName,
                    i.ReferenceDate,
                    i.Egp,
                    i.Eur,
                    i.Usd,
                    CustomsFinanceAmountsJson.Read(i.ExtraAmountsJson)))
                .ToList()));
    }
}

internal static class CustomsFinanceRules
{
    public const string NotEligible = "Customs Finance applies only to open Ocean Import shipments.";

    public const string AlreadyDisbursed = "This finance request was already approved in a batch (see History).";

    public static CustomsFinanceRequest New(Guid shipmentId, CustomsFinanceKind kind, CustomsFinanceStatus status) =>
        new()
        {
            Id = Guid.NewGuid(),
            ShipmentId = shipmentId,
            Kind = kind,
            Status = status,
            ItemName = kind == CustomsFinanceKind.Arrival ? CustomsFinanceItem.Arrival : null,
        };

    public static async Task<CustomsFinanceRequest> GetOrAddAsync(
        ICustomsFinanceRepository repository,
        Guid shipmentId,
        CustomsFinanceKind kind,
        CancellationToken ct)
    {
        var request = await repository.GetForUpdateAsync(shipmentId, kind, ct);
        if (request is not null)
            return request;

        request = New(shipmentId, kind, CustomsFinanceStatus.Pending);
        repository.Add(request);
        return request;
    }

    public static async Task<string> UserNameAsync(ICurrentUser currentUser, CancellationToken ct)
    {
        try
        {
            var name = await currentUser.GetUserNameAsync(ct);
            return string.IsNullOrWhiteSpace(name) ? "User" : name.Trim();
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
        {
            return "User";
        }
    }

    public static string? UserId(ICurrentUser currentUser)
    {
        try
        {
            var id = currentUser.UserId;
            return id == Guid.Empty ? null : id.ToString();
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static string NormalizeCurrency(string? code) =>
        (code ?? string.Empty).Trim().ToUpperInvariant();

    // Null when every value is null (no amounts at all), otherwise the sum of the known values.
    public static decimal? SumOrNull(IEnumerable<decimal?> values)
    {
        decimal? total = null;
        foreach (var value in values)
            if (value is { } v)
                total = (total ?? 0) + v;
        return total;
    }

    public static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
