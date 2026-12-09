namespace Identity.Application.Roles;

/// <summary>
/// Role names the platform matches by exact <c>Name</c> (authorization, <c>GetMe</c>,
/// account-manager assignment, <c>IdentitySeeder</c> baseline + legacy migrations).
/// Renaming these, or renaming another role to one of them, would break authorization
/// or make the seeder recreate / migrate / delete roles on the next startup.
/// Keep in sync with <c>IdentitySeeder.BaselineRoles</c> and its legacy role names.
/// </summary>
public static class SystemRoleNames
{
    public const string SuperAdmin = "Super Admin";
    public const string AccountManager = "Account Manager";

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        // Baseline roles seeded by IdentitySeeder
        SuperAdmin,
        AccountManager,
        "Operations",
        "Executive Maritime Transportation",
        "Supervisor Maritime Transportation",
        "FTL Operation Executive",
        "Supervisor FTL Operation",
        "Import Customs Clearance Operation Executive",
        "Export Customs Clearance Operation Executive",
        "Domestic Customs Clearance Operation Executive",
        "Supervisor Customs Clearance Operation",
        "Customs Clearance Manager",
        "Sales",
        "Viewer",
        "Finance Manager",

        // Legacy names IdentitySeeder migrates or deletes on startup
        "Ocean Operations Manager",
        "Ocean Operations Specialist",
        "Customs Clearance Operation Executive"
    };

    public static bool IsReserved(string? name)
        => !string.IsNullOrWhiteSpace(name) && Reserved.Contains(name.Trim());
}
