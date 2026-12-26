using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class SkillDefinitionConfiguration : IEntityTypeConfiguration<SkillDefinition>
{
    public void Configure(EntityTypeBuilder<SkillDefinition> b)
    {
        b.ToTable("Skills");
        b.HasKey(x => x.Id);

        b.Property(x => x.StandardName)
            .HasMaxLength(100)
            .IsRequired();

        b.HasIndex(x => x.StandardName)
            .IsUnique()
            .HasDatabaseName("UX_Skills_StandardName");
    }
}