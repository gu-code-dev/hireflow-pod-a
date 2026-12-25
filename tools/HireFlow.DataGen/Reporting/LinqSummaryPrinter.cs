using HireFlow.DataGen.Models;
using HireFlow.Infrastructure.Importers;

namespace HireFlow.DataGen.Reporting;

public static class LinqSummaryPrinter
{
    public static void PrintGenerationSummary(GeneratedDataset dataset, string outputDirectory)
    {
        var acceptedCount = dataset.Feedback.Count(f => f.Accepted);
        var acceptanceRate = dataset.Feedback.Count == 0
            ? 0.0
            : (double)acceptedCount / dataset.Feedback.Count * 100.0;
        var avgMatchScore = dataset.Feedback.Count == 0
            ? 0.0
            : dataset.Feedback.Average(f => f.MatchScore);
        var remoteOpeningPct = dataset.Openings.Count == 0
            ? 0.0
            : (double)dataset.Openings.Count(o => o.IsRemote) / dataset.Openings.Count * 100.0;

        Console.WriteLine();
        Console.WriteLine("=== HireFlow DataGen Summary ===");
        Console.WriteLine($"Seed            : {dataset.Seed}");
        Console.WriteLine($"Output Directory: {outputDirectory}");
        Console.WriteLine($"Profiles        : {dataset.Profiles.Count}");
        Console.WriteLine($"Openings        : {dataset.Openings.Count} ({remoteOpeningPct:F1}% remote)");
        Console.WriteLine($"Feedback Rows   : {dataset.Feedback.Count} ({acceptedCount} accepted / {dataset.Feedback.Count - acceptedCount} rejected, {acceptanceRate:F1}% accept rate)");
        Console.WriteLine($"Avg Match Score : {avgMatchScore:F3}");

        Console.WriteLine();
        Console.WriteLine("Openings by Track (LINQ GroupBy):");
        var trackBreakdown = dataset.Openings
            .GroupBy(o => o.Track)
            .OrderByDescending(g => g.Count())
            .Select(g => new
            {
                Track = g.Key,
                Count = g.Count(),
                AvgMaxSalary = g.Average(o => o.MaxSalary)
            });

        foreach (var row in trackBreakdown)
        {
            Console.WriteLine($"  - {row.Track,-10}: {row.Count,4} openings | Avg Max Salary: {row.AvgMaxSalary,10:N0} INR");
        }

        Console.WriteLine();
        Console.WriteLine("Top 5 Normalised Skills in Openings:");
        var topSkills = dataset.Openings
            .SelectMany(o => o.RequiredSkills)
            .GroupBy(s => s)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Take(5);

        foreach (var skill in topSkills)
        {
            Console.WriteLine($"  - {skill.Key,-18}: {skill.Count(),4} openings");
        }
    }

    public static void PrintImportSummary(ImportResult result, string filePath)
    {
        Console.WriteLine();
        Console.WriteLine("=== HireFlow Importer Summary ===");
        Console.WriteLine($"Source         : {result.Source}");
        Console.WriteLine($"File           : {filePath}");
        Console.WriteLine($"Loaded Openings: {result.SuccessCount}");
        Console.WriteLine($"Skipped/Errors : {result.ErrorCount}");

        if (result.Openings.Count > 0)
        {
            var remoteCount = result.Openings.Count(o => o.IsRemote);
            var distinctSkills = result.Openings
                .SelectMany(o => o.Skills)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s)
                .ToList();

            Console.WriteLine($"Remote Openings: {remoteCount}");
            Console.WriteLine($"Unique Skills  : {distinctSkills.Count} ({string.Join(", ", distinctSkills.Take(10))})");

            Console.WriteLine("By Department:");
            foreach (var group in result.Openings.GroupBy(o => o.Department).OrderByDescending(g => g.Count()))
            {
                Console.WriteLine($"  - {group.Key,-18}: {group.Count()}");
            }
        }

        if (result.Errors.Count > 0)
        {
            Console.WriteLine("Row Errors Reported:");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"  - Row {error.RowNumber}: {error.Reason}");
            }
        }
    }
}