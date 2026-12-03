using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class CustomsFinanceRequestItemConfiguration
    : IEntityTypeConfiguration<CustomsFinanceRequestItem>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceRequestItem> builder)
    {
        builder.ToTable("CustomsFinanceRequestItems", table =>
        {
            table.HasCheckConstraint(
                "CK_CustomsFinanceRequestItems_Ordinal",
                "[Ordinal] >= 1");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequestItems_Egp",
                "[Egp] IS NULL OR [Egp] >= 0");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequestItems_Eur",
                "[Eur] IS NULL OR [Eur] >= 0");

            table.HasCheckConstraint(
                "CK_CustomsFinanceRequestItems_Usd",
                "[Usd] IS NULL OR [Usd] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Ordinal)
            .IsRequired();

        // "DTHC" for Arrival; the expense type (or custom description) for Release.
        builder.Property(x => x.ItemName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Egp)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Eur)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Usd)
            .HasColumnType("decimal(18,2)");

        builder.HasMany(x => x.ExtraAmounts)
            .WithOne()
            .HasForeignKey(x => x.FinanceRequestItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.FinanceRequestId, x.Ordinal })
            .IsUnique()
            .HasDatabaseName("UX_CustomsFinanceRequestItems_FinanceRequestId_Ordinal");
    }
}
