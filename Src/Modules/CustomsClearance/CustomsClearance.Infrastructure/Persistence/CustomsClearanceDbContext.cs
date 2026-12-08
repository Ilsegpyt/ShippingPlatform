using CustomsClearance.Application.Abstractions;
using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomsClearance.Infrastructure.Persistence;

public class CustomsClearanceDbContext : DbContext, ICustomsClearanceUnitOfWork
{
    public CustomsClearanceDbContext(DbContextOptions<CustomsClearanceDbContext> options)
        : base(options)
    {
    }

    public DbSet<CustomsShipment> CustomsShipments => Set<CustomsShipment>();
    public DbSet<OceanImportDetails> OceanImportDetails => Set<OceanImportDetails>();
    public DbSet<OceanExportDetails> OceanExportDetails => Set<OceanExportDetails>();
    public DbSet<DomesticImportDetails> DomesticImportDetails => Set<DomesticImportDetails>();
    public DbSet<CustomsContainer> CustomsContainers => Set<CustomsContainer>();
    public DbSet<CustomsUpdateLog> CustomsUpdateLogs => Set<CustomsUpdateLog>();
    public DbSet<OceanImportHouse> OceanImportHouses => Set<OceanImportHouse>();
    public DbSet<OceanImportSupplementary> OceanImportSupplementary => Set<OceanImportSupplementary>();
    public DbSet<OceanImportHouseSupplementary> OceanImportHouseSupplementary => Set<OceanImportHouseSupplementary>();
    public DbSet<OceanImportDocsUpdate> OceanImportDocsUpdates => Set<OceanImportDocsUpdate>();
    public DbSet<CustomsClientFactory> CustomsClientFactories => Set<CustomsClientFactory>();
    public DbSet<CustomsFinanceRequest> CustomsFinanceRequests => Set<CustomsFinanceRequest>();
    public DbSet<CustomsFinanceRequestItem> CustomsFinanceRequestItems => Set<CustomsFinanceRequestItem>();
    public DbSet<CustomsFinanceExtraAmount> CustomsFinanceExtraAmounts => Set<CustomsFinanceExtraAmount>();
    public DbSet<CustomsFinanceApprovalBatch> CustomsFinanceApprovalBatches => Set<CustomsFinanceApprovalBatch>();
    public DbSet<CustomsFinanceApprovalBatchItem> CustomsFinanceApprovalBatchItems => Set<CustomsFinanceApprovalBatchItem>();
    public DbSet<CustomsFinanceApprovalBatchItemLine> CustomsFinanceApprovalBatchItemLines => Set<CustomsFinanceApprovalBatchItemLine>();

    // Houses may exchange HB/Ls in one save. SQL Server checks the unique index after each UPDATE, so an HB/L that
    // moves to another house is cleared first, in the same transaction.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var changed = ChangeTracker.Entries<OceanImportHouse>()
            .Where(x => x.State == EntityState.Modified && x.Property(h => h.Hbl).IsModified)
            .ToList();

        var newHbls = changed
            .Select(x => x.Entity.Hbl)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var movedFrom = changed
            .Where(x => x.Property(h => h.Hbl).OriginalValue is { } old && newHbls.Contains(old))
            .Select(x => x.Entity.Id)
            .ToList();

        if (movedFrom.Count == 0)
            return await base.SaveChangesAsync(cancellationToken);

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);

        await OceanImportHouses
            .Where(x => movedFrom.Contains(x.Id))
            .ExecuteUpdateAsync(x => x.SetProperty(h => h.Hbl, (string?)null), cancellationToken);

        var saved = await base.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return saved;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("customs");

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CustomsClearanceDbContext).Assembly);
    }
}
