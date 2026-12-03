using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class CustomsFinanceExtraAmountConfiguration
    : IEntityTypeConfiguration<CustomsFinanceExtraAmount>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceExtraAmount> builder)
    {
        builder.ToTable("CustomsFinanceExtraAmounts", table =>
        {
            table.HasCheckConstraint(
                "CK_CustomsFinanceExtraAmounts_Amount",
                "[Amount] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.CurrencyCode)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        // Unique per item: two items of the same request may both carry e.g. GBP.
        builder.HasIndex(x => new { x.FinanceRequestItemId, x.CurrencyCode })
            .IsUnique()
            .HasDatabaseName("UX_CustomsFinanceExtraAmounts_FinanceRequestItemId_CurrencyCode");
    }
}
