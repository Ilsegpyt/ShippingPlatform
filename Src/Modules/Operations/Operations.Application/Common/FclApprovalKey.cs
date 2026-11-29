using Operations.Domain.Common;

namespace Operations.Application.Common;

/// <summary>Builds the globally unique FCL approval key: CNTR|M/BL|BOOKING.</summary>
public static class FclApprovalKey
{
    public static string Create(string containerNumber, string mblNumber, string bookingNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(mblNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(bookingNumber);

        return string.Join('|', Normalize(containerNumber), Normalize(mblNumber), Normalize(bookingNumber));
    }

    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return IdentifierNormalizer.Normalize(value) ?? string.Empty;
    }
}
