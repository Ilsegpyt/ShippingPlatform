using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class CustomsFinanceRequestConfiguration
    : IEntityTypeConfiguration<CustomsFinanceRequest>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceRequest> builder)
    {
        builder.ToTable("CustomsFinanceRequests", table =>
        {
            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_Status",
                "[Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold', 'Draft', 'Disbursed')");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_Kind",
                "[Kind] IN ('Arrival', 'Release')");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_DeferredUntilDate",
                "[Status] <> 'Deferred' OR [DeferredUntilDate] IS NOT NULL");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_Egp",
                "[Egp] IS NULL OR [Egp] >= 0");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_Eur",
                "[Eur] IS NULL OR [Eur] >= 0");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequests_Usd",
                "[Usd] IS NULL OR [Usd] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // One shipment can have one Arrival and one Release request.
        builder.HasOne<CustomsShipment>()
            .WithMany()
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Kind)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.DeferredUntilDate)
            .HasColumnType("date");

        builder.Property(x => x.Note)
            .HasMaxLength(500);

        builder.Property(x => x.ItemName)
            .HasMaxLength(150);

        builder.Property(x => x.Egp)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Eur)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Usd)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.ApprovedByName)
            .HasMaxLength(200);

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedByName)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasMany(x => x.ExtraAmounts)
            .WithOne()
            .HasForeignKey(x => x.FinanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.ShipmentId, x.Kind })
            .IsUnique()
            .HasDatabaseName("UX_CustomsFinanceRequests_ShipmentId_Kind");

        builder.HasIndex(x => new { x.Kind, x.Status, x.DeferredUntilDate })
            .HasDatabaseName("IX_CustomsFinanceRequests_Kind_Status_DeferredUntilDate");
    }
}
