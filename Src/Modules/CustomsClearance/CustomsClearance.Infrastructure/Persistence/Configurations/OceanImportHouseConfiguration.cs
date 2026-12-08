using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class OceanImportHouseConfiguration
    : IEntityTypeConfiguration<OceanImportHouse>
{
    public void Configure(EntityTypeBuilder<OceanImportHouse> builder)
    {
        builder.ToTable("OceanImportHouses", table =>
        {
            table.HasCheckConstraint(
                "CK_OceanImportHouses_Ordinal",
                "[Ordinal] >= 1");

            table.HasCheckConstraint(
                "CK_OceanImportHouses_AcidNumber",
                "[AcidNumber] IS NULL OR (LEN([AcidNumber]) = 19 AND [AcidNumber] NOT LIKE '%[^0-9]%')");

            table.HasCheckConstraint(
                "CK_OceanImportHouses_Track",
                "[Track] IS NULL OR [Track] IN ('Blue', 'Yellow', 'Green', 'Red', 'GreenImports')");
        });

        builder.HasKey(x => x.Id);

        // The factory name comes from CustomsClientFactories through FactoryId.
        builder.Ignore(x => x.Factory);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false)
            .IsRequired();

        // Same lengths as the OceanImportDetails / CustomsShipments columns they come from.
        builder.Property(x => x.AcidNumber)
            .HasMaxLength(19);

        builder.Property(x => x.CertificateNumber)
            .HasMaxLength(120);

        builder.Property(x => x.Track)
            .HasMaxLength(30);

        builder.Property(x => x.CustomsDeclarations)
            .HasMaxLength(500);

        builder.Property(x => x.Hbl)
            .HasMaxLength(120);

        builder.Property(x => x.Commodity)
            .HasMaxLength(500);

        builder.Property(x => x.MissingDocs)
            .HasMaxLength(2000);

        builder.Property(x => x.InspectionDate)
            .HasColumnType("date");

        builder.Property(x => x.CurrentStage)
            .HasMaxLength(200);

        builder.HasIndex(x => new { x.ShipmentId, x.Ordinal })
            .IsUnique();

        builder.HasIndex(x => x.AcidNumber)
            .IsUnique()
            .HasDatabaseName("UX_OceanImportHouses_AcidNumber")
            .HasFilter("[IsDeleted] = 0 AND [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''");

        builder.HasIndex(x => x.Hbl)
            .IsUnique()
            .HasDatabaseName("UX_OceanImportHouses_Hbl")
            .HasFilter("[IsDeleted] = 0 AND [Hbl] IS NOT NULL AND [Hbl] <> ''");

        // Not unique: a certificate may repeat, only not together with the same shipment number (checked in code).
        builder.HasIndex(x => x.CertificateNumber);

        builder.HasIndex(x => x.ClientId);

        builder.HasOne<CustomsShipment>()
            .WithMany()
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<CustomsClientFactory>()
            .WithMany()
            .HasForeignKey(x => x.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // The shipment already cascades to its logs; SQL Server allows only one cascade path.
        builder.HasMany(x => x.UpdateLogs)
            .WithOne()
            .HasForeignKey(x => x.HouseId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
