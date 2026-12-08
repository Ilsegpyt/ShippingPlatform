using CustomsClearance.Domain.Entities;
using CustomsClearance.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class OceanImportDetailsConfiguration
    : IEntityTypeConfiguration<OceanImportDetails>
{
    public void Configure(EntityTypeBuilder<OceanImportDetails> builder)
    {
        builder.ToTable("OceanImportDetails", table =>
        {
            table.HasCheckConstraint(
                "CK_OceanImportDetails_ClearanceType",
                "[ClearanceType] IN ('Final', 'Transit', 'Drawback', 'Temporary', 'Personal', 'Exemptions', 'CustomsSuspense', 'RepairAndReturn', 'DisplayAndReturn')");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_ShipmentType",
                "[ShipmentType] IS NULL OR [ShipmentType] IN ('BackToBack', 'Direct', 'Consolidation', 'Lcl')");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_StorageFreeTime",
                "[StorageFreeTime] IS NULL OR [StorageFreeTime] >= 0");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_NumberOfContainers",
                "[NumberOfContainers] IS NULL OR [NumberOfContainers] BETWEEN 1 AND 10000");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_FreeTime",
                "[FreeTime] IS NULL OR [FreeTime] >= 0");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_ContainerType",
                "[ContainerType] IS NULL OR [ContainerType] IN ('DryStandard20', 'DryStandard40', 'DryHigh40', 'DryHigh45', 'ReeferStandard20', 'ReeferHigh40', 'OpenTop20', 'OpenTop40', 'OpenTopHigh40', 'FlatStandard40', 'FlatHigh40', 'Flat20', 'Tank20', 'Tank40', '20', '40', '40 HC', '45 HC')");

            table.HasCheckConstraint(
                "CK_OceanImportDetails_FclSuggestionStatus",
                "[FclSuggestionStatus] IN ('None', 'Pending', 'Approved', 'Dismissed')");
        });

        builder.HasKey(x => x.ShipmentId);

        builder.Property(x => x.ShipmentType)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.ClearanceType)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.Mbl)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.ContainerType)
            .HasMaxLength(30);

        builder.Property(x => x.ShippingLine)
            .HasMaxLength(200);

        builder.Property(x => x.Pod)
            .HasMaxLength(200);

        builder.Property(x => x.Terminal)
            .HasMaxLength(200);

        builder.Property(x => x.EtaDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.AtaDate)
            .HasColumnType("date");

        builder.Property(x => x.DateOfFreeTimeEnd)
            .HasColumnType("date");

        builder.Property(x => x.DoDate)
            .HasColumnType("date");

        builder.Property(x => x.FclSuggestionStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(FclSuggestionStatus.None)
            .HasSentinel(FclSuggestionStatus.None)
            .IsRequired();

        builder.Property(x => x.FclDecidedByName)
            .HasMaxLength(200);

        builder.HasIndex(x => x.FclSuggestionStatus)
            .HasDatabaseName("IX_OceanImportDetails_FclSuggestionStatus");

        builder.HasIndex(x => x.Mbl)
            .IsUnique()
            .HasDatabaseName("UX_OceanImportDetails_Mbl")
            .HasFilter("[IsDeleted] = 0 AND [Mbl] IS NOT NULL AND [Mbl] <> ''");
    }
}
