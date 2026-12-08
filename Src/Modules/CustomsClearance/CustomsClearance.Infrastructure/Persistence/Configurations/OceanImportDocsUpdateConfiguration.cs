using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class OceanImportDocsUpdateConfiguration
    : IEntityTypeConfiguration<OceanImportDocsUpdate>
{
    public void Configure(EntityTypeBuilder<OceanImportDocsUpdate> builder)
    {
        builder.ToTable("OceanImportDocsUpdates");

        builder.HasKey(x => x.Id);

        // The house already knows its shipment.
        builder.Ignore(x => x.ShipmentId);

        builder.Property(x => x.UpdateText)
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => new { x.HouseId, x.UpdatedAtUtc });

        builder.HasOne<OceanImportHouse>()
            .WithMany()
            .HasForeignKey(x => x.HouseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
