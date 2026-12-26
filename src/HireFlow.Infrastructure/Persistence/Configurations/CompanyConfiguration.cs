using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.ToTable("Companies");
        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.Industry)
            .HasMaxLength(150)
            .IsRequired();

        b.Property(x => x.WebsiteUrl)
            .HasMaxLength(500);

        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("UX_Companies_Name");
    }
}