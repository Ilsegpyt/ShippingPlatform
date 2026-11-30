using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Operations.Domain.Entities.Fcl;

namespace Operations.Infrastructure.Persistence.Configurations;

public sealed class OperationConfiguration : IEntityTypeConfiguration<Operation>
{
    public void Configure(EntityTypeBuilder<Operation> builder)
    {
        builder.HasKey(x => x.Id);

        // -------------------------
        // Properties
        // -------------------------

        builder.Property(x => x.ClientId)
            .IsRequired();

        builder.Property(x => x.ShippingLineId)
            .IsRequired();

        builder.Property(x => x.OperationType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Source)
            .IsRequired()
            .HasConversion(
                source => source.ToString().ToLowerInvariant(),
                source => Enum.Parse<Operations.Domain.Enums.OperationSource>(source, ignoreCase: true))
            .HasMaxLength(20)
            .HasDefaultValue(Operations.Domain.Enums.OperationSource.Form);

        builder.ToTable("Operations", table =>
        {
            table.HasCheckConstraint(
                "CK_Operations_Source",
                "[Source] IN ('form', 'import', 'fcl', 'customsclearance')");
        });

        builder.Property(x => x.ShipmentNumber)
            .HasMaxLength(120);

        builder.HasIndex(x => x.ShipmentNumber)
            .IsUnique()
            .HasDatabaseName("UX_Operations_ShipmentNumber")
            .HasFilter("[IsDeleted] = 0 AND [ShipmentNumber] IS NOT NULL");

        builder.Property(x => x.CertificateNumber)
            .HasMaxLength(80);

        builder.Property(x => x.DuplicateCheckKey)
            .HasMaxLength(400);

        builder.HasIndex(x => new { x.OperationType, x.DuplicateCheckKey })
            .IsUnique()
            .HasDatabaseName("UX_Operations_OperationType_DuplicateCheckKey")
            .HasFilter("[DuplicateCheckKey] IS NOT NULL");

        builder.HasIndex(x => new { x.OperationType, x.IsDeleted, x.Status, x.CreatedAtUtc })
            .HasDatabaseName("IX_Operations_Type_Deleted_Status_Created");

        builder.Property(x => x.DeliveredByUserId)
            .HasMaxLength(128);

        builder.Property(x => x.DeliveredByName)
            .HasMaxLength(200);

        builder.Property(x => x.ReopenedByUserId)
            .HasMaxLength(128);

        builder.Property(x => x.ReopenReason)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(x => x.CreatedByUserId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.CreatedByName)
            .IsRequired()
            .HasMaxLength(200);


        // -------------------------
        // Audit
        // -------------------------

        builder.Property(x => x.CreatedByUserId)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.CreatedByName)
            .IsRequired()
            .HasMaxLength(200);

       

        // -------------------------
        // Soft Delete
        // -------------------------

        builder.Property(x => x.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.DeletedAtUtc)
            .HasColumnType("datetime2");

        builder.Property(x => x.DeletedByUserId);

        builder.Property(x => x.DeletedByName)
            .HasMaxLength(200);

        // -------------------------
        // Concurrency / Soft Lock
        // -------------------------

        builder.Property(x => x.LockedByUserId);

        builder.Property(x => x.LockedByName)
            .HasMaxLength(200);

        builder.Property(x => x.LockedAtUtc)
            .HasColumnType("datetime2");

        builder.HasQueryFilter(x => !x.IsDeleted);

        // -------------------------
        // Relationships
        // -------------------------

        builder.HasOne(x => x.ShippingLine)
            .WithMany()
            .HasForeignKey(x => x.ShippingLineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Containers)
            .WithOne(x => x.Operation)
            .HasForeignKey(x => x.OperationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ImportDetails)
            .WithOne(x => x.Operation)
            .HasForeignKey<ImportDetails>(x => x.OperationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ExportDetails)
            .WithOne(x => x.Operation)
            .HasForeignKey<ExportDetails>(x => x.OperationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}