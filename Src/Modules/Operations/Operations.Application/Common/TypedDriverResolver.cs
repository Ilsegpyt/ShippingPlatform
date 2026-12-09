using Operations.Application.Abstractions;
using Operations.Domain.Common;
using Operations.Domain.Entities.Fcl;

namespace Operations.Application.Common;

/// <summary>
/// Adds a driver typed on an FCL container to the drivers list. The mobile number identifies the driver,
/// so a number that is already listed is never added again.
/// </summary>
public sealed class TypedDriverResolver(IDriverRepository driverRepository)
{
    private readonly Dictionary<string, Driver> _added = [];

    /// <returns>The listed driver's id, or null when the driver stays on the container only.</returns>
    public async Task<Guid?> ResolveAsync(string? driverName, string? driverMobile, CancellationToken ct)
    {
        var name = driverName?.Trim();
        var mobile = IdentifierNormalizer.Normalize(driverMobile);

        if (string.IsNullOrEmpty(name) || mobile is null || !IsMobile(mobile))
            return null;

        var listed = _added.GetValueOrDefault(mobile) ?? await driverRepository.GetByMobileAsync(mobile, ct);

        if (listed is not null)
        {
            var isSameDriver = listed.IsActive && !listed.IsDeleted &&
                string.Equals(listed.Name.Trim(), name, StringComparison.OrdinalIgnoreCase);
            return isSameDriver ? listed.Id : null;
        }

        var driver = Driver.Create(mobile, name, mobile);
        await driverRepository.AddAsync(driver, ct);
        _added[mobile] = driver;
        return driver.Id;
    }

    private static bool IsMobile(string value)
    {
        var digits = value.StartsWith('+') ? value[1..] : value;
        return digits.Length is >= 9 and <= 15 && digits.All(char.IsAsciiDigit);
    }
}
