using System.Text.Json;
using Trendverse.Web.Filters;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Tests;

public class SeoUrlBuilderTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("", "/")]
    [InlineData("/home", "/")]
    [InlineData("/home/index", "/")]
    [InlineData("/home/about", "/about")]
    [InlineData("/about", "/about")]
    [InlineData("/home/privacy", "/privacy")]
    [InlineData("/privacy", "/privacy")]
    [InlineData("/trending", "/trending")]
    [InlineData("/trending/index", "/trending")]
    [InlineData("/trending/details/abc123", "/topic/abc123")]
    [InlineData("/topic/abc123", "/topic/abc123")]
    [InlineData("/categories", "/categories")]
    [InlineData("/category", "/categories")]
    [InlineData("/category/index", "/categories")]
    [InlineData("/category/all", "/categories")]
    [InlineData("/category/cricket", "/category/cricket")]
    [InlineData("/search", "/search")]
    public void BuildRelative_MapsEveryRouteToItsCanonicalPath(string path, string expected)
    {
        Assert.Equal(expected, SeoUrlBuilder.BuildRelative(path));
    }

    [Fact]
    public void BuildRelative_LowercasesThePath()
    {
        Assert.Equal("/trending", SeoUrlBuilder.BuildRelative("/Trending"));
        Assert.Equal("/topic/abc123", SeoUrlBuilder.BuildRelative("/Topic/ABC123"));
    }

    [Fact]
    public void BuildRelative_TurnsTheSlugQueryIntoACategoryPath()
    {
        var query = new Dictionary<string, string?> { ["slug"] = "cricket" };

        Assert.Equal("/category/cricket", SeoUrlBuilder.BuildRelative("/category", query));
        Assert.Equal("/category/cricket", SeoUrlBuilder.BuildRelative("/Category/Index", query));
    }

    [Fact]
    public void BuildRelative_KeepsTheErrorPathOutOfTheRedirectFlow()
    {
        Assert.Equal("/home/error", SeoUrlBuilder.BuildRelative("/Home/Error"));
    }

    [Theory]
    [InlineData("ICC Champions Trophy", "icc-champions-trophy")]
    [InlineData("  Cricket   News  ", "cricket-news")]
    [InlineData("AI/ML & Robotics", "ai-ml-robotics")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Slugify_ProducesLowercaseHyphenatedSlugs(string? input, string expected)
    {
        Assert.Equal(expected, SeoUrlBuilder.Slugify(input));
    }

    [Fact]
    public void Absolute_JoinsTheSiteRootAndTheRelativePath()
    {
        Assert.Equal("https://trendverse.app/", SeoUrlBuilder.Absolute("https://trendverse.app", "/"));
        Assert.Equal("https://trendverse.app/", SeoUrlBuilder.Absolute("https://trendverse.app/", "/"));
        Assert.Equal("https://trendverse.app/trending", SeoUrlBuilder.Absolute("https://trendverse.app", "/trending"));
        Assert.Equal("https://trendverse.app/trending", SeoUrlBuilder.Absolute("https://trendverse.app/", "trending"));
    }

    [Fact]
    public void HasOnlyTrackingParameters_IgnoresMeaningfulQueryStrings()
    {
        var trackingOnly = new Dictionary<string, string?> { ["utm_source"] = "newsletter" };
        var meaningful = new Dictionary<string, string?> { ["query"] = "cricket" };

        Assert.True(SeoUrlBuilder.HasOnlyTrackingParameters(trackingOnly));
        Assert.True(SeoUrlBuilder.HasOnlyTrackingParameters(null));
        Assert.False(SeoUrlBuilder.HasOnlyTrackingParameters(meaningful));
    }
}

public class SeoMetadataTests
{
    [Fact]
    public void BuildTitle_CombinesThePageTitleWithTheSiteName()
    {
        Assert.Equal("Trending | TRENDVERSE", SeoMetadata.BuildTitle("Trending"));
    }

    [Fact]
    public void BuildTitle_FallsBackToTheSiteNameWhenThereIsNoTitle()
    {
        Assert.Equal("TRENDVERSE", SeoMetadata.BuildTitle(null));
        Assert.Equal("TRENDVERSE", SeoMetadata.BuildTitle("   "));
    }

    [Fact]
    public void BuildTitle_DoesNotRepeatTheSiteName()
    {
        Assert.Equal("TRENDVERSE", SeoMetadata.BuildTitle("TRENDVERSE"));
    }

    [Fact]
    public void BuildTitle_ClampsLongTitlesToTheMaximumLength()
    {
        var title = SeoMetadata.BuildTitle(new string('a', 200));

        Assert.True(title.Length <= SeoMetadata.MaxTitleLength, $"Title was {title.Length} characters.");
    }

    [Fact]
    public void BuildDescription_ClampsLongDescriptionsToTheMaximumLength()
    {
        var description = SeoMetadata.BuildDescription(new string('b', 400));

        Assert.True(description.Length <= SeoMetadata.MaxDescriptionLength,
            $"Description was {description.Length} characters.");
        Assert.EndsWith("...", description);
    }

    [Fact]
    public void BuildDescription_UsesTheFallbackWhenTheDescriptionIsEmpty()
    {
        Assert.Equal("fallback text", SeoMetadata.BuildDescription("  ", "fallback text"));
    }

    [Fact]
    public void BuildDescription_AlwaysReturnsSomethingWhenNoFallbackIsGiven()
    {
        var description = SeoMetadata.BuildDescription(null);

        Assert.False(string.IsNullOrWhiteSpace(description));
    }

    [Fact]
    public void Robots_ProducesTheExpectedDirectives()
    {
        Assert.Equal("index, follow", SeoMetadata.Robots(index: true, follow: true));
        Assert.Equal("noindex, follow", SeoMetadata.Robots(index: false, follow: true));
        Assert.Equal("noindex, nofollow", SeoMetadata.Robots(index: false, follow: false));
        Assert.Equal("noindex, follow", SeoMetadata.NoIndexFollow);
    }

    [Fact]
    public void Truncate_KeepsShortValuesUntouched()
    {
        Assert.Equal("short", SeoMetadata.Truncate("short", 20));
    }

    [Fact]
    public void Truncate_CutsOnAWordBoundary()
    {
        var result = SeoMetadata.Truncate("Trending topics from around the world today", 30);

        Assert.EndsWith("...", result);
        Assert.True(result.Length <= 30, $"Result was {result.Length} characters.");
        Assert.Equal("Trending topics from around...", result);
    }
}

public class SitemapBuilderTests
{
    [Fact]
    public void Build_ProducesAWellFormedSitemapDocument()
    {
        var xml = SitemapBuilder.Build("https://trendverse.app", new[]
        {
            new SitemapEntry("/", Priority: 1.0, ChangeFrequency: "hourly"),
            new SitemapEntry("/trending", Priority: 0.9, ChangeFrequency: "hourly"),
            new SitemapEntry("/topic/abc", DateTimeOffset.UtcNow, "daily", 0.6)
        });

        var document = System.Xml.Linq.XDocument.Parse(xml);

        Assert.Equal("urlset", document.Root!.Name.LocalName);
        Assert.Equal(3, document.Root.Elements().Count());
        Assert.Contains("https://trendverse.app/trending", xml);
        Assert.Contains("<changefreq>daily</changefreq>", xml);
        Assert.Contains("<lastmod>", xml);
    }

    [Fact]
    public void Build_SkipsEntriesWithoutAPath()
    {
        var xml = SitemapBuilder.Build("https://trendverse.app", new[]
        {
            new SitemapEntry(""),
            new SitemapEntry("   "),
            new SitemapEntry("/about")
        });

        var document = System.Xml.Linq.XDocument.Parse(xml);

        Assert.Single(document.Root!.Elements());
    }

    [Fact]
    public void Build_ClampsThePriorityIntoTheValidRange()
    {
        var xml = SitemapBuilder.Build("https://trendverse.app", new[]
        {
            new SitemapEntry("/a", Priority: 4.2),
            new SitemapEntry("/b", Priority: -1.5)
        });

        Assert.Contains("<priority>1</priority>", xml);
        Assert.Contains("<priority>0</priority>", xml);
    }
}

public class StructuredDataBuilderTests
{
    [Fact]
    public void WebSite_ContainsTheSchemaContextAndSearchAction()
    {
        var json = StructuredDataBuilder.WebSite("https://trendverse.app");

        using var document = JsonDocument.Parse(json);

        Assert.Equal("https://schema.org", document.RootElement.GetProperty("@context").GetString());
        Assert.Equal("WebSite", document.RootElement.GetProperty("@type").GetString());
        Assert.Equal("https://trendverse.app/", document.RootElement.GetProperty("url").GetString());
        Assert.Equal("SearchAction",
            document.RootElement.GetProperty("potentialAction").GetProperty("@type").GetString());
    }

    [Fact]
    public void Organization_UsesTheSiteNameAndLogo()
    {
        var json = StructuredDataBuilder.Organization("https://trendverse.app");

        using var document = JsonDocument.Parse(json);

        Assert.Equal("Organization", document.RootElement.GetProperty("@type").GetString());
        Assert.Equal("TRENDVERSE", document.RootElement.GetProperty("name").GetString());
        Assert.Equal("https://trendverse.app/img/logo.png", document.RootElement.GetProperty("logo").GetString());
    }

    [Fact]
    public void ItemList_ListsEveryItemWithAnAbsoluteUrl()
    {
        var json = StructuredDataBuilder.ItemList("https://trendverse.app", "Trending", new[]
        {
            ("First topic", "/topic/one", (string?)null),
            ("Second topic", "/topic/two", (string?)null)
        });

        using var document = JsonDocument.Parse(json);

        Assert.Equal("ItemList", document.RootElement.GetProperty("@type").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("numberOfItems").GetInt32());
        Assert.Equal("https://trendverse.app/topic/one",
            document.RootElement.GetProperty("itemListElement")[0].GetProperty("url").GetString());
    }

    [Fact]
    public void BreadcrumbList_StartsAtHomeAndKeepsTheGivenOrder()
    {
        var json = StructuredDataBuilder.BreadcrumbList("https://trendverse.app",
            ("Trending", "/trending"),
            ("Cricket", "/category/cricket"));

        using var document = JsonDocument.Parse(json);

        var items = document.RootElement.GetProperty("itemListElement");

        Assert.Equal(3, items.GetArrayLength());
        Assert.Equal("Home", items[0].GetProperty("name").GetString());
        Assert.Equal(1, items[0].GetProperty("position").GetInt32());
        Assert.Equal("Trending", items[1].GetProperty("name").GetString());
        Assert.Equal("Cricket", items[2].GetProperty("name").GetString());
        Assert.Equal("https://trendverse.app/category/cricket", items[2].GetProperty("item").GetString());
    }

    [Fact]
    public void NewsArticle_EscapesMarkupSoTheScriptBlockCannotBeBrokenOutOf()
    {
        var json = StructuredDataBuilder.NewsArticle(
            "https://trendverse.app",
            "Headline </script><script>alert(1)</script>",
            "Description",
            "Source",
            "/topic/one",
            DateTimeOffset.UtcNow);

        Assert.DoesNotContain("</script>", json, StringComparison.OrdinalIgnoreCase);

        using var document = JsonDocument.Parse(json);

        Assert.Equal("NewsArticle", document.RootElement.GetProperty("@type").GetString());
        Assert.True(document.RootElement.GetProperty("isAccessibleForFree").GetBoolean());
    }

    [Fact]
    public void ItemList_OmitsTheImageKeyWhenThereIsNoImage()
    {
        var json = StructuredDataBuilder.ItemList("https://trendverse.app", "Trending", new[]
        {
            ("First topic", "/topic/one", (string?)null)
        });

        using var document = JsonDocument.Parse(json);

        var item = document.RootElement.GetProperty("itemListElement")[0];

        Assert.False(item.TryGetProperty("image", out _));
    }

    [Fact]
    public void NewsArticle_OmitsTheImageKeyWhenThereIsNoImage()
    {
        var json = StructuredDataBuilder.NewsArticle(
            "https://trendverse.app",
            "Headline",
            "Description",
            "Source",
            "/topic/one",
            DateTimeOffset.UtcNow);

        using var document = JsonDocument.Parse(json);

        Assert.False(document.RootElement.TryGetProperty("image", out _));
    }

    [Fact]
    public void ScriptTag_KeepsTheJsonLdMimeTypeReadable()
    {
        var tag = StructuredDataBuilder.ScriptTag("{\"@type\":\"WebSite\"}");

        Assert.StartsWith("<script type=\"application/ld+json\">", tag, StringComparison.Ordinal);
        Assert.EndsWith("</script>", tag, StringComparison.Ordinal);
        Assert.DoesNotContain("&#x2B;", tag, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ScriptTag_NeutralisesAClosingScriptSequence()
    {
        var tag = StructuredDataBuilder.ScriptTag("{\"name\":\"</script>\"}");

        Assert.DoesNotContain("</script>", tag.Substring(0, tag.Length - "</script>".Length), StringComparison.OrdinalIgnoreCase);
    }
}

public class SeoRedirectMiddlewareTests
{
    [Fact]
    public void BuildTarget_KeepsMeaningfulQueryParameters()
    {
        var query = new Dictionary<string, string?> { ["query"] = "cricket" };

        Assert.Equal("/search?query=cricket", SeoRedirectMiddleware.BuildTarget("/search", query));
    }

    [Fact]
    public void BuildTarget_StripsTrackingParametersAndTheSlug()
    {
        var query = new Dictionary<string, string?>
        {
            ["utm_source"] = "newsletter",
            ["gclid"] = "abc",
            ["slug"] = "cricket"
        };

        Assert.Equal("/category/cricket", SeoRedirectMiddleware.BuildTarget("/category/cricket", query));
    }

    [Fact]
    public void BuildTarget_ReturnsTheCanonicalPathWhenNothingMeaningfulIsLeft()
    {
        var query = new Dictionary<string, string?> { ["utm_campaign"] = "launch" };

        Assert.Equal("/trending", SeoRedirectMiddleware.BuildTarget("/trending", query));
    }

    [Fact]
    public void BuildTarget_UrlEncodesTheQueryValues()
    {
        var query = new Dictionary<string, string?> { ["query"] = "icc champions" };

        Assert.Equal("/search?query=icc%20champions", SeoRedirectMiddleware.BuildTarget("/search", query));
    }
}
