using System.Data;

using HireFlow.Domain.Entities;
using HireFlow.Domain.Enums;
using HireFlow.Domain.ValueObjects;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HireFlow.IntegrationTests;

public sealed class FunnelObjectsIntegrationTests(SqlServerFixture fixture) : IClassFixture<SqlServerFixture>
{
    private const string InitialMigrationId = "20261226085650_InitialCreate";

    [Fact]
    public async Task Migration_CreatesFunnelObjectsAndIndexes_AndDownDropsThemCleanly()
    {
        var connStr = fixture.CreateIsolatedConnectionString("FunnelMig");
        await using var db = fixture.CreateDbContext(connStr);

        await db.Database.MigrateAsync();

        var objects = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.objects WHERE type IN ('V','P','FN','IF','TF') ORDER BY name")
            .ToListAsync();

        Assert.Contains("fn_SkillOverlap", objects);
        Assert.Contains("sp_WeeklyPlanCandidates", objects);
        Assert.Contains("vw_ApplicationFunnel", objects);

        var indexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.indexes WHERE name IS NOT NULL")
            .ToListAsync();

        Assert.Contains("IX_Applications_OpeningId_StudentId_Status", indexes);
        Assert.Contains("IX_Openings_IsActive_PostedAtUtc", indexes);
        Assert.Contains("IX_Openings_IsActive_IsRemote_PostedAtUtc", indexes);

        // Verify Down() rolls back cleanly to InitialCreate.
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(InitialMigrationId);

        var objectsAfterDown = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.objects WHERE type IN ('V','P','FN','IF','TF') ORDER BY name")
            .ToListAsync();

        Assert.DoesNotContain("fn_SkillOverlap", objectsAfterDown);
        Assert.DoesNotContain("sp_WeeklyPlanCandidates", objectsAfterDown);
        Assert.DoesNotContain("vw_ApplicationFunnel", objectsAfterDown);

        var indexesAfterDown = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.indexes WHERE name IS NOT NULL")
            .ToListAsync();

        Assert.DoesNotContain("IX_Openings_IsActive_PostedAtUtc", indexesAfterDown);
        Assert.DoesNotContain("IX_Openings_IsActive_IsRemote_PostedAtUtc", indexesAfterDown);
        Assert.Contains("IX_Applications_OpeningId", indexesAfterDown);

        // Re-apply latest migration to verify idempotent forward path.
        await db.Database.MigrateAsync();

        var objectsAfterReapply = await db.Database
            .SqlQueryRaw<string>(
                "SELECT name AS [Value] FROM sys.objects WHERE type IN ('V','P','FN','IF','TF') ORDER BY name")
            .ToListAsync();

        Assert.Equal(3, objectsAfterReapply.Count);
    }

    [Fact]
    public async Task VwApplicationFunnel_MatchesLinqAggregationByStudentAndCompany()
    {
        var connStr = fixture.CreateIsolatedConnectionString("FunnelView");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var priya = Student.Create("Priya Sharma", "priya.funnel@example.edu");
        var rohan = Student.Create("Rohan Verma", "rohan.funnel@example.edu");
        var acme = Company.Create("Acme Labs", "Backend");
        var nova = Company.Create("Nova AI", "AI");

        var acme1 = Opening.Create(acme.Id, "Role A1", "Desc", Money.Of(1000000m, "INR"), location: "Bengaluru");
        var acme2 = Opening.Create(acme.Id, "Role A2", "Desc", Money.Of(1200000m, "INR"), location: "Bengaluru");
        var acme3 = Opening.Create(acme.Id, "Role A3", "Desc", Money.Of(1300000m, "INR"), location: "Remote", isRemote: true);
        var acme4 = Opening.Create(acme.Id, "Role A4", "Desc", Money.Of(1400000m, "INR"), location: "Noida");
        var nova1 = Opening.Create(nova.Id, "Role N1", "Desc", Money.Of(1500000m, "INR"), location: "Remote", isRemote: true);

        db.Students.AddRange(priya, rohan);
        db.Companies.AddRange(acme, nova);
        db.Openings.AddRange(acme1, acme2, acme3, acme4, nova1);
        await db.SaveChangesAsync();

        // Priya -> Acme: 1 Applied, 1 Screening, 1 Interview, 1 Offer
        var pApp1 = Application.Save(priya.Id, acme1.Id);
        pApp1.MoveTo(ApplicationStatus.Applied);

        var pApp2 = Application.Save(priya.Id, acme2.Id);
        pApp2.MoveTo(ApplicationStatus.Applied);
        pApp2.MoveTo(ApplicationStatus.Screening);

        var pApp3 = Application.Save(priya.Id, acme3.Id);
        pApp3.MoveTo(ApplicationStatus.Applied);
        pApp3.MoveTo(ApplicationStatus.Screening);
        pApp3.MoveTo(ApplicationStatus.Interview);

        var pApp4 = Application.Save(priya.Id, acme4.Id);
        pApp4.MoveTo(ApplicationStatus.Applied);
        pApp4.MoveTo(ApplicationStatus.Screening);
        pApp4.MoveTo(ApplicationStatus.Interview);
        pApp4.MoveTo(ApplicationStatus.Offer);

        // Priya -> Nova: 1 Saved
        var pApp5 = Application.Save(priya.Id, nova1.Id);

        // Rohan -> Acme: 1 Rejected, 1 Withdrawn
        var rApp1 = Application.Save(rohan.Id, acme1.Id);
        rApp1.MoveTo(ApplicationStatus.Applied);
        rApp1.MoveTo(ApplicationStatus.Rejected);

        var rApp2 = Application.Save(rohan.Id, acme2.Id);
        rApp2.MoveTo(ApplicationStatus.Withdrawn);

        db.Applications.AddRange(pApp1, pApp2, pApp3, pApp4, pApp5, rApp1, rApp2);
        await db.SaveChangesAsync();

        await using var readDb = fixture.CreateDbContext(connStr);

        var sqlRows = await readDb.Database
            .SqlQueryRaw<FunnelRow>(
                """
                SELECT
                    StudentId,
                    StudentName,
                    CompanyId,
                    CompanyName,
                    TotalApplications,
                    SavedCount,
                    AppliedCount,
                    ScreeningCount,
                    InterviewCount,
                    OfferCount,
                    RejectedCount,
                    WithdrawnCount
                FROM dbo.vw_ApplicationFunnel
                """)
            .ToListAsync();

        sqlRows = sqlRows
            .OrderBy(x => x.StudentId)
            .ThenBy(x => x.CompanyId)
            .ToList();

        var linqRows = (await (
            from a in readDb.Applications.AsNoTracking()
            join s in readDb.Students.AsNoTracking() on a.StudentId equals s.Id
            join o in readDb.Openings.AsNoTracking() on a.OpeningId equals o.Id
            join c in readDb.Companies.AsNoTracking() on o.CompanyId equals c.Id
            select new { s.Id, s.FullName, CompanyId = c.Id, CompanyName = c.Name, a.Status }
        ).ToListAsync())
            .GroupBy(x => (x.Id, x.FullName, x.CompanyId, x.CompanyName))
            .Select(g => new FunnelRow(
                g.Key.Id,
                g.Key.FullName,
                g.Key.CompanyId,
                g.Key.CompanyName,
                g.Count(),
                g.Count(x => x.Status == ApplicationStatus.Saved),
                g.Count(x => x.Status == ApplicationStatus.Applied),
                g.Count(x => x.Status == ApplicationStatus.Screening),
                g.Count(x => x.Status == ApplicationStatus.Interview),
                g.Count(x => x.Status == ApplicationStatus.Offer),
                g.Count(x => x.Status == ApplicationStatus.Rejected),
                g.Count(x => x.Status == ApplicationStatus.Withdrawn)))
            .OrderBy(x => x.StudentId)
            .ThenBy(x => x.CompanyId)
            .ToList();

        Assert.Equal(linqRows, sqlRows);
    }

    [Fact]
    public async Task FnSkillOverlap_MatchesLinqCalculation_AcrossEdgeCases()
    {
        var connStr = fixture.CreateIsolatedConnectionString("SkillOverlap");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var csharp = SkillDefinition.Create("csharp");
        var sql = SkillDefinition.Create("sql");
        var docker = SkillDefinition.Create("docker");
        var python = SkillDefinition.Create("py");
        var react = SkillDefinition.Create("reactjs");

        var student = Student.Create("Priya Sharma", "priya.overlap@example.edu");
        var profile = Profile.Create(student.Id, "Full-Stack Developer", "C#, SQL, Docker");
        profile.AddSkill(csharp, SkillProficiency.Advanced);
        profile.AddSkill(sql, SkillProficiency.Advanced);
        profile.AddSkill(docker, SkillProficiency.Intermediate);
        student.AttachProfile(profile);

        var company = Company.Create("Vertex Labs", "SaaS");

        // 3 out of 5 required skills match => 0.6000
        var partialOpening = Opening.Create(company.Id, "Backend + Cloud", "Desc", Money.Of(1200000m, "INR"));
        partialOpening.AddRequiredSkill("C#");
        partialOpening.AddRequiredSkill("SQL");
        partialOpening.AddRequiredSkill("Docker");
        partialOpening.AddRequiredSkill("Python");
        partialOpening.AddRequiredSkill("React");

        // 2 out of 2 required skills match => 1.0000
        var fullOpening = Opening.Create(company.Id, ".NET Core Dev", "Desc", Money.Of(1100000m, "INR"));
        fullOpening.AddRequiredSkill("C#");
        fullOpening.AddRequiredSkill("SQL");

        // 0 out of 2 required skills match => 0.0000
        var noneOpening = Opening.Create(company.Id, "ML Frontend", "Desc", Money.Of(1100000m, "INR"));
        noneOpening.AddRequiredSkill("Python");
        noneOpening.AddRequiredSkill("React");

        // 0 required skills => 0.0000 (no divide-by-zero)
        var emptySkillsOpening = Opening.Create(company.Id, "Generalist", "Desc", Money.Of(900000m, "INR"));

        db.Skills.AddRange(csharp, sql, docker, python, react);
        db.Students.Add(student);
        db.Companies.Add(company);
        db.Openings.AddRange(partialOpening, fullOpening, noneOpening, emptySkillsOpening);
        await db.SaveChangesAsync();

        await using var readDb = fixture.CreateDbContext(connStr);

        var profileSkills = await readDb.ProfileSkills
            .AsNoTracking()
            .Where(ps => ps.ProfileId == profile.Id)
            .Select(ps => ps.Skill!.StandardName)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase);

        var testCases = new[]
        {
            (OpeningId: partialOpening.Id, Expected: 0.6000m),
            (OpeningId: fullOpening.Id, Expected: 1.0000m),
            (OpeningId: noneOpening.Id, Expected: 0.0000m),
            (OpeningId: emptySkillsOpening.Id, Expected: 0.0000m)
        };

        foreach (var (openingId, expected) in testCases)
        {
            var sqlOverlap = await readDb.Database
                .SqlQueryRaw<decimal>(
                    "SELECT dbo.fn_SkillOverlap({0}, {1}) AS [Value]",
                    profile.Id,
                    openingId)
                .SingleAsync();

            var opening = await readDb.Openings
                .AsNoTracking()
                .Include(o => o.RequiredSkills)
                .SingleAsync(o => o.Id == openingId);

            var linqOverlap = opening.RequiredSkills.Count == 0
                ? 0.0000m
                : Math.Round(
                    (decimal)opening.RequiredSkills.Count(rs => profileSkills.Contains(rs.StandardName))
                    / opening.RequiredSkills.Count,
                    4,
                    MidpointRounding.AwayFromZero);

            Assert.Equal(expected, sqlOverlap);
            Assert.Equal(linqOverlap, sqlOverlap);
        }
    }

    [Fact]
    public async Task SpWeeklyPlanCandidates_MatchesLinqFilteringOrderingAndExclusions()
    {
        var connStr = fixture.CreateIsolatedConnectionString("WeeklyCandidates");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        var csharp = SkillDefinition.Create("C#");
        var sql = SkillDefinition.Create("SQL");
        var docker = SkillDefinition.Create("Docker");

        var student = Student.Create("Ananya Rao", "ananya.plan@example.edu");
        var profile = Profile.Create(student.Id, "Backend Developer", "C# and SQL");
        profile.AddSkill(csharp, SkillProficiency.Advanced);
        profile.AddSkill(sql, SkillProficiency.Advanced);
        student.AttachProfile(profile);

        var company = Company.Create("Orbit Tech", "Cloud");
        var t1 = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);

        // Candidate 1: Remote, 100% overlap (2/2), 14L
        var bestRemote = Opening.Create(company.Id, "Senior .NET", "Desc", Money.Of(1400000m, "INR"), location: "Remote", isRemote: true, postedAtUtc: t1);
        bestRemote.AddRequiredSkill("C#");
        bestRemote.AddRequiredSkill("SQL");

        // Candidate 2: Remote, 50% overlap (1/2), 12L
        var partialRemote = Opening.Create(company.Id, "Platform Dev", "Desc", Money.Of(1200000m, "INR"), location: "Remote", isRemote: true, postedAtUtc: t3);
        partialRemote.AddRequiredSkill("C#");
        partialRemote.AddRequiredSkill("Docker");

        // Candidate 3: Onsite Bengaluru, 100% overlap, 9L (filtered out by RemoteOnly or MinComp=10L)
        var onsiteLowPay = Opening.Create(company.Id, "Junior .NET", "Desc", Money.Of(900000m, "INR"), location: "Bengaluru", isRemote: false, postedAtUtc: t2);
        onsiteLowPay.AddRequiredSkill("C#");

        // Excluded 1: Already applied
        var alreadyApplied = Opening.Create(company.Id, "Applied Role", "Desc", Money.Of(1600000m, "INR"), location: "Remote", isRemote: true, postedAtUtc: t3);
        alreadyApplied.AddRequiredSkill("C#");

        // Excluded 2: Closed opening (IsActive = false)
        var closedOpening = Opening.Create(company.Id, "Closed Role", "Desc", Money.Of(1800000m, "INR"), location: "Remote", isRemote: true, postedAtUtc: t3);
        closedOpening.AddRequiredSkill("C#");
        closedOpening.Close();

        db.Skills.AddRange(csharp, sql, docker);
        db.Students.Add(student);
        db.Companies.Add(company);
        db.Openings.AddRange(bestRemote, partialRemote, onsiteLowPay, alreadyApplied, closedOpening);
        await db.SaveChangesAsync();

        var existingApp = Application.Save(student.Id, alreadyApplied.Id);
        existingApp.MoveTo(ApplicationStatus.Applied);
        db.Applications.Add(existingApp);
        await db.SaveChangesAsync();

        await using var readDb = fixture.CreateDbContext(connStr);

        // 1) Call stored procedure with preferences: RemoteOnly = true, MinCompensation = 1000000
        var procRows = await readDb.Database
            .SqlQueryRaw<CandidateRow>(
                "EXEC dbo.sp_WeeklyPlanCandidates @StudentId = @p0, @TopN = @p1, @Location = @p2, @RemoteOnly = @p3, @MinCompensation = @p4",
                new SqlParameter("@p0", SqlDbType.UniqueIdentifier) { Value = student.Id },
                new SqlParameter("@p1", SqlDbType.Int) { Value = 25 },
                new SqlParameter("@p2", SqlDbType.NVarChar, 200) { Value = DBNull.Value },
                new SqlParameter("@p3", SqlDbType.Bit) { Value = true },
                new SqlParameter("@p4", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = 1000000m })
            .ToListAsync();

        // 2) Compute exact equivalent in LINQ
        var appliedIds = await readDb.Applications
            .AsNoTracking()
            .Where(a => a.StudentId == student.Id)
            .Select(a => a.OpeningId)
            .ToHashSetAsync();

        var profileSkills = await readDb.ProfileSkills
            .AsNoTracking()
            .Where(ps => ps.ProfileId == profile.Id)
            .Select(ps => ps.Skill!.StandardName)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase);

        var companies = await readDb.Companies
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.Name);

        var activeOpenings = await readDb.Openings
            .AsNoTracking()
            .Include(o => o.RequiredSkills)
            .Where(o => o.IsActive && o.IsRemote && o.Compensation.Amount >= 1000000m)
            .ToListAsync();

        var linqRows = activeOpenings
            .Where(o => !appliedIds.Contains(o.Id))
            .Select(o => new CandidateRow(
                o.Id,
                o.CompanyId,
                companies[o.CompanyId],
                o.Title,
                o.Location,
                o.IsRemote,
                o.Compensation.Amount,
                o.Compensation.Currency,
                o.PostedAtUtc,
                o.RequiredSkills.Count == 0
                    ? 0.0000m
                    : Math.Round(
                        (decimal)o.RequiredSkills.Count(rs => profileSkills.Contains(rs.StandardName))
                        / o.RequiredSkills.Count,
                        4,
                        MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => x.SkillOverlap)
            .ThenByDescending(x => x.PostedAtUtc)
            .ThenBy(x => x.OpeningId)
            .Take(25)
            .ToList();

        Assert.Equal(2, procRows.Count);
        Assert.Equal(linqRows, procRows);
        Assert.Equal(bestRemote.Id, procRows[0].OpeningId);
        Assert.Equal(1.0000m, procRows[0].SkillOverlap);
        Assert.Equal(partialRemote.Id, procRows[1].OpeningId);
        Assert.Equal(0.5000m, procRows[1].SkillOverlap);
    }

    [Fact]
    public async Task SpWeeklyPlanCandidates_QueryPlan_UsesIndexSeeks()
    {
        var connStr = fixture.CreateIsolatedConnectionString("PlanSeeks");
        await using var db = fixture.CreateDbContext(connStr);
        await db.Database.MigrateAsync();

        // Seed enough selective rows so SQL Server's cost-based optimizer chooses real Index Seeks
        // rather than trivial 0-page table scans.
        var targetStudent = Student.Create("Target Student", "target.plan@example.edu");
        var targetProfile = Profile.Create(targetStudent.Id, "Backend Dev", "C# and SQL");
        targetStudent.AttachProfile(targetProfile);

        var otherStudent = Student.Create("Other Student", "other.plan@example.edu");
        var company = Company.Create("PlanTest Corp", "Cloud");
        var longDesc = new string('D', 500);

        var openings = new List<Opening>();
        for (var i = 0; i < 60; i++)
        {
            var opening = Opening.Create(
                company.Id,
                $"Role {i}",
                longDesc,
                Money.Of(1000000m + (i * 10000m), "INR"),
                location: i % 2 == 0 ? "Remote" : "Bengaluru",
                isRemote: i % 2 == 0,
                postedAtUtc: new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).AddHours(i));

            if (i >= 40)
            {
                opening.Close();
            }

            openings.Add(opening);
        }

        db.Students.AddRange(targetStudent, otherStudent);
        db.Companies.Add(company);
        db.Openings.AddRange(openings);
        await db.SaveChangesAsync();

        var apps = new List<Application>();
        for (var i = 0; i < 5; i++)
        {
            var a = Application.Save(targetStudent.Id, openings[i].Id);
            a.MoveTo(ApplicationStatus.Applied);
            apps.Add(a);
        }

        for (var i = 0; i < 40; i++)
        {
            var a = Application.Save(otherStudent.Id, openings[i].Id);
            a.MoveTo(ApplicationStatus.Applied);
            apps.Add(a);
        }

        db.Applications.AddRange(apps);
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlRawAsync(
            "UPDATE STATISTICS dbo.Profiles; UPDATE STATISTICS dbo.Openings; UPDATE STATISTICS dbo.Applications;");

        var planLines = new List<string>();

        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using (var onCmd = new SqlCommand("SET SHOWPLAN_TEXT ON;", conn))
        {
            await onCmd.ExecuteNonQueryAsync();
        }

        try
        {
            await using var planCmd = new SqlCommand(
                $"DECLARE @StudentId UNIQUEIDENTIFIER = '{targetStudent.Id:D}'; EXEC dbo.sp_WeeklyPlanCandidates @StudentId = @StudentId, @TopN = 25;",
                conn);

            await using var reader = await planCmd.ExecuteReaderAsync();
            do
            {
                while (await reader.ReadAsync())
                {
                    if (!reader.IsDBNull(0))
                    {
                        planLines.Add(reader.GetString(0));
                    }
                }
            }
            while (await reader.NextResultAsync());
        }
        finally
        {
            await using var offCmd = new SqlCommand("SET SHOWPLAN_TEXT OFF;", conn);
            await offCmd.ExecuteNonQueryAsync();
        }

        var fullPlan = string.Join(Environment.NewLine, planLines);

        Assert.Contains("Index Seek", fullPlan, StringComparison.Ordinal);
        Assert.Contains("UX_Profiles_StudentId", fullPlan, StringComparison.Ordinal);
        Assert.Contains("IX_Openings_IsActive_PostedAtUtc", fullPlan, StringComparison.Ordinal);
        Assert.True(
            fullPlan.Contains("UX_Applications_StudentId_OpeningId", StringComparison.Ordinal) ||
            fullPlan.Contains("IX_Applications_OpeningId_StudentId_Status", StringComparison.Ordinal),
            $"Expected an Applications index seek in plan:{Environment.NewLine}{fullPlan}");
        Assert.DoesNotContain("PK_Openings", fullPlan, StringComparison.Ordinal);
        Assert.DoesNotContain("PK_Applications", fullPlan, StringComparison.Ordinal);
    }
    private sealed record FunnelRow(
        Guid StudentId,
        string StudentName,
        Guid CompanyId,
        string CompanyName,
        int TotalApplications,
        int SavedCount,
        int AppliedCount,
        int ScreeningCount,
        int InterviewCount,
        int OfferCount,
        int RejectedCount,
        int WithdrawnCount);

    private sealed record CandidateRow(
        Guid OpeningId,
        Guid CompanyId,
        string CompanyName,
        string Title,
        string Location,
        bool IsRemote,
        decimal CompensationAmount,
        string CompensationCurrency,
        DateTimeOffset PostedAtUtc,
        decimal SkillOverlap);
}