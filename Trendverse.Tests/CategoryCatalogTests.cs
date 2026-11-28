using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

public class CategoryCatalogTests
{
    [Fact]
    public void All_ContainsTheEighteenRequiredCategories()
    {
        Assert.Equal(18, CategoryCatalog.All.Count);
    }

    [Theory]
    [InlineData("artificial-intelligence")]
    [InlineData("technology")]
    [InlineData("india-news")]
    [InlineData("world-news")]
    [InlineData("business-finance")]
    [InlineData("entertainment")]
    [InlineData("bollywood")]
    [InlineData("hollywood")]
    [InlineData("sports")]
    [InlineData("cricket")]
    [InlineData("gaming")]
    [InlineData("education")]
    [InlineData("science")]
    [InlineData("health-lifestyle")]
    [InlineData("automobile")]
    [InlineData("startups")]
    [InlineData("government-jobs")]
    [InlineData("social-media")]
    public void Find_ResolvesEveryRequiredSlug(string slug)
    {
        var category = CategoryCatalog.Find(slug);

        Assert.NotNull(category);
        Assert.Equal(slug, category!.Slug);
        Assert.False(string.IsNullOrWhiteSpace(category.Name));
        Assert.False(string.IsNullOrWhiteSpace(category.Gradient));
    }

    [Fact]
    public void Slugs_AreUnique()
    {
        var slugs = CategoryCatalog.All.Select(c => c.Slug).ToList();

        Assert.Equal(slugs.Count, slugs.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [InlineData("ICC Champions Trophy final", "cricket")]
    [InlineData("OpenAI releases a new AI model", "artificial-intelligence")]
    [InlineData("Tesla electric vehicle recall", "automobile")]
    [InlineData("Sensex closes higher on market gains", "business-finance")]
    [InlineData("ISRO launches a new satellite", "science")]
    [InlineData("Instagram adds a new social media feature", "social-media")]
    public void GuessCategory_AssignsTheExpectedCategory(string title, string expected)
    {
        Assert.Equal(expected, CategoryCatalog.GuessCategory(title));
    }

    [Fact]
    public void GuessCategory_DoesNotMatchKeywordsInsideLongerWords()
    {
        // "Suvarna" contains "suv" - it must not trigger the automobile rule.
        Assert.NotEqual("automobile", CategoryCatalog.GuessCategory("Suvarna Keralam"));
        Assert.NotEqual("automobile", CategoryCatalog.GuessCategory("Carbide factory output dips"));
    }

    [Fact]
    public void GuessCategory_FallsBackToWorldNewsForUnknownTopics()
    {
        Assert.Equal("world-news", CategoryCatalog.GuessCategory("Zzzqqq gibberish topic"));
    }

    [Fact]
    public void NameFor_ReturnsTheDisplayNameOrTheRawSlug()
    {
        Assert.Equal("Cricket", CategoryCatalog.NameFor("cricket"));
        Assert.Equal("unknown-slug", CategoryCatalog.NameFor("unknown-slug"));
    }

    [Fact]
    public void FeedSources_AreUniqueAndMappedToKnownCategories()
    {
        var slugs = CategoryCatalog.All.Select(c => c.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.NotEmpty(FeedSources.All);
        Assert.Equal(FeedSources.All.Count, FeedSources.All.Select(f => f.Url).Distinct().Count());

        foreach (var feed in FeedSources.All)
        {
            Assert.True(slugs.Contains(feed.CategorySlug), $"Unknown category '{feed.CategorySlug}' for feed '{feed.Name}'");
            Assert.StartsWith("https://", feed.Url, StringComparison.OrdinalIgnoreCase);
        }
    }
}