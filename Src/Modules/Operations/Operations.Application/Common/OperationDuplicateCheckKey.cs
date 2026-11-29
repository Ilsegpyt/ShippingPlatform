using Operations.Domain.Common;

namespace Operations.Application.Common;

/// <summary>
/// Creates normalized duplicate keys for completed Import/Export identifiers.
/// </summary>
public static class OperationDuplicateCheckKey
{
    public static string? Create(
        string? shipmentNumber,
        string? documentNumber,
        string? certificateNumber)
    {
        if (string.IsNullOrWhiteSpace(shipmentNumber) ||
            string.IsNullOrWhiteSpace(documentNumber) ||
            string.IsNullOrWhiteSpace(certificateNumber))
        {
            return null;
        }

        return string.Join(
            '|',
            Normalize(shipmentNumber),
            Normalize(documentNumber),
            Normalize(certificateNumber));
    }

    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return IdentifierNormalizer.Normalize(value) ?? string.Empty;
    }
}