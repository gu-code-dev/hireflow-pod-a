namespace HireFlow.Infrastructure.Importers;

public sealed class ImporterOptions
{
    public const string SectionName = "Importer";

    public string SkillsDictionaryPath { get; set; } = "data/skills.csv";
    public string DefaultCurrency { get; set; } = "INR";
    public decimal DefaultMinSalary { get; set; } = 600_000m;
    public decimal DefaultMaxSalary { get; set; } = 1_200_000m;
}