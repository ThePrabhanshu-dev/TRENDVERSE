using Xunit;

namespace Trendverse.Tests;

/// <summary>
/// Guards the deployment packaging. Runtime state (newsletter subscribers, visitor stats,
/// supporters) lives in <c>App_Data</c> and must never be copied into a container image or a
/// publish output, and the container health check must actually probe the health endpoint.
/// </summary>
public class DeploymentPackagingTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "TRENDVERSE.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the repository root.");
    }

    private static string WebProjectRoot() => Path.Combine(RepositoryRoot(), "Trendverse.Web");

    [Fact]
    public void DockerIgnore_ExcludesTheRuntimeDataFolder()
    {
        var dockerIgnore = File.ReadAllText(Path.Combine(RepositoryRoot(), ".dockerignore"));

        Assert.Contains("**/App_Data/", dockerIgnore, StringComparison.Ordinal);
    }

    [Fact]
    public void WebProject_NeverPublishesTheRuntimeDataFolder()
    {
        var project = File.ReadAllText(Path.Combine(WebProjectRoot(), "Trendverse.Web.csproj"));

        Assert.Contains("App_Data/**", project, StringComparison.Ordinal);
    }

    [Fact]
    public void DockerImage_ProbesTheHealthEndpointInsteadOfStartingASecondInstance()
    {
        var dockerfile = File.ReadAllText(Path.Combine(RepositoryRoot(), "Dockerfile"));

        Assert.Contains("HEALTHCHECK", dockerfile, StringComparison.Ordinal);
        Assert.Contains("/api/health", dockerfile, StringComparison.Ordinal);
        Assert.DoesNotContain("CMD [\"dotnet\", \"Trendverse.Web.dll\"]", dockerfile, StringComparison.Ordinal);
    }

    [Fact]
    public void GitIgnore_ExcludesTheRuntimeDataFolder()
    {
        var gitIgnore = File.ReadAllText(Path.Combine(RepositoryRoot(), ".gitignore"));

        Assert.Contains("App_Data/", gitIgnore, StringComparison.Ordinal);
    }
}
