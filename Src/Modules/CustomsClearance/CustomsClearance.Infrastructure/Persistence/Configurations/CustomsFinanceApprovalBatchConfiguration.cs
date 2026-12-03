using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class CustomsFinanceApprovalBatchConfiguration
    : IEntityTypeConfiguration<CustomsFinanceApprovalBatch>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceApprovalBatch> builder)
    {
        builder.ToTable("CustomsFinanceApprovalBatches", table =>
        {
            table.HasCheckConstraint(
                "CK_CustomsFinanceApprovalBatches_Kind",
                "[Kind] IN ('Arrival', 'Release')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ReferenceNumber)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.Kind)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApprovedAtUtc)
            .IsRequired();

        builder.Property(x => x.ApprovedByUserId)
            .HasMaxLength(128);

        builder.Property(x => x.ApprovedByName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Note)
            .HasMaxLength(500);

        builder.Property(x => x.TotalEgp)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TotalEur)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.TotalUsd)
            .HasColumnType("decimal(18,2)");

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ReferenceNumber)
            .IsUnique()
            .HasDatabaseName("UX_CustomsFinanceApprovalBatches_ReferenceNumber");

        builder.HasIndex(x => new { x.Kind, x.ApprovedAtUtc })
            .HasDatabaseName("IX_CustomsFinanceApprovalBatches_Kind_ApprovedAtUtc");
    }
}

public class CustomsFinanceApprovalBatchItemConfiguration
    : IEntityTypeConfiguration<CustomsFinanceApprovalBatchItem>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceApprovalBatchItem> builder)
    {
        builder.ToTable("CustomsFinanceApprovalBatchItems");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ShipmentNumber)
            .HasMaxLength(120);

        builder.Property(x => x.Mbl)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.ShippingLine)
            .HasMaxLength(200);

        builder.Property(x => x.ReferenceDate)
            .HasColumnType("date");

        builder.Property(x => x.Egp)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Eur)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Usd)
            .HasColumnType("decimal(18,2)");

        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.BatchItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ShipmentId)
            .HasDatabaseName("IX_CustomsFinanceApprovalBatchItems_ShipmentId");
    }
}

public class CustomsFinanceApprovalBatchItemLineConfiguration
    : IEntityTypeConfiguration<CustomsFinanceApprovalBatchItemLine>
{
    public void Configure(EntityTypeBuilder<CustomsFinanceApprovalBatchItemLine> builder)
    {
        builder.ToTable("CustomsFinanceApprovalBatchItemLines", table =>
        {
            table.HasCheckConstraint(
                "CK_CustomsFinanceApprovalBatchItemLines_Ordinal",
                "[Ordinal] >= 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Ordinal)
            .IsRequired();

        builder.Property(x => x.ItemName)
            .HasMaxLength(150);

        builder.Property(x => x.Egp)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Eur)
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Usd)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(x => new { x.BatchItemId, x.Ordinal })
            .IsUnique()
            .HasDatabaseName("UX_CustomsFinanceApprovalBatchItemLines_BatchItemId_Ordinal");
    }
}
