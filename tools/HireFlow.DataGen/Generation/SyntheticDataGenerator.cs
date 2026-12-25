using HireFlow.DataGen.Models;
using HireFlow.DataGen.Options;
using HireFlow.Infrastructure.Importers;

using Microsoft.Extensions.Options;

namespace HireFlow.DataGen.Generation;

public sealed class SyntheticDataGenerator
{
    private static readonly DateTime BaseDateUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly string[] FirstNames =
    [
        "Aarav", "Ananya", "Rohan", "Priya", "Vikram", "Neha", "Kabir", "Ishita",
        "Arjun", "Meera", "Siddharth", "Kavya", "Aditya", "Diya", "Rahul", "Sneha"
    ];

    private static readonly string[] LastNames =
    [
        "Sharma", "Verma", "Patel", "Singh", "Nair", "Gupta", "Mehta", "Reddy",
        "Iyer", "Joshi", "Kapoor", "Das", "Kulkarni", "Bansal", "Rao", "Mishra"
    ];

    private static readonly string[] Companies =
    [
        "Apex Systems", "Nova AI", "CloudScale", "Vertex Labs", "FinBridge",
        "DataPulse", "ByteCraft", "Orbit Tech", "Kestrel Digital", "Meridian Works",
        "BluePeak Software", "Gridline Systems", "Northstar Data", "Vanguard Cloud"
    ];

    private static readonly string[] Cities =
    [
        "Bengaluru", "Noida", "Hyderabad", "Pune", "Mumbai", "Gurugram", "Chennai"
    ];

    private static readonly Dictionary<string, (string[] Titles, string[] CoreSkills, string[] BonusSkills)> TrackCatalog = new()
    {
        ["Backend"] = (
            ["Junior .NET Backend Engineer", "Backend Software Engineer", "API Platform Engineer", "C# Systems Developer"],
            ["c sharp", "asp.net core", "sql", "docker", "git", "rest api"],
            ["ef core", "mssql", "rabbitmq", "redis", "azure"]),
        ["Data"] = (
            ["Data Scientist", "Machine Learning Intern", "Analytics Engineer", "Applied AI Engineer"],
            ["py", "ml", "sql", "pandas", "scikit-learn", "postgres"],
            ["nlp", "llms", "pytorch", "powerbi", "docker"]),
        ["Frontend"] = (
            ["Frontend Engineer", "Angular UI Developer", "React Web Developer", "UI Platform Engineer"],
            ["ts", "javascript", "angular", "reactjs", "git", "rest api"],
            ["node.js", "graphql", "ci/cd", "docker"]),
        ["Platform"] = (
            ["Cloud & DevOps Engineer", "Site Reliability Engineer", "Platform Infrastructure Engineer"],
            ["docker", "k8s", "ci/cd", "aws", "azure", "git"],
            ["postgres", "redis", "py", "rabbitmq"]),
        ["FullStack"] = (
            ["Full-Stack Software Engineer", "Product Engineer", "Associate Full-Stack Developer"],
            ["c sharp", "dotnet", "ts", "angular", "sql", "git"],
            ["reactjs", "docker", "ef core", "azure", "rest api"]),
        ["Sales"] = (
            ["Enterprise Account Executive", "Business Development Representative", "Sales Operations Associate"],
            ["b2b sales", "salesforce", "crm", "excel"],
            ["powerbi"])
    };

    private static readonly string[] Tracks = [.. TrackCatalog.Keys];

    private readonly DataGenOptions _options;
    private readonly SkillDictionary _skills;

    public SyntheticDataGenerator(IOptions<DataGenOptions> options, SkillDictionary skills)
    {
        _options = options.Value;
        _skills = skills;
    }

    public GeneratedDataset Generate(int? seedOverride = null)
    {
        var seed = seedOverride ?? _options.DefaultSeed;
        var rng = new Random(seed);

        var profiles = GenerateProfiles(rng, _options.ProfileCount);
        var openings = GenerateOpenings(rng, _options.OpeningCount);
        var feedback = GenerateFeedback(rng, profiles, openings, _options.FeedbackPerStudent);

        return new GeneratedDataset(seed, profiles, openings, feedback);
    }

    private List<SyntheticProfile> GenerateProfiles(Random rng, int count)
    {
        var profiles = new List<SyntheticProfile>(count);

        for (var i = 1; i <= count; i++)
        {
            var first = FirstNames[rng.Next(FirstNames.Length)];
            var last = LastNames[rng.Next(LastNames.Length)];
            var track = Tracks[rng.Next(Tracks.Length)];
            var prefersRemote = rng.NextDouble() < 0.45;
            var minSalary = 500_000m + rng.Next(0, 8) * 100_000m;

            var catalog = TrackCatalog[track];
            var rawSkills = PickDistinct(rng, catalog.CoreSkills, Math.Min(4, catalog.CoreSkills.Length));
            rawSkills.AddRange(PickDistinct(rng, catalog.BonusSkills, Math.Min(2, catalog.BonusSkills.Length)));

            profiles.Add(new SyntheticProfile(
                StudentId: $"STU-{i:D4}",
                FullName: $"{first} {last}",
                Email: $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}.{i}@students.hireflow.dev",
                PreferredTrack: track,
                PrefersRemote: prefersRemote,
                MinExpectedSalary: minSalary,
                Currency: "INR",
                Skills: _skills.NormaliseMany(rawSkills)));
        }

        return profiles;
    }

    private List<SyntheticOpening> GenerateOpenings(Random rng, int count)
    {
        var openings = new List<SyntheticOpening>(count);

        for (var i = 1; i <= count; i++)
        {
            var track = Tracks[rng.Next(Tracks.Length)];
            var catalog = TrackCatalog[track];
            var company = Companies[rng.Next(Companies.Length)];
            var title = catalog.Titles[rng.Next(catalog.Titles.Length)];
            var isRemote = rng.NextDouble() < 0.40;
            var location = isRemote ? "Remote - India" : $"{Cities[rng.Next(Cities.Length)]}, India";

            var minSalary = 450_000m + rng.Next(0, 9) * 100_000m;
            var maxSalary = minSalary + rng.Next(2, 6) * 100_000m;

            var rawSkills = PickDistinct(rng, catalog.CoreSkills, Math.Min(3, catalog.CoreSkills.Length));
            rawSkills.AddRange(PickDistinct(rng, catalog.BonusSkills, Math.Min(2, catalog.BonusSkills.Length)));

            openings.Add(new SyntheticOpening(
                OpeningId: $"OPN-{i:D4}",
                Company: company,
                Title: title,
                Track: track,
                Location: location,
                IsRemote: isRemote,
                MinSalary: minSalary,
                MaxSalary: maxSalary,
                Currency: "INR",
                RequiredSkills: _skills.NormaliseMany(rawSkills),
                PostedAtUtc: BaseDateUtc.AddDays(rng.Next(0, 90))));
        }

        return openings;
    }

    private static List<SyntheticFeedback> GenerateFeedback(
        Random rng,
        IReadOnlyList<SyntheticProfile> profiles,
        IReadOnlyList<SyntheticOpening> openings,
        int feedbackPerStudent)
    {
        var feedback = new List<SyntheticFeedback>(profiles.Count * feedbackPerStudent);
        var feedbackIndex = 0;

        foreach (var student in profiles)
        {
            var studentSkillSet = new HashSet<string>(student.Skills, StringComparer.OrdinalIgnoreCase);
            var seenOpenings = new HashSet<int>();

            while (seenOpenings.Count < Math.Min(feedbackPerStudent, openings.Count))
            {
                seenOpenings.Add(rng.Next(openings.Count));
            }

            foreach (var openingIdx in seenOpenings.OrderBy(x => x))
            {
                feedbackIndex++;
                var opening = openings[openingIdx];

                var (score, reason) = EvaluatePreference(rng, student, studentSkillSet, opening);
                var accepted = score >= 0.35;

                feedback.Add(new SyntheticFeedback(
                    FeedbackId: $"FB-{feedbackIndex:D5}",
                    StudentId: student.StudentId,
                    OpeningId: opening.OpeningId,
                    Accepted: accepted,
                    MatchScore: Math.Round(score, 4),
                    Reason: reason,
                    RecordedAtUtc: opening.PostedAtUtc.AddDays(rng.Next(1, 14))));
            }
        }

        return feedback;
    }

    private static (double Score, string Reason) EvaluatePreference(
        Random rng,
        SyntheticProfile student,
        HashSet<string> studentSkillSet,
        SyntheticOpening opening)
    {
        var score = 0.0;

        var sameTrack = string.Equals(student.PreferredTrack, opening.Track, StringComparison.OrdinalIgnoreCase);
        var isStudentSales = string.Equals(student.PreferredTrack, "Sales", StringComparison.OrdinalIgnoreCase);
        var isOpeningSales = string.Equals(opening.Track, "Sales", StringComparison.OrdinalIgnoreCase);

        if (sameTrack)
        {
            score += 0.45;
        }
        else if (isStudentSales != isOpeningSales)
        {
            score -= 0.45;
        }

        if (student.PrefersRemote)
        {
            score += opening.IsRemote ? 0.20 : -0.25;
        }
        else if (!opening.IsRemote)
        {
            score += 0.05;
        }

        var overlapCount = opening.RequiredSkills.Count(s => studentSkillSet.Contains(s));
        var overlapRatio = opening.RequiredSkills.Count == 0
            ? 0.0
            : (double)overlapCount / opening.RequiredSkills.Count;
        score += 0.35 * overlapRatio;

        score += opening.MaxSalary >= student.MinExpectedSalary ? 0.10 : -0.20;

        // Small seeded noise so feedback is realistic while keeping preferences steady.
        score += (rng.NextDouble() - 0.5) * 0.10;

        var reason = score >= 0.35
            ? (sameTrack ? "Strong track and skill match" : "Good skill and preference alignment")
            : (!sameTrack && isStudentSales != isOpeningSales
                ? "Role outside preferred domain"
                : student.PrefersRemote && !opening.IsRemote
                    ? "Non-remote role rejected"
                    : opening.MaxSalary < student.MinExpectedSalary
                        ? "Below salary expectation"
                        : "Low skill overlap");

        return (score, reason);
    }

    private static List<string> PickDistinct(Random rng, string[] pool, int count)
    {
        var copy = pool.ToArray();
        for (var i = copy.Length - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }

        return copy.Take(count).ToList();
    }
}