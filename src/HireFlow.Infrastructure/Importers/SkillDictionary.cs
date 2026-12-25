using System.Text.RegularExpressions;

using HireFlow.Domain.Services;

namespace HireFlow.Infrastructure.Importers;

public sealed class SkillDictionary
{
    private readonly Dictionary<string, string> _aliasToStandard;
    private readonly List<(Regex Pattern, string StandardName)> _extractionRules;

    private SkillDictionary(Dictionary<string, string> aliasToStandard)
    {
        _aliasToStandard = aliasToStandard;
        _extractionRules = aliasToStandard
            .OrderByDescending(kvp => kvp.Key.Length)
            .Select(kvp => (
                Pattern: new Regex(
                    $@"(?<![A-Za-z0-9]){Regex.Escape(kvp.Key)}(?![A-Za-z0-9])",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled),
                StandardName: kvp.Value))
            .ToList();
    }

    public int AliasCount => _aliasToStandard.Count;

    public static SkillDictionary LoadFromCsv(string csvPath)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
        {
            throw new ArgumentException("Skills dictionary path cannot be empty.", nameof(csvPath));
        }

        if (!File.Exists(csvPath))
        {
            throw new FileNotFoundException($"Skills dictionary file not found: '{csvPath}'.", csvPath);
        }

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Stream line by line instead of loading the entire file into memory.
        var isHeader = true;
        foreach (var rawLine in File.ReadLines(csvPath))
        {
            if (isHeader)
            {
                isHeader = false;
                continue;
            }

            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var parts = rawLine.Split(',', 2, StringSplitOptions.TrimEntries);
            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                continue;
            }

            map[parts[0]] = parts[1];
            map.TryAdd(parts[1], parts[1]);
        }

        return new SkillDictionary(map);
    }

    public string Normalise(string rawSkill)
    {
        if (string.IsNullOrWhiteSpace(rawSkill))
        {
            throw new ArgumentException("Skill name cannot be empty.", nameof(rawSkill));
        }

        var trimmed = rawSkill.Trim();
        if (_aliasToStandard.TryGetValue(trimmed, out var mapped))
        {
            return mapped;
        }

        return SkillNormaliser.Normalise(trimmed);
    }

    public IReadOnlyList<string> NormaliseMany(IEnumerable<string> rawSkills)
    {
        return rawSkills
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(Normalise)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<string> ExtractSkillsFromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (pattern, standardName) in _extractionRules)
        {
            if (pattern.IsMatch(text))
            {
                found.Add(standardName);
            }
        }

        return found
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}