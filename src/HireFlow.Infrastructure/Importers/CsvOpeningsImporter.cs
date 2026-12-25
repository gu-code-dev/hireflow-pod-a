using System.Globalization;

using Microsoft.Extensions.Options;

namespace HireFlow.Infrastructure.Importers;

public sealed class CsvOpeningsImporter
{
    private readonly ImporterOptions _options;
    private readonly SkillDictionary _skills;

    public CsvOpeningsImporter(IOptions<ImporterOptions> options, SkillDictionary skills)
    {
        _options = options.Value;
        _skills = skills;
    }

    public ImportResult Import(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"CSV feed not found: '{filePath}'.", filePath);
        }

        var openings = new List<ImportedOpening>();
        var errors = new List<ImportRowError>();
        var rowNumber = 0;

        foreach (var line in File.ReadLines(filePath))
        {
            rowNumber++;
            if (rowNumber == 1 || string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split(',');
            if (columns.Length < 10)
            {
                errors.Add(new ImportRowError(rowNumber, $"Expected 10 columns, found {columns.Length}.", Truncate(line)));
                continue;
            }

            var externalId = columns[0].Trim();
            var company = columns[1].Trim();
            var title = columns[2].Trim();
            var location = columns[3].Trim();
            var isRemoteRaw = columns[4].Trim();
            var department = columns[5].Trim();
            var minSalaryRaw = columns[6].Trim();
            var maxSalaryRaw = columns[7].Trim();
            var currency = string.IsNullOrWhiteSpace(columns[8]) ? _options.DefaultCurrency : columns[8].Trim().ToUpperInvariant();
            var skillsRaw = columns[9].Trim();

            if (string.IsNullOrWhiteSpace(externalId) || string.IsNullOrWhiteSpace(company) || string.IsNullOrWhiteSpace(title))
            {
                errors.Add(new ImportRowError(rowNumber, "Missing required ExternalId, Company, or Title.", Truncate(line)));
                continue;
            }

            if (!bool.TryParse(isRemoteRaw, out var isRemote))
            {
                errors.Add(new ImportRowError(rowNumber, $"Invalid boolean for IsRemote: '{isRemoteRaw}'.", Truncate(line)));
                continue;
            }

            if (!decimal.TryParse(minSalaryRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var minSalary) ||
                !decimal.TryParse(maxSalaryRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var maxSalary) ||
                minSalary < 0 || maxSalary < minSalary)
            {
                errors.Add(new ImportRowError(rowNumber, $"Invalid salary range: '{minSalaryRaw}' - '{maxSalaryRaw}'.", Truncate(line)));
                continue;
            }

            var normalisedSkills = _skills.NormaliseMany(skillsRaw.Split(';', StringSplitOptions.RemoveEmptyEntries));

            openings.Add(new ImportedOpening(
                ExternalId: externalId,
                Source: "csv",
                Company: company,
                Title: title,
                Location: string.IsNullOrWhiteSpace(location) ? "Unspecified" : location,
                IsRemote: isRemote,
                Department: string.IsNullOrWhiteSpace(department) ? "General" : department,
                MinSalary: minSalary,
                MaxSalary: maxSalary,
                Currency: currency,
                Skills: normalisedSkills));
        }

        return new ImportResult("csv", openings, errors);
    }

    private static string Truncate(string line) =>
        line.Length <= 80 ? line : line[..80] + "...";
}