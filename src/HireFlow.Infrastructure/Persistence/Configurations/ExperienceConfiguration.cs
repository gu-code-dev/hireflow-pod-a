using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class ExperienceConfiguration : IEntityTypeConfiguration<Experience>
{
    public void Configure(EntityTypeBuilder<Experience> b)
    {
        b.ToTable("Experiences", t =>
            t.HasCheckConstraint(
                "CK_Experiences_DateRange",
                "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));

        b.HasKey(x => x.Id);

        b.Property(x => x.CompanyName)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.RoleTitle)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.StartDate)
            .IsRequired();

        b.Property(x => x.Description)
            .HasMaxLength(2000)
            .IsRequired();

        b.HasIndex(x => x.ProfileId)
            .HasDatabaseName("IX_Experiences_ProfileId");
    }
}