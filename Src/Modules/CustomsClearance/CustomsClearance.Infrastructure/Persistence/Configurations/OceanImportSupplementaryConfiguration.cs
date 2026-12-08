using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class OceanImportSupplementaryConfiguration
    : IEntityTypeConfiguration<OceanImportSupplementary>
{
    public void Configure(EntityTypeBuilder<OceanImportSupplementary> builder)
    {
        builder.ToTable("OceanImportSupplementary");

        builder.HasKey(x => x.ShipmentId);

        builder.Property(x => x.Incoterms)
            .HasMaxLength(10);

        builder.Property(x => x.Pol)
            .HasMaxLength(200);

        builder.Property(x => x.CustomsStartDate)
            .HasColumnType("date");

        builder.Property(x => x.CustomsReleasedDate)
            .HasColumnType("date");

        builder.Property(x => x.DeliverToFactoryDate)
            .HasColumnType("date");

        builder.Property(x => x.DthcPaidDate)
            .HasColumnType("date");

        builder.Property(x => x.Version)
            .IsConcurrencyToken();

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(200);

        // Linked to the house, not to this row.
        builder.Ignore(x => x.Houses);

        builder.HasOne<CustomsShipment>()
            .WithOne()
            .HasForeignKey<OceanImportSupplementary>(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
