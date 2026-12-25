namespace HireFlow.DataGen.Options;

public sealed class DataGenOptions
{
    public const string SectionName = "DataGen";

    public int DefaultSeed { get; set; } = 42;
    public string DefaultOutputDirectory { get; set; } = "data/generated";
    public int ProfileCount { get; set; } = 300;
    public int OpeningCount { get; set; } = 1000;
    public int FeedbackPerStudent { get; set; } = 15;
}