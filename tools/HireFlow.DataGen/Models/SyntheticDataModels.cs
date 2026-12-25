namespace HireFlow.DataGen.Models;

public sealed record SyntheticProfile(
    string StudentId,
    string FullName,
    string Email,
    string PreferredTrack,
    bool PrefersRemote,
    decimal MinExpectedSalary,
    string Currency,
    IReadOnlyList<string> Skills);

public sealed record SyntheticOpening(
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

public sealed record SyntheticFeedback(
    string FeedbackId,
    string StudentId,
    string OpeningId,
    bool Accepted,
    double MatchScore,
    string Reason,
    DateTime RecordedAtUtc);

public sealed record GeneratedDataset(
    int Seed,
    IReadOnlyList<SyntheticProfile> Profiles,
    IReadOnlyList<SyntheticOpening> Openings,
    IReadOnlyList<SyntheticFeedback> Feedback);