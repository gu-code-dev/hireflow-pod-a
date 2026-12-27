using System.Text.Json;

using HireFlow.Domain.Entities;
using HireFlow.Domain.Enums;
using HireFlow.Domain.Services;
using HireFlow.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;

namespace HireFlow.Infrastructure.Persistence.Seeding;

public sealed record SeedSummary(
    bool AlreadySeeded,
    int Skills,
    int Companies,
    int Students,
    int Profiles,
    int ProfileSkills,
    int Openings,
    int Applications,
    int Feedbacks,
    int WeeklyPlans);

public static class HireFlowDbSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<SeedSummary> SeedFromDirectoryAsync(
        HireFlowDbContext db,
        string dataDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (string.IsNullOrWhiteSpace(dataDirectory) || !Directory.Exists(dataDirectory))
        {
            throw new DirectoryNotFoundException($"Seed data directory not found: '{dataDirectory}'.");
        }

        if (await db.Students.AnyAsync(cancellationToken) || await db.Openings.AnyAsync(cancellationToken))
        {
            return new SeedSummary(
                AlreadySeeded: true,
                Skills: await db.Skills.CountAsync(cancellationToken),
                Companies: await db.Companies.CountAsync(cancellationToken),
                Students: await db.Students.CountAsync(cancellationToken),
                Profiles: await db.Profiles.CountAsync(cancellationToken),
                ProfileSkills: await db.ProfileSkills.CountAsync(cancellationToken),
                Openings: await db.Openings.CountAsync(cancellationToken),
                Applications: await db.Applications.CountAsync(cancellationToken),
                Feedbacks: await db.Feedbacks.CountAsync(cancellationToken),
                WeeklyPlans: await db.WeeklyPlans.CountAsync(cancellationToken));
        }

        var profilesPath = Path.Combine(dataDirectory, "profiles.json");
        var openingsPath = Path.Combine(dataDirectory, "openings.json");
        var feedbackPath = Path.Combine(dataDirectory, "feedback.json");

        var rawProfiles = await ReadJsonAsync<List<SeedProfileRecord>>(profilesPath, cancellationToken);
        var rawOpenings = await ReadJsonAsync<List<SeedOpeningRecord>>(openingsPath, cancellationToken);
        var rawFeedback = await ReadJsonAsync<List<SeedFeedbackRecord>>(feedbackPath, cancellationToken);

        // 1. Skills catalog (normalised and deduplicated)
        var skillMap = new Dictionary<string, SkillDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawSkill in rawProfiles.SelectMany(p => p.Skills)
                     .Concat(rawOpenings.SelectMany(o => o.RequiredSkills)))
        {
            if (string.IsNullOrWhiteSpace(rawSkill))
            {
                continue;
            }

            var normalised = SkillNormaliser.Normalise(rawSkill);
            if (!skillMap.ContainsKey(normalised))
            {
                skillMap[normalised] = SkillDefinition.Create(normalised);
            }
        }

        db.Skills.AddRange(skillMap.Values);

        // 2. Companies
        var companyMap = new Dictionary<string, Company>(StringComparer.OrdinalIgnoreCase);
        foreach (var opening in rawOpenings)
        {
            var companyName = opening.Company.Trim();
            if (!companyMap.ContainsKey(companyName))
            {
                var industry = string.IsNullOrWhiteSpace(opening.Track) ? "Technology" : opening.Track.Trim();
                companyMap[companyName] = Company.Create(companyName, industry);
            }
        }

        db.Companies.AddRange(companyMap.Values);

        // 3. Students, Profiles, ProfileSkills, and WeeklyPlans
        var studentMap = new Dictionary<string, Student>(StringComparer.OrdinalIgnoreCase);
        var profiles = new List<Profile>(rawProfiles.Count);
        var weeklyPlans = new List<WeeklyPlan>(rawProfiles.Count);
        var profileSkillCount = 0;

        var weekStart = GetCurrentWeekMonday();

        foreach (var rp in rawProfiles)
        {
            var student = Student.Create(rp.FullName, rp.Email);
            var summary = $"Track: {rp.PreferredTrack}; PrefersRemote: {rp.PrefersRemote}; MinSalary: {rp.MinExpectedSalary:0} {rp.Currency}";
            var profile = Profile.Create(student.Id, $"{rp.PreferredTrack} Candidate", summary);

            for (var i = 0; i < rp.Skills.Count; i++)
            {
                var normalised = SkillNormaliser.Normalise(rp.Skills[i]);
                if (skillMap.TryGetValue(normalised, out var skillDef))
                {
                    var proficiency = (i % 4) switch
                    {
                        0 => SkillProficiency.Advanced,
                        1 => SkillProficiency.Intermediate,
                        2 => SkillProficiency.Expert,
                        _ => SkillProficiency.Beginner
                    };
                    profile.AddSkill(skillDef, proficiency);
                }
            }

            profileSkillCount += profile.ProfileSkills.Count;
            student.AttachProfile(profile);

            var plan = WeeklyPlan.Create(student.Id, weekStart, targetApplications: 10);
            plan.AddGoal($"Apply to top {rp.PreferredTrack} roles");
            weeklyPlans.Add(plan);

            studentMap[rp.StudentId] = student;
            profiles.Add(profile);
        }

        db.Students.AddRange(studentMap.Values);
        db.WeeklyPlans.AddRange(weeklyPlans);

        // 4. Openings
        var openingMap = new Dictionary<string, Opening>(StringComparer.OrdinalIgnoreCase);
        foreach (var ro in rawOpenings)
        {
            var company = companyMap[ro.Company.Trim()];
            var salary = ro.MaxSalary > 0 ? ro.MaxSalary : ro.MinSalary;
            var postedUtc = new DateTimeOffset(DateTime.SpecifyKind(ro.PostedAtUtc, DateTimeKind.Utc));
            var description = $"{ro.Track} role at {ro.Company} in {ro.Location}. Salary range: {ro.MinSalary:0}-{ro.MaxSalary:0} {ro.Currency}.";

            var opening = Opening.Create(
                companyId: company.Id,
                title: ro.Title,
                description: description,
                compensation: Money.Of(salary, ro.Currency),
                location: ro.Location,
                isRemote: ro.IsRemote,
                postedAtUtc: postedUtc,
                externalId: ro.OpeningId);

            foreach (var rawSkill in ro.RequiredSkills)
            {
                if (!string.IsNullOrWhiteSpace(rawSkill))
                {
                    opening.AddRequiredSkill(rawSkill);
                }
            }

            openingMap[ro.OpeningId] = opening;
        }

        db.Openings.AddRange(openingMap.Values);

        // 5. Applications & Feedbacks (deduplicated per StudentId + OpeningId)
        var seenPairs = new HashSet<(Guid StudentId, Guid OpeningId)>();
        var applications = new List<Application>(rawFeedback.Count);
        var feedbacks = new List<Feedback>(rawFeedback.Count);

        foreach (var rf in rawFeedback)
        {
            if (!studentMap.TryGetValue(rf.StudentId, out var student) ||
                !openingMap.TryGetValue(rf.OpeningId, out var opening))
            {
                continue;
            }

            if (!seenPairs.Add((student.Id, opening.Id)))
            {
                continue;
            }

            var recordedUtc = new DateTimeOffset(DateTime.SpecifyKind(rf.RecordedAtUtc, DateTimeKind.Utc));
            var app = Application.Save(student.Id, opening.Id, recordedUtc.AddDays(-2));
            app.MoveTo(ApplicationStatus.Applied, recordedUtc.AddDays(-1));

            if (rf.Accepted)
            {
                app.MoveTo(ApplicationStatus.Screening, recordedUtc.AddHours(-12));
                if (rf.MatchScore >= 0.72)
                {
                    app.MoveTo(ApplicationStatus.Interview, recordedUtc.AddHours(-6));
                }

                if (rf.MatchScore >= 0.88)
                {
                    app.MoveTo(ApplicationStatus.Offer, recordedUtc);
                }
            }
            else
            {
                app.MoveTo(ApplicationStatus.Rejected, recordedUtc);
            }

            app.ClearDomainEvents();
            applications.Add(app);

            var rating = Math.Clamp((int)Math.Round(rf.MatchScore * 5.0), 1, 5);
            var comment = string.IsNullOrWhiteSpace(rf.Reason)
                ? $"Match score {rf.MatchScore:F2}"
                : $"{rf.Reason} (score: {rf.MatchScore:F2})";
            feedbacks.Add(Feedback.Create(app.Id, rating, comment, recordedUtc));
        }

        db.Applications.AddRange(applications);
        db.Feedbacks.AddRange(feedbacks);

        await db.SaveChangesAsync(cancellationToken);

        return new SeedSummary(
            AlreadySeeded: false,
            Skills: skillMap.Count,
            Companies: companyMap.Count,
            Students: studentMap.Count,
            Profiles: profiles.Count,
            ProfileSkills: profileSkillCount,
            Openings: openingMap.Count,
            Applications: applications.Count,
            Feedbacks: feedbacks.Count,
            WeeklyPlans: weeklyPlans.Count);
    }

    private static async Task<T> ReadJsonAsync<T>(string filePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Required seed file not found: '{filePath}'.", filePath);
        }

        await using var stream = File.OpenRead(filePath);
        var result = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException($"Failed to deserialize '{filePath}'.");
    }

    private static DateOnly GetCurrentWeekMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var diff = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-diff);
    }

    private sealed record SeedProfileRecord(
        string StudentId,
        string FullName,
        string Email,
        string PreferredTrack,
        bool PrefersRemote,
        decimal MinExpectedSalary,
        string Currency,
        IReadOnlyList<string> Skills);

    private sealed record SeedOpeningRecord(
        string OpeningId,
        string Company,
        string Title,
        string Track,
        string Location,
        bool IsRemote,
        decimal MinSalary,
        decimal MaxSalary,
        string Currency,
        IReadOnlyList<string> RequiredSkills,
        DateTime PostedAtUtc);

    private sealed record SeedFeedbackRecord(
        string FeedbackId,
        string StudentId,
        string OpeningId,
        bool Accepted,
        double MatchScore,
        string Reason,
        DateTime RecordedAtUtc);
}