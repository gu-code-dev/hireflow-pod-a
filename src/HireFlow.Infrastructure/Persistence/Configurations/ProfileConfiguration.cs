using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> b)
    {
        b.ToTable("Profiles");
        b.HasKey(x => x.Id);

        // Domain value-object list; persisted relationally via ProfileSkills -> Skills with proficiency levels.
        b.Ignore(x => x.Skills);

        b.Property(x => x.Headline)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.Summary)
            .HasMaxLength(2000)
            .IsRequired();

        b.HasIndex(x => x.StudentId)
            .IsUnique()
            .HasDatabaseName("UX_Profiles_StudentId");

        b.HasMany(x => x.ProfileSkills)
            .WithOne(x => x.Profile)
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.ProfileSkills)
            .HasField("_profileSkills")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Experiences)
            .WithOne()
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Experiences)
            .HasField("_experiences")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasMany(x => x.Projects)
            .WithOne()
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Projects)
            .HasField("_projects")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}