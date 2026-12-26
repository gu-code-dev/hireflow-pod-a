using HireFlow.Domain.Entities;
using HireFlow.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("Projects");
        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.Description)
            .HasMaxLength(2000)
            .IsRequired();

        b.Property(x => x.RepositoryUrl)
            .HasMaxLength(500);

        b.OwnsMany(x => x.Skills, sb =>
        {
            sb.ToTable("ProjectSkills");
            sb.WithOwner().HasForeignKey("ProjectId");
            sb.Property<int>("Id");
            sb.HasKey("Id");

            sb.Property(s => s.StandardName)
                .HasMaxLength(100)
                .IsRequired();

            sb.HasIndex("ProjectId", nameof(Skill.StandardName))
                .IsUnique()
                .HasDatabaseName("UX_ProjectSkills_ProjectId_StandardName");
        });

        b.Navigation(x => x.Skills)
            .HasField("_skills")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasIndex(x => x.ProfileId)
            .HasDatabaseName("IX_Projects_ProfileId");
    }
}