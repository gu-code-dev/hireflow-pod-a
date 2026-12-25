using System.Text.Json;

using Microsoft.Extensions.Options;

namespace HireFlow.Infrastructure.Importers;

public sealed class LeverFeedImporter
{
    private readonly ImporterOptions _options;
    private readonly SkillDictionary _skills;

    public LeverFeedImporter(IOptions<ImporterOptions> options, SkillDictionary skills)
    {
        _options = options.Value;
        _skills = skills;
    }

    public ImportResult Import(string filePath, string companyName = "Lever Board")
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Lever feed not found: '{filePath}'.", filePath);
        }

        using var stream = File.OpenRead(filePath);
        using var document = JsonDocument.Parse(stream);

        var openings = new List<ImportedOpening>();
        var errors = new List<ImportRowError>();

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            errors.Add(new ImportRowError(1, "Root JSON element must be an array of Lever postings.", filePath));
            return new ImportResult("lever", openings, errors);
        }

        var index = 0;
        foreach (var posting in document.RootElement.EnumerateArray())
        {
            index++;
            if (posting.ValueKind != JsonValueKind.Object)
            {
                errors.Add(new ImportRowError(index, "Posting entry is not a JSON object.", posting.ToString()));
                continue;
            }

            var id = posting.TryGetProperty("id", out var idEl) ? idEl.GetString()?.Trim() : null;
            var title = posting.TryGetProperty("text", out var titleEl) ? titleEl.GetString()?.Trim() : null;

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
            {
                errors.Add(new ImportRowError(index, "Missing required 'id' or 'text'.", posting.ToString()));
                continue;
            }

            var location = "Unspecified";
            var department = "General";
            if (posting.TryGetProperty("categories", out var catEl) && catEl.ValueKind == JsonValueKind.Object)
            {
                if (catEl.TryGetProperty("location", out var locEl) && !string.IsNullOrWhiteSpace(locEl.GetString()))
                {
                    location = locEl.GetString()!.Trim();
                }

                if (catEl.TryGetProperty("team", out var teamEl) && !string.IsNullOrWhiteSpace(teamEl.GetString()))
                {
                    department = teamEl.GetString()!.Trim();
                }
            }

            var description = posting.TryGetProperty("descriptionPlain", out var descEl) ? descEl.GetString() : string.Empty;
            var isRemote = location.Contains("remote", StringComparison.OrdinalIgnoreCase) ||
                           title.Contains("remote", StringComparison.OrdinalIgnoreCase);

            var extractedSkills = _skills.ExtractSkillsFromText($"{title} {description}");

            openings.Add(new ImportedOpening(
                ExternalId: id,
                Source: "lever",
                Company: companyName,
                Title: title,
                Location: location,
                IsRemote: isRemote,
                Department: department,
                MinSalary: _options.DefaultMinSalary,
                MaxSalary: _options.DefaultMaxSalary,
                Currency: _options.DefaultCurrency,
                Skills: extractedSkills));
        }

        return new ImportResult("lever", openings, errors);
    }
}