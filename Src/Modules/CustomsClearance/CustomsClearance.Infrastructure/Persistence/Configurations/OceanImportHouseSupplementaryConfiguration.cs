using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class OceanImportHouseSupplementaryConfiguration
    : IEntityTypeConfiguration<OceanImportHouseSupplementary>
{
    public void Configure(EntityTypeBuilder<OceanImportHouseSupplementary> builder)
    {
        builder.ToTable("OceanImportHouseSupplementary", table =>
        {
            table.HasCheckConstraint(
                "CK_OceanImportHouseSupplementary_CiValueUsd",
                "[CiValueUsd] IS NULL OR [CiValueUsd] >= 0");
        });

        builder.HasKey(x => x.HouseId);

        builder.Property(x => x.Shipper)
            .HasMaxLength(300);

        builder.Property(x => x.Invoice)
            .HasMaxLength(200);

        builder.Property(x => x.CiValueUsd)
            .HasPrecision(15, 2);

        builder.Property(x => x.ReceivedDocs)
            .HasMaxLength(2000);

        builder.Property(x => x.ReceivedForm4Date)
            .HasColumnType("date");

        builder.Property(x => x.UnreceivedDocs)
            .HasMaxLength(2000);

        builder.HasOne<OceanImportHouse>()
            .WithOne()
            .HasForeignKey<OceanImportHouseSupplementary>(x => x.HouseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
