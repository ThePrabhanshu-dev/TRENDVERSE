using Xunit;

namespace Trendverse.Tests;

/// <summary>
/// Guards the front-end asset pipeline: the minified files that production serves must exist,
/// must actually be smaller than the sources, and the layout must reference them.
/// </summary>
public class AssetPipelineTests
{
    private static string WebProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Trendverse.Web");
            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the Trendverse.Web project directory.");
    }

    private static FileInfo Asset(string relativePath)
    {
        var file = new FileInfo(Path.Combine(WebProjectRoot(), relativePath.Replace('/', Path.DirectorySeparatorChar)));
        Assert.True(file.Exists, $"Expected asset '{relativePath}' to exist.");
        return file;
    }

    [Theory]
    [InlineData("wwwroot/css/site.css", "wwwroot/css/site.min.css")]
    [InlineData("wwwroot/js/site.js", "wwwroot/js/site.min.js")]
    public void MinifiedAsset_IsSmallerThanItsSource(string sourcePath, string minPath)
    {
        var source = Asset(sourcePath);
        var min = Asset(minPath);

        Assert.True(min.Length < source.Length,
            $"'{minPath}' ({min.Length} bytes) should be smaller than '{sourcePath}' ({source.Length} bytes).");
    }

    [Fact]
    public void Layout_ServesTheMinifiedAssetsInProduction()
    {
        var layout = File.ReadAllText(Path.Combine(WebProjectRoot(), "Views", "Shared", "_Layout.cshtml"));

        Assert.Contains("site.min.css", layout, StringComparison.Ordinal);
        Assert.Contains("site.min.js", layout, StringComparison.Ordinal);
    }

    [Fact]
    public void TopicPage_OffersTheSupportPromptAtTheMomentOfValue()
    {
        var details = File.ReadAllText(Path.Combine(WebProjectRoot(), "Views", "Trending", "Details.cshtml"));

        Assert.Contains("_SupportPrompt", details, StringComparison.Ordinal);
    }
}
