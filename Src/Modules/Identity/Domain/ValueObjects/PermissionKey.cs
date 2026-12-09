using BuildingBlocks.Domain;

namespace Identity.Domain.ValueObjects;

public sealed class PermissionKey : ValueObject
{
    public string Value { get; }

    private PermissionKey(string value) => Value = value;

    public static PermissionKey Of(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "Permission key cannot be empty.",
                nameof(value));

        return new PermissionKey(
            value.Trim().ToLowerInvariant());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}


public static class PermissionCatalog
{
    // Content
    public static readonly PermissionKey ContentView =
        PermissionKey.Of("content.view");

    public static readonly PermissionKey ContentCreate =
        PermissionKey.Of("content.create");

    public static readonly PermissionKey ContentEdit =
        PermissionKey.Of("content.edit");

    public static readonly PermissionKey ContentDelete =
        PermissionKey.Of("content.delete");

    public static readonly PermissionKey ContentImagesUpload =
        PermissionKey.Of("content.images.upload");


    // Website - Agent Applications
    public static readonly PermissionKey AgentApplicationsCreate =
        PermissionKey.Of("website.agentapplications.create");

    public static readonly PermissionKey AgentApplicationsView =
        PermissionKey.Of("website.agentapplications.view");


    // Website - Branches
    public static readonly PermissionKey BranchesCreate =
        PermissionKey.Of("website.branches.create");

    public static readonly PermissionKey BranchesDelete =
        PermissionKey.Of("website.branches.delete");

    public static readonly PermissionKey BranchesView =
        PermissionKey.Of("website.branches.view");

    public static readonly PermissionKey BranchesRestore =
        PermissionKey.Of("website.branches.restore");

    public static readonly PermissionKey BranchesEdit =
        PermissionKey.Of("website.branches.edit");


    // Transporters
    public static readonly PermissionKey TransportersView =
        PermissionKey.Of("transporters.transporters.view");

    public static readonly PermissionKey TransportersCreate =
        PermissionKey.Of("transporters.transporters.create");

    public static readonly PermissionKey TransportersEdit =
        PermissionKey.Of("transporters.transporters.edit");

    public static readonly PermissionKey TransportersApproveRates =
        PermissionKey.Of("transporters.rates.approve");


    // Customs Clearance
    public static readonly PermissionKey CustomsShipmentsView =
        PermissionKey.Of("customsclearance.shipments.view");

    public static readonly PermissionKey CustomsShipmentsCreate =
        PermissionKey.Of("customsclearance.shipments.create");

    public static readonly PermissionKey CustomsShipmentsEdit =
        PermissionKey.Of("customsclearance.shipments.edit");

    public static readonly PermissionKey CustomsShipmentsClose =
        PermissionKey.Of("customsclearance.shipments.close");

    // Soft delete: moves a shipment to the read-only Inactive archive.
    public static readonly PermissionKey CustomsShipmentsDelete =
        PermissionKey.Of("customsclearance.shipments.delete");

    // Customs Finance (Super Admin only for now)
    public static readonly PermissionKey CustomsFinanceView =
        PermissionKey.Of("customsclearance.finance.view");

    public static readonly PermissionKey CustomsFinanceEdit =
        PermissionKey.Of("customsclearance.finance.edit");

    // Take over another user's soft lock on a customs shipment (managers).
    public static readonly PermissionKey CustomsShipmentsTakeOver =
        PermissionKey.Of("customsclearance.shipments.takeover");

    // Closed Ocean Import COST STATUS: Sent first, then Received by a different user (Super Admin exempt).
    public static readonly PermissionKey CustomsCostStatusSent =
        PermissionKey.Of("customsclearance.coststatus.sent");

    public static readonly PermissionKey CustomsCostStatusReceived =
        PermissionKey.Of("customsclearance.coststatus.received");

    // Report-type scopes: which Customs reports (Data Entry, Closed and Inactive archives) a role may access.
    // Every customs shipment endpoint also checks the scope of the shipment's ReportType (Super Admin bypasses).
    public static readonly PermissionKey CustomsOceanImportView =
        PermissionKey.Of("customsclearance.oceanimport.view");

    public static readonly PermissionKey CustomsOceanExportView =
        PermissionKey.Of("customsclearance.oceanexport.view");

    public static readonly PermissionKey CustomsDomesticView =
        PermissionKey.Of("customsclearance.domestic.view");

    // Customs Dashboard (/customs-clearance/dashboard). Super Admin only for now.
    public static readonly PermissionKey CustomsDashboardView =
        PermissionKey.Of("customsclearance.dashboard.view");


    // Website - Contact Inquiries
    public static readonly PermissionKey ContactInquiriesCreate =
        PermissionKey.Of("website.contactinquiries.create");

    public static readonly PermissionKey ContactInquiriesView =
        PermissionKey.Of("website.contactinquiries.view");


    // Website - Quote Requests
    public static readonly PermissionKey QuoteRequestsCreate =
        PermissionKey.Of("website.quoterequests.create");

    public static readonly PermissionKey QuoteRequestsView =
        PermissionKey.Of("website.quoterequests.view");


    // Website - Recruitment Applications
    public static readonly PermissionKey RecruitmentApplicationsCreate =
        PermissionKey.Of("website.recruitmentapplications.create");

    public static readonly PermissionKey RecruitmentApplicationsView =
        PermissionKey.Of("website.recruitmentapplications.view");

    public static readonly PermissionKey RecruitmentApplicationsCvDownload =
        PermissionKey.Of("website.recruitmentapplications.cv.download");


    // Account Manager Assignment
    public static readonly PermissionKey CustomersAssignAccountManager =
        PermissionKey.Of("customers.accountmanager.assign");


    // Identity
    public static readonly PermissionKey UsersCreate =
        PermissionKey.Of("identity.users.create");

    public static readonly PermissionKey UsersEdit =
        PermissionKey.Of("identity.users.edit");

    public static readonly PermissionKey UsersSuspend =
        PermissionKey.Of("identity.users.suspend");

    public static readonly PermissionKey UsersDelete =
        PermissionKey.Of("identity.users.delete");

    public static readonly PermissionKey RolesManage =
        PermissionKey.Of("identity.roles.manage");

    public static readonly PermissionKey UsersView =
        PermissionKey.Of("identity.users.view");




    // SubAccounts
    public static readonly PermissionKey SubAccountsView =
        PermissionKey.Of("identity.subaccounts.view");

    public static readonly PermissionKey SubAccountsCreate =
        PermissionKey.Of("identity.subaccounts.create");

    public static readonly PermissionKey SubAccountsEdit =
        PermissionKey.Of("identity.subaccounts.edit");

    public static readonly PermissionKey SubAccountsDelete =
        PermissionKey.Of("identity.subaccounts.delete");

    public static readonly PermissionKey SubAccountsSuspend =
        PermissionKey.Of("identity.subaccounts.suspend");


    // Customers
    public static readonly PermissionKey CustomersView =
        PermissionKey.Of("customers.view");


    public static readonly PermissionKey CustomersCreate =
        PermissionKey.Of("customers.create");

    public static readonly PermissionKey CustomersEdit =
        PermissionKey.Of("customers.edit");

    public static readonly PermissionKey CustomersSuspend =
        PermissionKey.Of("customers.suspend");

    public static readonly PermissionKey CustomersDelete =
        PermissionKey.Of("customers.delete");

    public static readonly PermissionKey CustomersImpersonate =
        PermissionKey.Of("customers.impersonate");

    public static readonly PermissionKey ImpersonatedCustomerView =
      PermissionKey.Of("customers.impersonation.view");

    // Operations
    public static readonly PermissionKey OperationsView =
    PermissionKey.Of("operations.view");

    public static readonly PermissionKey OperationsCreate =
        PermissionKey.Of("operations.create");

    public static readonly PermissionKey OperationsEdit =
        PermissionKey.Of("operations.edit");

    public static readonly PermissionKey OperationsDelete =
        PermissionKey.Of("operations.delete");

    public static readonly PermissionKey OperationsDeliver =
        PermissionKey.Of("operations.deliver");

    public static readonly PermissionKey OperationsReopen =
        PermissionKey.Of("operations.reopen");

    // Scoped access to the Destinations lookup only (view, add, edit; no deactivate).
    public static readonly PermissionKey OperationsDestinationsManage =
        PermissionKey.Of("operations.destinations.manage");

    // FTL Operations
    public static readonly PermissionKey FtlOperationsView =
        PermissionKey.Of("operations.ftl.view");

    public static readonly PermissionKey FtlOperationsCreate =
        PermissionKey.Of("operations.ftl.create");

    public static readonly PermissionKey FtlOperationsEdit =
        PermissionKey.Of("operations.ftl.edit");

    public static readonly PermissionKey FtlOperationsDelete =
        PermissionKey.Of("operations.ftl.delete");

    public static readonly PermissionKey FtlOperationsDeliver =
        PermissionKey.Of("operations.ftl.deliver");

    public static readonly PermissionKey FtlOperationsReopen =
        PermissionKey.Of("operations.ftl.reopen");




    // Reports
    public static readonly PermissionKey ReportsView =
        PermissionKey.Of("reports.view");

    public static readonly PermissionKey ReportsUpload =
        PermissionKey.Of("reports.upload");

    public static readonly PermissionKey ReportsDownload =
        PermissionKey.Of("reports.download");


    // Notifications
    public static readonly PermissionKey NotificationsView =
        PermissionKey.Of("notifications.view");





    // Permissions available to Executive Maritime Transportation (formerly Ocean Operations Specialist)
    public static readonly IReadOnlyCollection<PermissionKey> ExecutiveMaritimeTransportationPermissions =
    [
        OperationsView,
        OperationsCreate,
        OperationsEdit,
        OperationsDelete,
        OperationsDeliver
    ];

    [Obsolete("Use ExecutiveMaritimeTransportationPermissions instead.")]
    public static readonly IReadOnlyCollection<PermissionKey> OceanOperationsSpecialistPermissions =
        ExecutiveMaritimeTransportationPermissions;

    // Permissions available to Supervisor Maritime Transportation (formerly Ocean Operations Manager)
    public static readonly IReadOnlyCollection<PermissionKey> SupervisorMaritimeTransportationPermissions =
    [
        OperationsView,
        OperationsCreate,
        OperationsEdit,
        OperationsDelete,
        OperationsDeliver,
        OperationsReopen,
        ReportsView,
        ReportsUpload,
        ReportsDownload
    ];

    [Obsolete("Use SupervisorMaritimeTransportationPermissions instead.")]
    public static readonly IReadOnlyCollection<PermissionKey> OceanOperationsManagerPermissions =
        SupervisorMaritimeTransportationPermissions;

    // Permissions available to FTL Operation Executive
    public static readonly IReadOnlyCollection<PermissionKey> FtlOperationExecutivePermissions =
    [
        FtlOperationsView,
        FtlOperationsCreate,
        FtlOperationsEdit,
        FtlOperationsDelete,
        FtlOperationsDeliver,
        FtlOperationsReopen
    ];

    // Permissions available to Supervisor FTL Operation
    public static readonly IReadOnlyCollection<PermissionKey> SupervisorFtlOperationPermissions =
    [
        FtlOperationsView,
        FtlOperationsCreate,
        FtlOperationsEdit,
        FtlOperationsDelete,
        FtlOperationsDeliver,
        FtlOperationsReopen,
        OperationsDestinationsManage,
        ReportsView,
        ReportsUpload,
        ReportsDownload
    ];

    // Base customs shipment actions shared by the three scoped executive roles
    // (+ Closed Ocean Import Cost Status Sent / Received).
    private static readonly PermissionKey[] CustomsExecutiveBasePermissions =
    [
        CustomsShipmentsView,
        CustomsShipmentsCreate,
        CustomsShipmentsEdit,
        CustomsShipmentsClose,
        CustomsShipmentsDelete,
        CustomsCostStatusSent,
        CustomsCostStatusReceived
    ];

    // Permissions available to Import Customs Clearance Operation Executive (Ocean Import only)
    public static readonly IReadOnlyCollection<PermissionKey> ImportCustomsClearanceOperationExecutivePermissions =
        [.. CustomsExecutiveBasePermissions, CustomsOceanImportView];

    // Permissions available to Export Customs Clearance Operation Executive (Ocean Export only)
    public static readonly IReadOnlyCollection<PermissionKey> ExportCustomsClearanceOperationExecutivePermissions =
        [.. CustomsExecutiveBasePermissions, CustomsOceanExportView];

    // Permissions available to Domestic Customs Clearance Operation Executive (Domestic only)
    public static readonly IReadOnlyCollection<PermissionKey> DomesticCustomsClearanceOperationExecutivePermissions =
        [.. CustomsExecutiveBasePermissions, CustomsDomesticView];

    // Permissions available to Supervisor Customs Clearance Operation: all reports + take over
    // + Customs Dashboard + Customs Finance. The Platform Dashboard (reports.*) is temporarily NOT granted.
    public static readonly IReadOnlyCollection<PermissionKey> SupervisorCustomsClearanceOperationPermissions =
    [
        CustomsShipmentsView,
        CustomsShipmentsCreate,
        CustomsShipmentsEdit,
        CustomsShipmentsClose,
        CustomsShipmentsDelete,
        CustomsShipmentsTakeOver,
        CustomsOceanImportView,
        CustomsOceanExportView,
        CustomsDomesticView,
        CustomsDashboardView,
        CustomsFinanceView,
        CustomsFinanceEdit,
        CustomsCostStatusSent,
        CustomsCostStatusReceived
    ];

    // Revoked from Supervisor Customs Clearance Operation on already-seeded databases (no Platform Dashboard for now).
    public static readonly IReadOnlyCollection<PermissionKey> SupervisorCustomsClearanceOperationRevokedPermissions =
    [
        ReportsView,
        ReportsUpload,
        ReportsDownload
    ];

    // Permissions available to Customs Clearance Manager: everything in FCL (same as Supervisor Maritime
    // Transportation) and everything in Customs Clearance. The Supplementary Data page stays Super Admin only
    // (checked in its endpoints). No FTL.
    public static readonly IReadOnlyCollection<PermissionKey> CustomsClearanceManagerPermissions =
    [
        .. SupervisorMaritimeTransportationPermissions,
        CustomsShipmentsView,
        CustomsShipmentsCreate,
        CustomsShipmentsEdit,
        CustomsShipmentsClose,
        CustomsShipmentsDelete,
        CustomsShipmentsTakeOver,
        CustomsOceanImportView,
        CustomsOceanExportView,
        CustomsDomesticView,
        CustomsDashboardView,
        CustomsFinanceView,
        CustomsFinanceEdit,
        CustomsCostStatusSent,
        CustomsCostStatusReceived
    ];

    // The three customs report-type scopes.
    public static readonly IReadOnlyCollection<PermissionKey> CustomsReportScopePermissions =
    [
        CustomsOceanImportView,
        CustomsOceanExportView,
        CustomsDomesticView
    ];

    // Permissions available to SubAccounts
    public static readonly IReadOnlyCollection<PermissionKey> SubAccountPermissions =
    [
        ReportsView,
        ReportsDownload
    ];


    // Permissions available to Account Managers
    public static readonly IReadOnlyCollection<PermissionKey> AccountManagerPermissions =
    [
        ReportsView,
        ReportsUpload,
        CustomersView,
    ];


    // Permissions available to Customer Owners
    public static readonly IReadOnlyCollection<PermissionKey> CustomerOwnerPermissions =
    [
        CustomersEdit,

        SubAccountsView,
        SubAccountsCreate,
        SubAccountsEdit,
        SubAccountsDelete,
        SubAccountsSuspend,


        ReportsView,
        ReportsDownload,

        NotificationsView,


    ];


    // All known permissions
    public static IReadOnlyCollection<PermissionKey> All { get; } = new[]
    {
        // Content
        ContentView,
        ContentCreate,
        ContentEdit,
        ContentDelete,
        ContentImagesUpload,


        // Website - Agent Applications
        AgentApplicationsCreate,
        AgentApplicationsView,

        // Website - Branches
        BranchesCreate,
        BranchesDelete,
        BranchesView,
        BranchesRestore,
        BranchesEdit,

        // Transporters
        TransportersView,
        TransportersCreate,
        TransportersEdit,
        TransportersApproveRates,

        // Customs Clearance
        CustomsShipmentsView,
        CustomsShipmentsCreate,
        CustomsShipmentsEdit,
        CustomsShipmentsClose,
        CustomsShipmentsDelete,
        CustomsFinanceView,
        CustomsFinanceEdit,
        CustomsShipmentsTakeOver,
        CustomsCostStatusSent,
        CustomsCostStatusReceived,
        CustomsOceanImportView,
        CustomsOceanExportView,
        CustomsDomesticView,
        CustomsDashboardView,

        // Website - Contact Inquiries
        ContactInquiriesCreate,
        ContactInquiriesView,

        // Website - Quote Requests
        QuoteRequestsCreate,
        QuoteRequestsView,

        // Website - Recruitment Applications
        RecruitmentApplicationsCreate,
        RecruitmentApplicationsView,
        RecruitmentApplicationsCvDownload,


        CustomersAssignAccountManager,


        // Identity
        UsersCreate,
        UsersEdit,
        UsersSuspend,
        UsersDelete,
        RolesManage,
        UsersView,


        // SubAccounts
        //SubAccountsView,
        //SubAccountsCreate,
        //SubAccountsEdit,
        //SubAccountsDelete,
        //SubAccountsSuspend,


        // Customers
        CustomersView,
        CustomersCreate,
        CustomersEdit,
        CustomersSuspend,
        CustomersDelete,
        CustomersImpersonate,


    

        // Operations
        OperationsDeliver,
        OperationsReopen,

        // Reports
        ReportsView,
        ReportsUpload,
        ReportsDownload,

        //Operations
        OperationsView,
        OperationsCreate,
        OperationsEdit,
        OperationsDelete,
        OperationsDeliver, // ???
        OperationsReopen,
        OperationsDestinationsManage,

        // Notifications
        NotificationsView,


        // FTL Operations
        FtlOperationsView,
        FtlOperationsCreate,
        FtlOperationsEdit,
        FtlOperationsDelete,
        FtlOperationsDeliver,
        FtlOperationsReopen,

        ImpersonatedCustomerView
    };
}