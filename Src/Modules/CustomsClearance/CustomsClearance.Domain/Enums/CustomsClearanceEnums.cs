namespace CustomsClearance.Domain.Enums;

public enum ReportType
{
    OceanImport = 1,
    OceanExport = 2,
    Domestic = 3
}

public enum CustomsShipmentStatus
{
    Open = 1,
    Closed = 2
}

// Ocean Import shipment type. Only Consolidation has more than one house.
public enum OceanImportShipmentType
{
    BackToBack = 1,
    Direct = 2,
    Consolidation = 3,
    Lcl = 4
}

// Customs clearance regime, shared by Ocean Import and Ocean Export.
public enum CustomsClearanceType
{
    Final = 1,
    Transit = 2,
    Drawback = 3,
    Temporary = 4,
    Personal = 5,
    Exemptions = 6,
    CustomsSuspense = 7,
    RepairAndReturn = 8,
    DisplayAndReturn = 9
}

// Ocean Export certification route; CustomsArea applies only to Bosla.
public enum OceanExportCertificationType
{
    Certificate = 1,
    Bosla = 2
}

// Ocean import customs track (stored as text, nullable). Inspection date applies only to Red and GreenImports.
public static class OceanImportTrack
{
    public const string Blue = "Blue";
    public const string Yellow = "Yellow";
    public const string Green = "Green";
    public const string Red = "Red";
    public const string GreenImports = "GreenImports";

    public static readonly IReadOnlyList<string> All = [Blue, Yellow, Green, Red, GreenImports];

    public static bool IsValid(string? track) => track is not null && All.Contains(track);

    public static bool AllowsInspection(string? track) => track is Red or GreenImports;
}

// Ocean import current stage that closes the shipment automatically (manual close is disabled for Ocean import).
public static class OceanImportStage
{
    public const string PortReleasePending =
        "Storage charges have been paid, and the shipment is currently pending port release";

    public static bool ClosesShipment(string? stage) =>
        stage is not null &&
        string.Equals(stage.Trim(), PortReleasePending, StringComparison.OrdinalIgnoreCase);

    public const string InspectionReportPending =
        "Inspection has been completed, and we are waiting for the inspection report to be Approved";

    // Reaching this stage or any later one (the same six as CustomsReleaseStage.Qualifying, through port release)
    // suggests the shipment to FCL (Customs Suggestions tab), once only — so a skipped Inspection stage is not missed.
    public static bool SuggestsFcl(string? stage) =>
        stage is not null &&
        CustomsReleaseStage.Qualifying.Contains(stage.Trim(), StringComparer.OrdinalIgnoreCase);
}

// FCL suggestion lifecycle of an Ocean Import shipment: None -> Pending -> Approved | Dismissed (never re-opened).
public enum FclSuggestionStatus
{
    None = 0,
    Pending = 1,
    Approved = 2,
    Dismissed = 3
}

// Customs Finance decision for an Open Ocean Import shipment (no row = never decided).
// Pending is set by Restore; Deferred returns to the request list on DeferredUntilDate.
public enum CustomsFinanceStatus
{
    Pending = 1,
    Approved = 2,
    Deferred = 3,
    // 4 was OnHold (removed; existing rows were moved back to Pending). Do not reuse.
    Draft = 5, // amounts saved from Forecast before any finance decision; treated like "no decision"
    Disbursed = 6 // confirmed from Approved Requests (Screen 3) into an approval batch (History, Screen 4)
}

// Which finance request of a shipment: Arrival (DTHC, driven by ETA) or Release (customs release, driven by ATA + stage).
public enum CustomsFinanceKind
{
    Arrival = 1,
    Release = 2
}

// Ocean Import current stages that qualify a shipment for the Release finance forecast (trimmed match).
public static class CustomsReleaseStage
{
    public const string PricingCompleted =
        "Customs Pricing has been completed, and customs duties are pending approval.";

    public const string AwaitingClientConfirmation = "Awaiting Client's Confirmation of Customs Duties";

    public const string DutiesPaid = "The Duties have been Paid & Waiting for Release the Cargo";

    public static readonly string[] Qualifying =
    [
        OceanImportStage.InspectionReportPending,
        "Under Customs Pricing Procedures",
        PricingCompleted,
        AwaitingClientConfirmation,
        DutiesPaid,
        OceanImportStage.PortReleasePending,
    ];

    // Release Request tab (no decision yet): once pricing is completed the shipment stays
    // in Request while it moves on to the client-confirmation / duties-paid stages.
    public static readonly string[] Request =
    [
        PricingCompleted,
        AwaitingClientConfirmation,
        DutiesPaid,
    ];
}
