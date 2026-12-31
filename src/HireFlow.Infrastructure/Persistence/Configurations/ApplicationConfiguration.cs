using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> b)
    {
        b.ToTable("Applications", t =>
            t.HasCheckConstraint(
                "CK_Applications_Status",
                "[Status] IN ('Saved', 'Applied', 'Screening', 'Interview', 'Offer', 'Rejected', 'Withdrawn')"));

        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);

        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        b.Property(x => x.CreatedAtUtc)
            .IsRequired();

        b.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        b.Property(x => x.RowVersion)
            .IsRowVersion();

        b.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => x.OpeningId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enforce that a student cannot apply twice to the same opening.
        b.HasIndex(x => new { x.StudentId, x.OpeningId })
            .IsUnique()
            .HasDatabaseName("UX_Applications_StudentId_OpeningId");

        b.HasIndex(x => new { x.StudentId, x.Status })
            .HasDatabaseName("IX_Applications_StudentId_Status");

        // Covering index for vw_ApplicationFunnel aggregations by opening/company.
        b.HasIndex(x => new { x.OpeningId, x.StudentId, x.Status })
            .HasDatabaseName("IX_Applications_OpeningId_StudentId_Status");
    }
}