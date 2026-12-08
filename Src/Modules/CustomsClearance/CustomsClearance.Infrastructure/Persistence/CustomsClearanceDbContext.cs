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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("customs");

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CustomsClearanceDbContext).Assembly);
    }
}
