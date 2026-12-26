using System.Text.Json;

using HireFlow.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class WeeklyPlanConfiguration : IEntityTypeConfiguration<WeeklyPlan>
{
    public void Configure(EntityTypeBuilder<WeeklyPlan> b)
    {
        b.ToTable("WeeklyPlans", t =>
        {
            t.HasCheckConstraint("CK_WeeklyPlans_TargetPositive", "[TargetApplications] > 0");
            t.HasCheckConstraint("CK_WeeklyPlans_CompletedNonNegative", "[CompletedApplications] >= 0");
        });

        b.HasKey(x => x.Id);

        b.Property(x => x.WeekStartDate)
            .IsRequired();

        b.Property(x => x.TargetApplications)
            .IsRequired();

        b.Property(x => x.CompletedApplications)
            .IsRequired();

        var goalsConverter = new ValueConverter<IReadOnlyCollection<string>, string>(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => string.IsNullOrWhiteSpace(v)
                ? new List<string>()
                : (JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()));

        var goalsComparer = new ValueComparer<IReadOnlyCollection<string>>(
            (left, right) => (left == null && right == null) || (left != null && right != null && left.SequenceEqual(right)),
            c => c.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            c => c.ToList());

        b.Property(x => x.Goals)
            .HasField("_goals")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasColumnName("GoalsJson")
            .HasConversion(goalsConverter, goalsComparer)
            .IsRequired();

        b.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.StudentId, x.WeekStartDate })
            .IsUnique()
            .HasDatabaseName("UX_WeeklyPlans_StudentId_WeekStartDate");
    }
}