using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> b)
    {
        b.ToTable("Feedbacks", t =>
            t.HasCheckConstraint(
                "CK_Feedbacks_Rating_Range",
                "[Rating] >= 1 AND [Rating] <= 5"));

        b.HasKey(x => x.Id);

        b.Property(x => x.Rating)
            .IsRequired();

        b.Property(x => x.Comment)
            .HasMaxLength(2000)
            .IsRequired();

        b.Property(x => x.CreatedAtUtc)
            .IsRequired();

        b.HasOne<Application>()
            .WithMany()
            .HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.ApplicationId)
            .HasDatabaseName("IX_Feedbacks_ApplicationId");
    }
}