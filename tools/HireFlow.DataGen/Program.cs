using System.Text.Json;

using HireFlow.DataGen.Generation;
using HireFlow.DataGen.Options;
using HireFlow.DataGen.Reporting;
using HireFlow.Infrastructure.Importers;
using HireFlow.Infrastructure.Persistence;
using HireFlow.Infrastructure.Persistence.Seeding;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder();
builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddEnvironmentVariables();

builder.Services.Configure<DataGenOptions>(builder.Configuration.GetSection(DataGenOptions.SectionName));
builder.Services.Configure<ImporterOptions>(builder.Configuration.GetSection(ImporterOptions.SectionName));

builder.Services.AddSingleton(sp =>
{
    var importerOptions = sp.GetRequiredService<IOptions<ImporterOptions>>().Value;
    var skillsPath = ResolvePath(importerOptions.SkillsDictionaryPath);
    return SkillDictionary.LoadFromCsv(skillsPath);
});

builder.Services.AddSingleton<CsvOpeningsImporter>();
builder.Services.AddSingleton<GreenhouseFeedImporter>();
builder.Services.AddSingleton<LeverFeedImporter>();
builder.Services.AddSingleton<SyntheticDataGenerator>();

using var host = builder.Build();

if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
{
    PrintUsage();
    return 0;
}

var command = args[0].ToLowerInvariant();

try
{
    return command switch
    {
        "generate" => RunGenerate(host.Services, args[1..]),
        "import" => RunImport(host.Services, args[1..]),
        "seed" => await RunSeedAsync(host.Services, args[1..]),
        _ => InvalidCommand(command)
    };
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static int RunGenerate(IServiceProvider services, string[] commandArgs)
{
    var options = services.GetRequiredService<IOptions<DataGenOptions>>().Value;
    var generator = services.GetRequiredService<SyntheticDataGenerator>();

    var seed = options.DefaultSeed;
    var outDir = options.DefaultOutputDirectory;

    for (var i = 0; i < commandArgs.Length; i++)
    {
        switch (commandArgs[i])
        {
            case "--seed" when i + 1 < commandArgs.Length:
                if (!int.TryParse(commandArgs[++i], out seed))
                {
                    throw new ArgumentException("Invalid integer value for --seed.");
                }
                break;
            case "--out" when i + 1 < commandArgs.Length:
                outDir = commandArgs[++i];
                break;
            default:
                throw new ArgumentException($"Unknown or incomplete option: '{commandArgs[i]}'.");
        }
    }

    var dataset = generator.Generate(seed);

    Directory.CreateDirectory(outDir);
    var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

    File.WriteAllText(Path.Combine(outDir, "profiles.json"), JsonSerializer.Serialize(dataset.Profiles, jsonOptions));
    File.WriteAllText(Path.Combine(outDir, "openings.json"), JsonSerializer.Serialize(dataset.Openings, jsonOptions));
    File.WriteAllText(Path.Combine(outDir, "feedback.json"), JsonSerializer.Serialize(dataset.Feedback, jsonOptions));

    LinqSummaryPrinter.PrintGenerationSummary(dataset, outDir);
    return 0;
}

static int RunImport(IServiceProvider services, string[] commandArgs)
{
    string? source = null;
    string? filePath = null;

    for (var i = 0; i < commandArgs.Length; i++)
    {
        switch (commandArgs[i])
        {
            case "--source" when i + 1 < commandArgs.Length:
                source = commandArgs[++i].ToLowerInvariant();
                break;
            case "--file" when i + 1 < commandArgs.Length:
                filePath = commandArgs[++i];
                break;
            default:
                throw new ArgumentException($"Unknown or incomplete option: '{commandArgs[i]}'.");
        }
    }

    if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(filePath))
    {
        throw new ArgumentException("Usage: import --source <greenhouse|lever|csv> --file <path>");
    }

    var resolvedFile = ResolvePath(filePath);
    ImportResult result = source switch
    {
        "greenhouse" => services.GetRequiredService<GreenhouseFeedImporter>().Import(resolvedFile),
        "lever" => services.GetRequiredService<LeverFeedImporter>().Import(resolvedFile),
        "csv" => services.GetRequiredService<CsvOpeningsImporter>().Import(resolvedFile),
        _ => throw new ArgumentException($"Unsupported source '{source}'. Expected greenhouse, lever, or csv.")
    };

    LinqSummaryPrinter.PrintImportSummary(result, resolvedFile);
    return 0;
}

static async Task<int> RunSeedAsync(IServiceProvider services, string[] commandArgs)
{
    var options = services.GetRequiredService<IOptions<DataGenOptions>>().Value;
    var config = services.GetRequiredService<IConfiguration>();

    var inputDir = options.DefaultOutputDirectory;
    var connectionString = config.GetConnectionString("Default")
        ?? PersistenceServiceCollectionExtensions.DefaultFallbackConnectionString;

    for (var i = 0; i < commandArgs.Length; i++)
    {
        switch (commandArgs[i])
        {
            case "--in" when i + 1 < commandArgs.Length:
                inputDir = commandArgs[++i];
                break;
            case "--connection" when i + 1 < commandArgs.Length:
                connectionString = commandArgs[++i];
                break;
            default:
                throw new ArgumentException($"Unknown or incomplete option: '{commandArgs[i]}'.");
        }
    }

    var resolvedDir = ResolveDirectory(inputDir);

    var dbOptions = new DbContextOptionsBuilder<HireFlowDbContext>()
        .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3))
        .Options;

    await using var db = new HireFlowDbContext(dbOptions);
    await db.Database.MigrateAsync();

    var summary = await HireFlowDbSeeder.SeedFromDirectoryAsync(db, resolvedDir);

    Console.WriteLine(summary.AlreadySeeded
        ? "Database already contains seeded records; skipping insert."
        : $"Seeded HireFlow database from '{resolvedDir}'.");

    Console.WriteLine($"  Skills:        {summary.Skills}");
    Console.WriteLine($"  Companies:     {summary.Companies}");
    Console.WriteLine($"  Students:      {summary.Students}");
    Console.WriteLine($"  Profiles:      {summary.Profiles}");
    Console.WriteLine($"  ProfileSkills: {summary.ProfileSkills}");
    Console.WriteLine($"  Openings:      {summary.Openings}");
    Console.WriteLine($"  Applications:  {summary.Applications}");
    Console.WriteLine($"  Feedbacks:     {summary.Feedbacks}");
    Console.WriteLine($"  WeeklyPlans:   {summary.WeeklyPlans}");

    return 0;
}

static string ResolvePath(string configuredPath)
{
    if (Path.IsPathRooted(configuredPath) || File.Exists(configuredPath))
    {
        return configuredPath;
    }

    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, configuredPath);
        if (File.Exists(candidate))
        {
            return candidate;
        }

        dir = dir.Parent;
    }

    return configuredPath;
}

static string ResolveDirectory(string configuredPath)
{
    if (Path.IsPathRooted(configuredPath) || Directory.Exists(configuredPath))
    {
        return configuredPath;
    }

    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, configuredPath);
        if (Directory.Exists(candidate))
        {
            return candidate;
        }

        dir = dir.Parent;
    }

    return configuredPath;
}

static int InvalidCommand(string command)
{
    Console.Error.WriteLine($"Unknown command '{command}'.");
    PrintUsage();
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("HireFlow.DataGen commands:");
    Console.WriteLine("  generate [--seed 42] [--out data/generated]");
    Console.WriteLine("  import --source <greenhouse|lever|csv> --file <path>");
    Console.WriteLine("  seed [--in data/generated] [--connection <sql-connection-string>]");
}