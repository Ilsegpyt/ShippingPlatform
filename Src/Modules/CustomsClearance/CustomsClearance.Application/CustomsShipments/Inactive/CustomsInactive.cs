using CustomsClearance.Domain.Enums;

namespace CustomsClearance.Application.CustomsShipments.Inactive;

// Which date the Inactive archive range filter applies to.
public enum CustomsInactiveDateType
{
    Inactive, // DeletedAtUtc (falls back to CreatedAtUtc)
    Created,  // CreatedAtUtc
}

// Filters of the paged Inactive archive. ReportType null = all reports; ReportTypes (when set) further limits
// the result to the reports the caller may access.
// FromUtc is inclusive, ToUtcExclusive exclusive (Cairo calendar days turned into UTC instants).
public sealed record CustomsInactiveFilter(
    ReportType? ReportType,
    string? Search,
    string? InactiveBy,
    CustomsInactiveDateType DateType,
    DateTime? FromUtc,
    DateTime? ToUtcExclusive,
    IReadOnlyCollection<ReportType>? ReportTypes = null);

// One row of the grouped counts query.
public sealed record CustomsShipmentCountRow(
    ReportType ReportType,
    CustomsShipmentStatus Status,
    bool IsDeleted,
    int Count);
