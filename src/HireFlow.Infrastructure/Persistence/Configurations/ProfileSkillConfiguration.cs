using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class ProfileSkillConfiguration : IEntityTypeConfiguration<ProfileSkill>
{
    public void Configure(EntityTypeBuilder<ProfileSkill> b)
    {
        b.ToTable("ProfileSkills", t =>
            t.HasCheckConstraint(
                "CK_ProfileSkills_ProficiencyLevel",
                "[ProficiencyLevel] IN ('Beginner', 'Intermediate', 'Advanced', 'Expert')"));

        b.HasKey(x => new { x.ProfileId, x.SkillId });

        b.Property(x => x.ProficiencyLevel)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        b.HasOne(x => x.Skill)
            .WithMany()
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}