namespace HireFlow.UnitTests.Helpers;

internal static class TestPathHelper
{
    public static string GetRepoFile(params string[] segments)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HireFlow.sln")))
            {
                return Path.Combine([dir.FullName, .. segments]);
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing HireFlow.sln.");
    }
}