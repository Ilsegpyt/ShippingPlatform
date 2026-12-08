using System.Text.Json;
using System.Text.Json.Nodes;
using CustomsClearance.Application.CustomsShipments.Houses;

namespace Api.Modules.CustomsClearance.CustomsShipments;

// Adds "shipmentType", "factory" (first house), "houses" and "storageFreeTime" to a shipment's JSON.
// The first three are null when the shipment has no type.
public static class OceanImportBreakdownJson
{
    public static JsonObject AddBreakdown(
        this JsonObject row,
        OceanImportBreakdownDto? breakdown,
        JsonSerializerOptions options)
    {
        var houses = breakdown is { Houses.Count: > 0 } ? breakdown.Houses : null;

        row["shipmentType"] = JsonSerializer.SerializeToNode(breakdown?.ShipmentType, options);
        row["factory"] = houses?[0].Factory;
        row["houses"] = houses is null ? null : JsonSerializer.SerializeToNode(houses, options);
        row["storageFreeTime"] = breakdown?.StorageFreeTime;

        return row;
    }
}
