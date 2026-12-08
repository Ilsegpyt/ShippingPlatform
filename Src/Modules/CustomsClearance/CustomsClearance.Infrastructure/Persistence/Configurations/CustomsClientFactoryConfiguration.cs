using CustomsClearance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomsClearance.Infrastructure.Persistence.Configurations;

public class CustomsClientFactoryConfiguration
    : IEntityTypeConfiguration<CustomsClientFactory>
{
    public void Configure(EntityTypeBuilder<CustomsClientFactory> builder)
    {
        builder.ToTable("CustomsClientFactories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        // The same factory name can exist under two clients (REF).
        builder.HasIndex(x => new { x.ClientId, x.Name })
            .IsUnique();
    }
}
