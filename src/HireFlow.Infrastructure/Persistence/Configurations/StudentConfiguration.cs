using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("Students");
        b.HasKey(x => x.Id);

        b.Property(x => x.FullName)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.Email)
            .HasMaxLength(256)
            .IsRequired();

        b.Property(x => x.CreatedAtUtc)
            .IsRequired();

        b.HasIndex(x => x.Email)
            .IsUnique()
            .HasDatabaseName("UX_Students_Email");

        b.HasOne(x => x.Profile)
            .WithOne()
            .HasForeignKey<Profile>(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}