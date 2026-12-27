using HireFlow.Domain.Entities;
using HireFlow.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HireFlow.Infrastructure.Persistence.Configurations;

public sealed class OpeningConfiguration : IEntityTypeConfiguration<Opening>
{
    public void Configure(EntityTypeBuilder<Opening> b)
    {
        b.ToTable("Openings", t =>
            t.HasCheckConstraint(
                "CK_Openings_CompensationAmount_NonNegative",
                "[CompensationAmount] >= 0"));

        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);

        b.Property(x => x.ExternalId)
            .HasMaxLength(100);

        b.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.Description)
            .HasMaxLength(4000)
            .IsRequired();

        b.Property(x => x.Location)
            .HasMaxLength(200)
            .IsRequired();

        b.Property(x => x.IsRemote)
            .IsRequired();

        b.Property(x => x.PostedAtUtc)
            .IsRequired();

        b.Property(x => x.IsActive)
            .IsRequired();

        b.Property(x => x.RowVersion)
            .IsRowVersion();

        b.OwnsOne(x => x.Compensation, cb =>
        {
            cb.Property(m => m.Amount)
                .HasColumnName("CompensationAmount")
                .HasPrecision(18, 2)
                .IsRequired();

            cb.Property(m => m.Currency)
                .HasColumnName("CompensationCurrency")
                .HasMaxLength(8)
                .IsRequired();
        });

        b.OwnsMany(x => x.RequiredSkills, sb =>
        {
            sb.ToTable("OpeningRequiredSkills");
            sb.WithOwner().HasForeignKey("OpeningId");
            sb.Property<int>("Id");
            sb.HasKey("Id");

            sb.Property(s => s.StandardName)
                .HasMaxLength(100)
                .IsRequired();

            sb.HasIndex("OpeningId", nameof(Skill.StandardName))
                .IsUnique()
                .HasDatabaseName("UX_OpeningRequiredSkills_OpeningId_StandardName");
        });

        b.Navigation(x => x.RequiredSkills)
            .HasField("_requiredSkills")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.Location, x.PostedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Openings_Location_PostedAtUtc");

        b.HasIndex(x => x.ExternalId)
            .IsUnique()
            .HasFilter("[ExternalId] IS NOT NULL")
            .HasDatabaseName("UX_Openings_ExternalId");
    }
}