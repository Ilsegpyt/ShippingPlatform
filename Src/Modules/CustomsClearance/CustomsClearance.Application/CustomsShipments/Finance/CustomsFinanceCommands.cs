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

// Every command works on one finance request. Id is the shipment id for Arrival and the house id for Release,
// so Arrival and each house's Release are independent.

// Approve: the row leaves the finance request list and moves to Approved Requests.
public sealed record ApproveCustomsFinanceCommand(Guid Id, CustomsFinanceKind Kind, string? Note) : IRequest<Result>;

// Exclude: Defer (back on the request list on DeferredUntilDate). Defer is the only mode.
// From Approved Requests the request is marked Returned (alert for the Finance Request owner).
public sealed record ExcludeCustomsFinanceCommand(
    Guid Id,
    CustomsFinanceKind Kind,
    CustomsFinanceExcludeMode Mode,
    DateOnly? DeferredUntilDate,
    string? Note)
    : IRequest<Result>;

// Restore: an excluded (Deferred) shipment goes back to the request list as Pending.
public sealed record RestoreCustomsFinanceCommand(Guid Id, CustomsFinanceKind Kind) : IRequest<Result>;

// Amounts: editable from Forecast, Finance Request and Excluded (blank = null). Not on Approved / Disbursed requests.
// Items replace the stored items in order (item N -> Ordinal N); each has its own EGP / EUR / USD and extras
// (any currency besides EGP / EUR / USD, unique within the item; items may share a currency).
// Arrival: normalized to one "DTHC" item (at most one item accepted). Release: 0..MaxItems items, each with an
// expense type; an empty list clears every item. Shipment totals are always summed from the items.
public sealed record UpdateCustomsFinanceAmountsCommand(
    Guid Id,
    CustomsFinanceKind Kind,
    IReadOnlyList<CustomsFinanceItemInput>? Items)
    : IRequest<Result>;

// Batch approval (Approved Requests -> History): the selected Approved requests become Disbursed under one reference.
public sealed record ApproveCustomsFinanceBatchCommand(
    CustomsFinanceKind Kind,
    IReadOnlyList<Guid> Ids,
    string? Note)
    : IRequest<Result<CustomsFinanceBatchDto>>;

public sealed class UpdateCustomsFinanceAmountsCommandValidator : AbstractValidator<UpdateCustomsFinanceAmountsCommand>
{
    public UpdateCustomsFinanceAmountsCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();

        RuleFor(x => x.Items)
            .Must(items => items!.Count <= 1)
            .WithMessage("Arrival finance has a single DTHC item.")
            .When(x => x.Kind == CustomsFinanceKind.Arrival && x.Items is not null);

        RuleFor(x => x.Items)
            .Must(items => items!.Count <= CustomsFinanceItem.MaxItems)
            .WithMessage($"Up to {CustomsFinanceItem.MaxItems} items are allowed per request.")
            .When(x => x.Items is not null);

        RuleForEach(x => x.Items)
            .NotNull()
            .SetValidator(new CustomsFinanceItemInputValidator());

        // Arrival is always "DTHC" (the name sent is ignored); every Release item needs its expense type.
        RuleForEach(x => x.Items)
            .Must(item => item is null || !string.IsNullOrWhiteSpace(item.ItemName))
            .WithMessage("Choose the item / expense type for every Release item.")
            .When(x => x.Kind == CustomsFinanceKind.Release);
    }
}

public sealed partial class CustomsFinanceItemInputValidator : AbstractValidator<CustomsFinanceItemInput>
{
    private static readonly string[] BaseCurrencies = ["EGP", "EUR", "USD"];

    [GeneratedRegex("^[A-Z0-9]{2,6}$")]
    private static partial Regex CurrencyCodePattern();

    // Parameterless: validators are registered in DI by assembly scan. Kind-specific rules live on the command validator.
    public CustomsFinanceItemInputValidator()
    {
        RuleFor(x => x.ItemName).MaximumLength(150).WithMessage("Item names allow up to 150 characters.");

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
            .Must(list => list!.Count <= CustomsFinanceItem.MaxExtraCurrencies)
            .WithMessage($"Up to {CustomsFinanceItem.MaxExtraCurrencies} extra currencies are allowed per item.")
            .Must(list => list!
                    .Select(e => CustomsFinanceRules.NormalizeCurrency(e?.CurrencyCode))
                    .Distinct(StringComparer.Ordinal)
                    .Count() == list!.Count)
            .WithMessage("Each extra currency can appear only once within an item.")
            .When(x => x.ExtraAmounts is not null);

        RuleForEach(x => x.ExtraAmounts).NotNull().ChildRules(extra =>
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
        var target = await customsFinanceRepository.GetOpenTargetAsync(cmd.Id, cmd.Kind, ct);
        if (target is null)
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await customsFinanceRepository.GetForUpdateAsync(cmd.Id, cmd.Kind, ct);
        if (request is null)
        {
            // Draft, not Pending: Pending is reserved for Restore and would put the shipment on the request list early.
            request = CustomsFinanceRules.New(target, cmd.Kind, CustomsFinanceStatus.Draft);
            customsFinanceRepository.Add(request);
        }
        else if (request.Status is CustomsFinanceStatus.Approved or CustomsFinanceStatus.Disbursed)
        {
            return Result.Failure("Approved finance requests cannot have amounts edited; exclude the request first.");
        }

        // Status (Draft / Pending / Deferred) stays as it is.
        var inputs = cmd.Items ?? [];
        if (cmd.Kind == CustomsFinanceKind.Arrival)
        {
            // Always exactly one "DTHC" item (blank amounts when none were sent).
            var first = inputs.Count > 0 ? inputs[0] : null;
            inputs = [new CustomsFinanceItemInput(CustomsFinanceItem.Arrival, first?.Egp, first?.Eur, first?.Usd, first?.ExtraAmounts)];
        }

        // Item N is written to Ordinal N. Existing rows keep their Ordinal and are updated in place, extra ordinals
        // are deleted and missing ones added, so the unique (FinanceRequestId, Ordinal) index never sees a clash.
        var existingByOrdinal = request.Items.ToDictionary(i => i.Ordinal);

        for (var index = 0; index < inputs.Count; index++)
        {
            var input = inputs[index];
            var ordinal = index + 1;

            if (!existingByOrdinal.Remove(ordinal, out var item))
            {
                item = new CustomsFinanceRequestItem
                {
                    Id = Guid.NewGuid(),
                    FinanceRequestId = request.Id,
                    Ordinal = ordinal,
                };
                request.Items.Add(item);
                customsFinanceRepository.AddItem(item);
            }

            // Release names are required by the validator, so Clean never yields null here.
            item.ItemName = cmd.Kind == CustomsFinanceKind.Arrival
                ? CustomsFinanceItem.Arrival
                : CustomsFinanceRules.Clean(input.ItemName) ?? CustomsFinanceItem.Other;
            item.Egp = input.Egp;
            item.Eur = input.Eur;
            item.Usd = input.Usd;
            SyncExtras(item, input.ExtraAmounts);
        }

        foreach (var stale in existingByOrdinal.Values)
        {
            foreach (var extra in stale.ExtraAmounts.ToList())
                customsFinanceRepository.RemoveExtraAmount(extra);

            request.Items.Remove(stale);
            customsFinanceRepository.RemoveItem(stale);
        }

        request.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        request.UpdatedByName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    // Replace an item's extras: update matching codes in place (keeps the per-item unique index happy),
    // drop the rest, add new ones.
    private void SyncExtras(CustomsFinanceRequestItem item, IReadOnlyList<CustomsFinanceExtraAmountInput>? extras)
    {
        var wanted = (extras ?? [])
            .ToDictionary(e => CustomsFinanceRules.NormalizeCurrency(e.CurrencyCode), e => e.Amount, StringComparer.Ordinal);

        foreach (var existing in item.ExtraAmounts.ToList())
        {
            if (wanted.Remove(existing.CurrencyCode, out var amount))
            {
                existing.Amount = amount;
            }
            else
            {
                item.ExtraAmounts.Remove(existing);
                customsFinanceRepository.RemoveExtraAmount(existing);
            }
        }

        foreach (var (code, amount) in wanted)
        {
            var extra = new CustomsFinanceExtraAmount
            {
                Id = Guid.NewGuid(),
                FinanceRequestItemId = item.Id,
                CurrencyCode = code,
                Amount = amount,
            };
            item.ExtraAmounts.Add(extra);
            customsFinanceRepository.AddExtraAmount(extra);
        }
    }
}

public sealed class ApproveCustomsFinanceCommandValidator : AbstractValidator<ApproveCustomsFinanceCommand>
{
    public ApproveCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);
    }
}

public sealed class ExcludeCustomsFinanceCommandValidator : AbstractValidator<ExcludeCustomsFinanceCommand>
{
    public ExcludeCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Mode).IsInEnum().WithMessage("Defer is the only way to exclude a finance request.");
        RuleFor(x => x.Note).MaximumLength(500);

        RuleFor(x => x.DeferredUntilDate)
            .NotNull()
            .WithMessage("Choose the date to defer the request to.");
    }
}

public sealed class RestoreCustomsFinanceCommandValidator : AbstractValidator<RestoreCustomsFinanceCommand>
{
    public RestoreCustomsFinanceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
    }
}

public sealed class ApproveCustomsFinanceBatchCommandValidator : AbstractValidator<ApproveCustomsFinanceBatchCommand>
{
    public ApproveCustomsFinanceBatchCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);

        RuleFor(x => x.Ids)
            .NotNull()
            .Must(ids => ids.Count > 0).WithMessage("Select at least one shipment.")
            .Must(ids => ids.Count <= 500).WithMessage("Up to 500 shipments can be approved at once.");

        RuleForEach(x => x.Ids).NotEmpty();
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
        var target = await customsFinanceRepository.GetOpenTargetAsync(cmd.Id, cmd.Kind, ct);
        if (target is null)
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await CustomsFinanceRules.GetOrAddAsync(customsFinanceRepository, target, cmd.Kind, ct);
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
        request.ReturnedAtUtc = null;
        request.ReturnedByName = null;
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
        if (cmd.DeferredUntilDate <= CustomsCairoTime.Today(clock))
            return Result.Failure("The defer date must be after today (Cairo date).");

        var target = await customsFinanceRepository.GetOpenTargetAsync(cmd.Id, cmd.Kind, ct);
        if (target is null)
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await CustomsFinanceRules.GetOrAddAsync(customsFinanceRepository, target, cmd.Kind, ct);
        if (request.Status == CustomsFinanceStatus.Disbursed)
            return Result.Failure(CustomsFinanceRules.AlreadyDisbursed);

        var note = CustomsFinanceRules.Clean(cmd.Note);
        var fromApproved = request.Status == CustomsFinanceStatus.Approved;

        var now = clock.GetUtcNow().UtcDateTime;
        var userName = await CustomsFinanceRules.UserNameAsync(currentUser, ct);

        if (fromApproved)
        {
            request.ReturnedAtUtc = now;
            request.ReturnedByName = userName;
        }
        else if (!target.IsClosed &&
                 (request.Status != CustomsFinanceStatus.Deferred || request.DeferredUntilDate <= CustomsCairoTime.Today(clock)))
        {
            // A Closed shipment keeps the mark: it is what keeps the request on the lists.
            // Deferred from the Finance Request list by its owner: the alert is handled.
            // (Still excluded = a repeated exclude from a stale screen; the alert stays.)
            request.ReturnedAtUtc = null;
            request.ReturnedByName = null;
        }

        request.Status = CustomsFinanceStatus.Deferred;
        request.DeferredUntilDate = cmd.DeferredUntilDate;
        request.ApprovedAtUtc = null;
        request.ApprovedByName = null;
        // A blank reason keeps the stored one only on a repeated exclude; the approval note is never shown as the reason.
        request.Note = note ?? (!fromApproved && request.ReturnedAtUtc is not null ? request.Note : null);
        request.UpdatedAtUtc = now;
        request.UpdatedByName = userName;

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
        var target = await customsFinanceRepository.GetOpenTargetAsync(cmd.Id, cmd.Kind, ct);
        if (target is null)
            return Result.Failure(CustomsFinanceRules.NotEligible);

        var request = await customsFinanceRepository.GetForUpdateAsync(cmd.Id, cmd.Kind, ct);
        if (request is null ||
            request.Status != CustomsFinanceStatus.Deferred)
            return Result.Failure("Only a deferred finance request can be restored.");

        request.Status = CustomsFinanceStatus.Pending;
        request.DeferredUntilDate = null;
        if (request.ReturnedAtUtc is null)
            request.Note = null; // excluded from Approved Requests: the reason stays with the alert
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
        var ids = cmd.Ids.Distinct().ToList();

        var targets = await customsFinanceRepository.GetOpenTargetsAsync(ids, cmd.Kind, ct);
        if (targets.Count != ids.Count)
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

        var targetsById = targets.ToDictionary(t => t.Id);
        var batch = new CustomsFinanceApprovalBatch
        {
            Id = Guid.NewGuid(),
            ReferenceNumber = prefix + next.ToString("D3", CultureInfo.InvariantCulture),
            Kind = cmd.Kind,
            ApprovedAtUtc = now,
            ApprovedByUserId = CustomsFinanceRules.UserId(currentUser),
            ApprovedByName = userName,
            Note = CustomsFinanceRules.Clean(cmd.Note),
            ShipmentCount = requests.Select(r => r.ShipmentId).Distinct().Count(),
        };

        // Shipment and batch totals are summed from the items.
        var allItems = requests.SelectMany(r => r.Items).ToList();
        batch.TotalEgp = CustomsFinanceRules.SumOrNull(allItems.Select(i => i.Egp));
        batch.TotalEur = CustomsFinanceRules.SumOrNull(allItems.Select(i => i.Eur));
        batch.TotalUsd = CustomsFinanceRules.SumOrNull(allItems.Select(i => i.Usd));
        batch.ExtraTotalsJson = CustomsFinanceAmountsJson.Write(CustomsFinanceRules.SumExtras(allItems.SelectMany(i => i.ExtraAmounts)));

        foreach (var request in requests)
        {
            var target = targetsById[request.HouseId ?? request.ShipmentId];
            var items = request.Items.OrderBy(i => i.Ordinal).ToList();

            var batchItem = new CustomsFinanceApprovalBatchItem
            {
                Id = Guid.NewGuid(),
                BatchId = batch.Id,
                ShipmentId = target.ShipmentId,
                HouseId = target.HouseId,
                ShipmentNumber = target.ShipmentNumber,
                ClientId = target.ClientId,
                Mbl = target.Mbl,
                ShippingLine = target.ShippingLine,
                ReferenceDate = cmd.Kind == CustomsFinanceKind.Arrival ? target.EtaDate : target.AtaDate,
                Egp = CustomsFinanceRules.SumOrNull(items.Select(i => i.Egp)),
                Eur = CustomsFinanceRules.SumOrNull(items.Select(i => i.Eur)),
                Usd = CustomsFinanceRules.SumOrNull(items.Select(i => i.Usd)),
                ExtraAmountsJson = CustomsFinanceAmountsJson.Write(CustomsFinanceRules.SumExtras(items.SelectMany(i => i.ExtraAmounts))),
            };

            foreach (var item in items)
            {
                batchItem.Lines.Add(new CustomsFinanceApprovalBatchItemLine
                {
                    Id = Guid.NewGuid(),
                    BatchItemId = batchItem.Id,
                    Ordinal = item.Ordinal,
                    ItemName = cmd.Kind == CustomsFinanceKind.Arrival ? CustomsFinanceItem.Arrival : item.ItemName,
                    Egp = item.Egp,
                    Eur = item.Eur,
                    Usd = item.Usd,
                    ExtraAmountsJson = CustomsFinanceAmountsJson.Write(CustomsFinanceRules.SumExtras(item.ExtraAmounts)),
                });
            }

            batch.Items.Add(batchItem);

            // Approved timestamp / user are kept; the request leaves Approved Requests for History.
            request.Status = CustomsFinanceStatus.Disbursed;
            request.UpdatedAtUtc = now;
            request.UpdatedByName = userName;
        }

        customsFinanceRepository.AddBatch(batch);

        await customsClearanceUnitOfWork.SaveChangesAsync(ct);

        var houses = await customsFinanceRepository.GetHousesAsync(targets.Select(t => t.ShipmentId).Distinct().ToList(), ct);
        return Result.Success(CustomsFinanceBatchMapping.ToDto(batch, houses));
    }
}

internal static class CustomsFinanceRules
{
    public const string NotEligible = "Customs Finance applies only to open Ocean Import shipments.";

    public const string AlreadyDisbursed = "This finance request was already approved in a batch (see History).";

    // Arrival starts with its single (blank) "DTHC" item; Release starts with no items.
    // Added through the repository with the request (DbSet.Add tracks the whole graph).
    public static CustomsFinanceRequest New(CustomsFinanceTarget target, CustomsFinanceKind kind, CustomsFinanceStatus status)
    {
        var request = new CustomsFinanceRequest
        {
            Id = Guid.NewGuid(),
            ShipmentId = target.ShipmentId,
            HouseId = target.HouseId,
            Kind = kind,
            Status = status,
        };

        if (kind == CustomsFinanceKind.Arrival)
        {
            request.Items.Add(new CustomsFinanceRequestItem
            {
                Id = Guid.NewGuid(),
                FinanceRequestId = request.Id,
                Ordinal = 1,
                ItemName = CustomsFinanceItem.Arrival,
            });
        }

        return request;
    }

    // Per-currency sums of extra amounts (codes are already normalized).
    public static IReadOnlyDictionary<string, decimal> SumExtras(IEnumerable<CustomsFinanceExtraAmount> extras) =>
        extras
            .GroupBy(e => e.CurrencyCode, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount), StringComparer.Ordinal);

    public static async Task<CustomsFinanceRequest> GetOrAddAsync(
        ICustomsFinanceRepository repository,
        CustomsFinanceTarget target,
        CustomsFinanceKind kind,
        CancellationToken ct)
    {
        var request = await repository.GetForUpdateAsync(target.Id, kind, ct);
        if (request is not null)
            return request;

        request = New(target, kind, CustomsFinanceStatus.Pending);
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
