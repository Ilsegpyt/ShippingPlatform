using CustomsClearance.Application.Abstractions.Repositories;
using CustomsClearance.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence.Repositories;

public sealed class OceanImportSupplementaryRepository(CustomsClearanceDbContext dbContext)
    : IOceanImportSupplementaryRepository
{
    public async Task<OceanImportSupplementary?> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken ct = default)
    {
        var supplementary = await dbContext.OceanImportSupplementary
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ShipmentId == shipmentId, ct);

        if (supplementary is not null)
            supplementary.Houses = await HousesOf(shipmentId).AsNoTracking().ToListAsync(ct);

        return supplementary;
    }

    // Saves here, not in the handler: a lost race shows up only as an exception of this save.
    public async Task<bool> TrySaveAsync(
        OceanImportSupplementary supplementary,
        int expectedVersion,
        CancellationToken ct = default)
    {
        var existing = await dbContext.OceanImportSupplementary
            .FirstOrDefaultAsync(x => x.ShipmentId == supplementary.ShipmentId, ct);

        if ((existing?.Version ?? 0) != expectedVersion)
            return false;

        supplementary.Version = expectedVersion + 1;

        if (existing is null)
            dbContext.OceanImportSupplementary.Add(supplementary);
        else
            dbContext.Entry(existing).CurrentValues.SetValues(supplementary);

        var existingHouses = await HousesOf(supplementary.ShipmentId).ToDictionaryAsync(x => x.HouseId, ct);

        foreach (var house in supplementary.Houses)
        {
            if (existingHouses.TryGetValue(house.HouseId, out var existingHouse))
                dbContext.Entry(existingHouse).CurrentValues.SetValues(house);
            else
                dbContext.OceanImportHouseSupplementary.Add(house);
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 }) // Both users made the first save
        {
            return false;
        }
    }

    public void AddDocsUpdate(OceanImportDocsUpdate update)
    {
        dbContext.OceanImportDocsUpdates.Add(update);
    }

    public async Task<IReadOnlyList<OceanImportDocsUpdate>> GetDocsUpdatesAsync(
        IReadOnlyCollection<Guid> houseIds,
        CancellationToken ct = default)
    {
        return await dbContext.OceanImportDocsUpdates
            .AsNoTracking()
            .Where(x => houseIds.Contains(x.HouseId))
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(ct);
    }

    private IQueryable<OceanImportHouseSupplementary> HousesOf(Guid shipmentId) =>
        dbContext.OceanImportHouseSupplementary
            .Where(x => dbContext.OceanImportHouses.Any(h => h.Id == x.HouseId && h.ShipmentId == shipmentId));
}
