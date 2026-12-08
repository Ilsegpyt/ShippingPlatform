using System.Text.Json;
using System.Text.Json.Nodes;
using CustomsClearance.Application.CustomsShipments.Houses;

namespace Api.Modules.CustomsClearance.CustomsShipments;

// Adds "shipmentType", "factory" (first house), "houses" and "storageFreeTime" to a shipment's JSON.
// The first three are null when the shipment has no type.
// The first house's fields also go into "oceanImportDetails", where the screens read a single-house shipment.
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

        if (breakdown is not null && row["oceanImportDetails"] is JsonObject details)
        {
            var first = breakdown.FirstHouse;

            details["acidNumber"] = first.AcidNumber;
            details["hbl"] = first.Hbl;
            details["customsDeclarations"] = first.CustomsDeclarations;
            details["commodity"] = first.Commodity;
            details["missingDocs"] = first.MissingDocs;
            details["track"] = first.Track;
            details["inspectionDate"] = JsonSerializer.SerializeToNode(first.InspectionDate, options);
            details["currentStage"] = first.CurrentStage;
        }

        return row;
    }
}
