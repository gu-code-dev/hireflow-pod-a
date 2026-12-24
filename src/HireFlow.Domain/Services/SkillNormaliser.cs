namespace HireFlow.Domain.Services;

public static class SkillNormaliser
{
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["c#"] = "C#",
        ["csharp"] = "C#",
        ["c sharp"] = "C#",
        ["dotnet"] = ".NET",
        [".net"] = ".NET",
        ["aspnet"] = "ASP.NET Core",
        ["asp.net"] = "ASP.NET Core",
        ["asp.net core"] = "ASP.NET Core",
        ["aspnet core"] = "ASP.NET Core",
        ["react"] = "React",
        ["reactjs"] = "React",
        ["react.js"] = "React",
        ["angular"] = "Angular",
        ["angularjs"] = "Angular",
        ["angular.js"] = "Angular",
        ["node"] = "Node.js",
        ["nodejs"] = "Node.js",
        ["node.js"] = "Node.js",
        ["vue"] = "Vue.js",
        ["vuejs"] = "Vue.js",
        ["vue.js"] = "Vue.js",
        ["next"] = "Next.js",
        ["nextjs"] = "Next.js",
        ["next.js"] = "Next.js",
        ["js"] = "JavaScript",
        ["javascript"] = "JavaScript",
        ["ts"] = "TypeScript",
        ["typescript"] = "TypeScript",
        ["py"] = "Python",
        ["python"] = "Python",
        ["python3"] = "Python",
        ["java"] = "Java",
        ["sql"] = "SQL",
        ["mssql"] = "SQL Server",
        ["sqlserver"] = "SQL Server",
        ["sql server"] = "SQL Server",
        ["postgres"] = "PostgreSQL",
        ["postgresql"] = "PostgreSQL",
        ["docker"] = "Docker",
        ["k8s"] = "Kubernetes",
        ["kubernetes"] = "Kubernetes",
        ["rabbitmq"] = "RabbitMQ",
        ["ef core"] = "Entity Framework Core",
        ["efcore"] = "Entity Framework Core",
        ["git"] = "Git"
    };

    public static string Normalise(string rawSkill)
    {
        if (string.IsNullOrWhiteSpace(rawSkill))
        {
            throw new ArgumentException("Skill name cannot be empty.", nameof(rawSkill));
        }

        var trimmed = rawSkill.Trim();
        var collapsed = string.Join(' ', trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        if (Aliases.TryGetValue(collapsed, out var standard))
        {
            return standard;
        }

        // Strip dots and common ".js" / "js" suffixes for lookup (e.g. "React.JS", "Node.js")
        var compact = collapsed.Replace(".", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
        if (Aliases.TryGetValue(compact, out standard))
        {
            return standard;
        }

        if (compact.Length > 2 && compact.EndsWith("js", StringComparison.OrdinalIgnoreCase))
        {
            var withoutJs = compact[..^2];
            if (Aliases.TryGetValue(withoutJs, out standard))
            {
                return standard;
            }
        }

        return collapsed;
    }
}