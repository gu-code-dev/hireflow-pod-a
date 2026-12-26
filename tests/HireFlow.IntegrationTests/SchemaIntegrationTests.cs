using System.Text.Json;

using HireFlow.Domain.Entities;
using HireFlow.Domain.Enums;
using HireFlow.Domain.ValueObjects;
using HireFlow.Infrastructure.Persistence.Seeding;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HireFlow.IntegrationTests;

public sealed class SchemaIntegrationTests(SqlServerFixture fixture) : IClassFixture<SqlServerFixture>
{
    [Fact]
    public async Task InitialCreate_MigratesEmptyDatabase_AndCreatesAllTablesAndIndexes()
    {
        var connStr = fixture.CreateIsolatedConnectionString("SchemaTables");
        await using var db = fixture.CreateDbContext(connStr);

        await db.Database.MigrateAsync();

        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT name AS [Value] FROM sys.tables ORDER BY name")
            .ToListAsync();

        string[] expectedTables =
        [
            "__EFMigrationsHistory",
            "Applications",
            "Companies",
            "Experiences",
            "Feedbacks",
            "OpeningRequiredSkills",
            "Openings",
            "Profiles",
            "ProfileSkills",
            "Projects",
            "ProjectSkills",
            "Skills",
            "Students",
            "WeeklyPlans"
        ];

        foreach (var table in expectedTables)
        {
            Assert.Contains(table, tables);
        }

        var indexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.indexes WHERE name IS NOT NULL")
            .ToListAsync();

        Assert.Contains("UX_Applications_StudentId_OpeningId", indexes);
        Assert.Contains("IX_Openings_Location_PostedAtUtc", indexes);
        Assert.Contains("UX_Skills_StandardName", indexes);
        Assert.Contains("UX_Students_Email", indexes);
    }

    [Fact]
    public async Task Applications_RejectsDuplicateStudentOpeningPair()
    {
        var connStr = fixture.CreateIsolatedConnectionString("DupApp");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var student = Student.Create("Priya Sharma", "priya.dup@example.edu");
        var company = Company.Create("Acme Labs", "Backend");
        var opening = Opening.Create(
            company.Id,
            "Junior .NET Engineer",
            "Build ASP.NET Core services.",
            Money.Of(1200000m, "INR"),
            location: "Bengaluru",
            isRemote: false);

        db.Students.Add(student);
        db.Companies.Add(company);
        db.Openings.Add(opening);
        await db.SaveChangesAsync();

        var firstApplication = Application.Save(student.Id, opening.Id);
        db.Applications.Add(firstApplication);
        await db.SaveChangesAsync();

        await using var secondDb = fixture.CreateDbContext(connStr);
        var duplicateApplication = Application.Save(student.Id, opening.Id);
        secondDb.Applications.Add(duplicateApplication);

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => secondDb.SaveChangesAsync());
        var sqlEx = Assert.IsType<SqlException>(ex.InnerException);

        Assert.Contains(sqlEx.Number, new[] { 2601, 2627 });
        Assert.Contains("UX_Applications_StudentId_OpeningId", sqlEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProfileSkills_PersistsProficiencyLevels_AndRoundTrips()
    {
        var connStr = fixture.CreateIsolatedConnectionString("Proficiency");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var python = SkillDefinition.Create("py");
        var sql = SkillDefinition.Create("sql");
        var student = Student.Create("Priya Sharma", "priya.skills@example.edu");
        var profile = Profile.Create(student.Id, "Data Engineer", "Python and SQL focused.");
        profile.AddSkill(python, SkillProficiency.Advanced);
        profile.AddSkill(sql, SkillProficiency.Intermediate);
        student.AttachProfile(profile);

        db.Skills.AddRange(python, sql);
        db.Students.Add(student);
        await db.SaveChangesAsync();

        await using var readDb = fixture.CreateDbContext(connStr);
        var loaded = await readDb.Profiles
            .Include(p => p.ProfileSkills)
            .ThenInclude(ps => ps.Skill)
            .SingleAsync(p => p.Id == profile.Id);

        Assert.Equal(2, loaded.ProfileSkills.Count);
        Assert.Contains(loaded.ProfileSkills, ps => ps.Skill!.StandardName == "Python" && ps.ProficiencyLevel == SkillProficiency.Advanced);
        Assert.Contains(loaded.ProfileSkills, ps => ps.Skill!.StandardName == "SQL" && ps.ProficiencyLevel == SkillProficiency.Intermediate);
    }

    [Fact]
    public async Task Openings_LocationDateQuery_PreservesMoneyPrecision_AndEnforcesCheckConstraint()
    {
        var connStr = fixture.CreateIsolatedConnectionString("OpeningsIdx");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var company = Company.Create("Northstar Systems", "Platform");
        var older = Opening.Create(
            company.Id,
            "Platform Engineer I",
            "Older posting",
            Money.Of(950000.50m, "INR"),
            location: "Bengaluru",
            postedAtUtc: new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var newer = Opening.Create(
            company.Id,
            "Platform Engineer II",
            "Newer posting",
            Money.Of(1450000.75m, "INR"),
            location: "Bengaluru",
            postedAtUtc: new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero));
        var otherCity = Opening.Create(
            company.Id,
            "Remote Dev",
            "Other location",
            Money.Of(1100000m, "INR"),
            location: "Remote",
            isRemote: true,
            postedAtUtc: new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));

        db.Companies.Add(company);
        db.Openings.AddRange(older, newer, otherCity);
        await db.SaveChangesAsync();

        await using var readDb = fixture.CreateDbContext(connStr);
        var bengaluruOpenings = await readDb.Openings
            .Where(o => o.Location == "Bengaluru")
            .OrderByDescending(o => o.PostedAtUtc)
            .ToListAsync();

        Assert.Equal(2, bengaluruOpenings.Count);
        Assert.Equal(newer.Id, bengaluruOpenings[0].Id);
        Assert.Equal(1450000.75m, bengaluruOpenings[0].Compensation.Amount);
        Assert.Equal(older.Id, bengaluruOpenings[1].Id);
        Assert.Equal(950000.50m, bengaluruOpenings[1].Compensation.Amount);

        var sqlEx = await Assert.ThrowsAsync<SqlException>(() =>
            readDb.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [Openings]
                    ([Id], [CompanyId], [ExternalId], [Title], [Description], [Location], [IsRemote], [PostedAtUtc], [CompensationAmount], [CompensationCurrency], [IsActive])
                VALUES
                    ({Guid.NewGuid()}, {company.Id}, NULL, 'Invalid Pay Role', 'Bad data', 'Bengaluru', 0, {DateTimeOffset.UtcNow}, {-100.00m}, 'INR', 1)
                """));

        Assert.Equal(547, sqlEx.Number);
        Assert.Contains("CK_Openings_CompensationAmount_NonNegative", sqlEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Seeder_SeedsEmptyDatabase_AndIsIdempotentOnSecondRun()
    {
        var connStr = fixture.CreateIsolatedConnectionString("SeederTest");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var tempDir = Path.Combine(Path.GetTempPath(), $"hireflow-seed-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var profilesJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    StudentId = "STU-0001",
                    FullName = "Priya Nair",
                    Email = "priya.nair@hireflow.edu",
                    PreferredTrack = "Backend",
                    PrefersRemote = true,
                    MinExpectedSalary = 1000000m,
                    Currency = "INR",
                    Skills = new[] { "Python", "SQL", "Docker" }
                }
            });

            var openingsJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    OpeningId = "OPN-0001",
                    Company = "CloudGrid",
                    Title = "Backend Engineer",
                    Track = "Backend",
                    Location = "Remote",
                    IsRemote = true,
                    MinSalary = 1100000m,
                    MaxSalary = 1400000m,
                    Currency = "INR",
                    RequiredSkills = new[] { "Python", "Docker" },
                    PostedAtUtc = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc)
                }
            });

            var feedbackJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    FeedbackId = "FB-0001",
                    StudentId = "STU-0001",
                    OpeningId = "OPN-0001",
                    Accepted = true,
                    MatchScore = 0.85,
                    Reason = "Strong skill match",
                    RecordedAtUtc = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc)
                }
            });

            await File.WriteAllTextAsync(Path.Combine(tempDir, "profiles.json"), profilesJson);
            await File.WriteAllTextAsync(Path.Combine(tempDir, "openings.json"), openingsJson);
            await File.WriteAllTextAsync(Path.Combine(tempDir, "feedback.json"), feedbackJson);

            var first = await HireFlowDbSeeder.SeedFromDirectoryAsync(db, tempDir);
            Assert.False(first.AlreadySeeded);
            Assert.Equal(1, first.Students);
            Assert.Equal(1, first.Profiles);
            Assert.Equal(3, first.ProfileSkills);
            Assert.Equal(1, first.Openings);
            Assert.Equal(1, first.Applications);
            Assert.Equal(1, first.Feedbacks);

            var second = await HireFlowDbSeeder.SeedFromDirectoryAsync(db, tempDir);
            Assert.True(second.AlreadySeeded);
            Assert.Equal(first.Students, second.Students);
            Assert.Equal(first.Applications, second.Applications);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}