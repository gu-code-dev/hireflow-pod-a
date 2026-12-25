using System.Text.Json;

using Microsoft.Extensions.Options;

namespace HireFlow.Infrastructure.Importers;

public sealed class GreenhouseFeedImporter
{
    private readonly ImporterOptions _options;
    private readonly SkillDictionary _skills;

    public GreenhouseFeedImporter(IOptions<ImporterOptions> options, SkillDictionary skills)
    {
        _options = options.Value;
        _skills = skills;
    }

    public ImportResult Import(string filePath, string companyName = "Greenhouse Board")
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Greenhouse feed not found: '{filePath}'.", filePath);
        }

        using var stream = File.OpenRead(filePath);
        using var document = JsonDocument.Parse(stream);

        var openings = new List<ImportedOpening>();
        var errors = new List<ImportRowError>();

        if (!document.RootElement.TryGetProperty("jobs", out var jobsElement) ||
            jobsElement.ValueKind != JsonValueKind.Array)
        {
            errors.Add(new ImportRowError(1, "Root JSON object does not contain a 'jobs' array.", filePath));
            return new ImportResult("greenhouse", openings, errors);
        }

        var index = 0;
        foreach (var job in jobsElement.EnumerateArray())
        {
            index++;
            if (job.ValueKind != JsonValueKind.Object)
            {
                errors.Add(new ImportRowError(index, "Job entry is not a JSON object.", job.ToString()));
                continue;
            }

            var id = job.TryGetProperty("id", out var idEl) ? idEl.ToString() : string.Empty;
            var title = job.TryGetProperty("title", out var titleEl) ? titleEl.GetString()?.Trim() : null;

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
            {
                errors.Add(new ImportRowError(index, "Missing required 'id' or 'title'.", job.ToString()));
                continue;
            }

            var location = "Unspecified";
            if (job.TryGetProperty("location", out var locEl) &&
                locEl.ValueKind == JsonValueKind.Object &&
                locEl.TryGetProperty("name", out var locNameEl) &&
                !string.IsNullOrWhiteSpace(locNameEl.GetString()))
            {
                location = locNameEl.GetString()!.Trim();
            }

            var department = "General";
            if (job.TryGetProperty("departments", out var deptArray) &&
                deptArray.ValueKind == JsonValueKind.Array)
            {
                foreach (var dept in deptArray.EnumerateArray())
                {
                    if (dept.TryGetProperty("name", out var deptName) &&
                        !string.IsNullOrWhiteSpace(deptName.GetString()))
                    {
                        department = deptName.GetString()!.Trim();
                        break;
                    }
                }
            }

            var content = job.TryGetProperty("content", out var contentEl) ? contentEl.GetString() : string.Empty;
            var isRemote = location.Contains("remote", StringComparison.OrdinalIgnoreCase) ||
                           title.Contains("remote", StringComparison.OrdinalIgnoreCase);

            var extractedSkills = _skills.ExtractSkillsFromText($"{title} {content}");

            openings.Add(new ImportedOpening(
                ExternalId: $"gh-{id}",
                Source: "greenhouse",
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

        return new ImportResult("greenhouse", openings, errors);
    }
}