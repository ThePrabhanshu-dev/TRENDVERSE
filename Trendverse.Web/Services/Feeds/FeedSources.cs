namespace Trendverse.Web.Services.Feeds;

/// <summary>
/// A free, publicly accessible RSS/Atom feed used as a live data source.
/// </summary>
/// <param name="Name">Publisher display name.</param>
/// <param name="Url">Feed URL.</param>
/// <param name="CategorySlug">TRENDVERSE category the feed maps to.</param>
public sealed record FeedSource(string Name, string Url, string CategorySlug);

/// <summary>
/// Catalogue of every live feed TRENDVERSE consumes. All sources are free and public.
/// </summary>
public static class FeedSources
{
    public static readonly IReadOnlyList<FeedSource> All = new List<FeedSource>
    {
        // Technology & AI
        new("TechCrunch", "https://techcrunch.com/feed/", "technology"),
        new("The Verge", "https://www.theverge.com/rss/index.xml", "technology"),
        new("Ars Technica", "https://feeds.arstechnica.com/arstechnica/index", "artificial-intelligence"),
        new("BBC Technology", "https://feeds.bbci.co.uk/news/technology/rss.xml", "technology"),
        new("The Guardian Technology", "https://www.theguardian.com/uk/technology/rss", "technology"),
        new("Business Standard Technology", "https://www.business-standard.com/rss/technology-102.rss", "technology"),
        new("TechCrunch AI", "https://techcrunch.com/category/artificial-intelligence/feed/", "artificial-intelligence"),
        new("The Verge AI", "https://www.theverge.com/rss/ai-artificial-intelligence/index.xml", "artificial-intelligence"),

        // India & World
        new("BBC India", "https://feeds.bbci.co.uk/news/world/asia/india/rss.xml", "india-news"),
        new("The Hindu", "https://www.thehindu.com/news/national/feeder/default.rss", "india-news"),
        new("NDTV", "https://feeds.feedburner.com/ndtvnews-top-stories", "india-news"),
        new("BBC World", "https://feeds.bbci.co.uk/news/world/rss.xml", "world-news"),
        new("The Guardian World", "https://www.theguardian.com/world/rss", "world-news"),

        // Business & Startups
        new("BBC Business", "https://feeds.bbci.co.uk/news/business/rss.xml", "business-finance"),
        new("The Guardian Business", "https://www.theguardian.com/business/rss", "business-finance"),
        new("Business Standard Economy", "https://www.business-standard.com/rss/economy-102.rss", "business-finance"),
        new("TechCrunch Startups", "https://techcrunch.com/category/startups/feed/", "startups"),
        new("EU-Startups", "https://www.eu-startups.com/feed/", "startups"),

        // Entertainment & Film
        new("BBC Entertainment", "https://feeds.bbci.co.uk/news/entertainment_and_arts/rss.xml", "entertainment"),
        new("The Guardian Life and Style", "https://www.theguardian.com/lifeandstyle/rss", "entertainment"),
        new("The Indian Express Entertainment", "https://www.indianexpress.com/section/entertainment/feed/", "entertainment"),
        new("Indian Television News", "https://feeds.feedburner.com/IndianTelevisionNews", "entertainment"),
        new("The Guardian Film", "https://www.theguardian.com/film/rss", "hollywood"),
        new("The Hollywood Reporter", "https://www.hollywoodreporter.com/feed/", "hollywood"),
        new("Deadline", "https://deadline.com/feed/", "hollywood"),
        new("Bollywood Hungama", "https://www.bollywoodhungama.com/rss/news.xml", "bollywood"),

        // Sports & Cricket
        new("BBC Sport", "https://feeds.bbci.co.uk/sport/rss.xml", "sports"),
        new("BBC Cricket", "https://feeds.bbci.co.uk/sport/cricket/rss.xml", "cricket"),
        new("ESPNcricinfo", "https://www.espncricinfo.com/rss/content/story/feeds/0.xml", "cricket"),
        new("The Guardian Sport", "https://www.theguardian.com/sport/rss", "sports"),

        // Gaming
        new("Eurogamer", "https://www.eurogamer.net/feed", "gaming"),
        new("GameSpot", "https://www.gamespot.com/feeds/mashup/", "gaming"),
        new("GamesIndustry.biz", "https://www.gamesindustry.biz/feed", "gaming"),

        // Science, Health, Education
        new("NASA", "https://www.nasa.gov/news-release/feed/", "science"),
        new("BBC Science", "https://feeds.bbci.co.uk/news/science_and_environment/rss.xml", "science"),
        new("The Guardian Science", "https://www.theguardian.com/science/rss", "science"),
        new("BBC Health", "https://feeds.bbci.co.uk/news/health/rss.xml", "health-lifestyle"),
        new("The Guardian Life and Style (Health)", "https://www.theguardian.com/society/health/rss", "health-lifestyle"),
        new("BBC Education", "https://feeds.bbci.co.uk/news/education/rss.xml", "education"),
        new("The Guardian Education", "https://www.theguardian.com/education/rss", "education"),

        // Automobile
        new("InsideEVs", "https://insideevs.com/rss/articles/all/", "automobile"),
        new("Carscoops", "https://www.carscoops.com/feed/", "automobile"),

        // Government & Jobs
        new("BBC Government (Politics)", "https://feeds.bbci.co.uk/news/politics/rss.xml", "government-jobs"),
        new("Sarkari Result", "https://sarkariresult.com/rss", "government-jobs"),

        // Social Media
        new("Social Media Today", "https://socialmediatoday.com/feeds/news/", "social-media"),
        new("The Verge Social", "https://www.theverge.com/rss/social/index.xml", "social-media")
    };

    public static IEnumerable<FeedSource> ForCategory(string? slug) =>
        string.IsNullOrWhiteSpace(slug)
            ? Enumerable.Empty<FeedSource>()
            : All.Where(f => string.Equals(f.CategorySlug, slug, StringComparison.OrdinalIgnoreCase));
}
