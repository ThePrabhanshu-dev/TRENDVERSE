using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Static catalog of the 18 TRENDVERSE categories with gradient / icon metadata.
/// </summary>
public static class CategoryCatalog
{
    public static readonly IReadOnlyList<CategoryInfo> All = new List<CategoryInfo>
    {
        new() { Slug = "artificial-intelligence", Name = "Artificial Intelligence", Description = "Models, agents, chips and the fast-moving world of machine intelligence.", Icon = "bi-cpu-fill", Gradient = "linear-gradient(135deg,#7c3aed 0%,#4f46e5 50%,#06b6d4 100%)", Accent = "#a78bfa", Glyph = "AI" },
        new() { Slug = "technology", Name = "Technology", Description = "Product launches, platforms and the engineering shaping everyday life.", Icon = "bi-cpu", Gradient = "linear-gradient(135deg,#0ea5e9 0%,#2563eb 55%,#1e1b4b 100%)", Accent = "#38bdf8", Glyph = "T" },
        new() { Slug = "india-news", Name = "India News", Description = "Headlines from every corner of the subcontinent, updated around the clock.", Icon = "bi-geo-alt-fill", Gradient = "linear-gradient(135deg,#f97316 0%,#dc2626 50%,#7c3aed 100%)", Accent = "#fb923c", Glyph = "IN" },
        new() { Slug = "world-news", Name = "World News", Description = "Global events, diplomacy and the stories crossing every border.", Icon = "bi-globe-americas", Gradient = "linear-gradient(135deg,#22d3ee 0%,#3b82f6 50%,#4c1d95 100%)", Accent = "#22d3ee", Glyph = "W" },
        new() { Slug = "business-finance", Name = "Business and Finance", Description = "Markets, earnings and the economics behind the headlines.", Icon = "bi-graph-up-arrow", Gradient = "linear-gradient(135deg,#10b981 0%,#0ea5e9 55%,#1e3a8a 100%)", Accent = "#34d399", Glyph = "B" },
        new() { Slug = "entertainment", Name = "Entertainment", Description = "Box office, streaming and everything the world is watching.", Icon = "bi-stars", Gradient = "linear-gradient(135deg,#ec4899 0%,#8b5cf6 55%,#312e81 100%)", Accent = "#f472b6", Glyph = "E" },
        new() { Slug = "bollywood", Name = "Bollywood", Description = "Indian cinema, releases, box office and celebrity culture.", Icon = "bi-film", Gradient = "linear-gradient(135deg,#f43f5e 0%,#a855f7 50%,#312e81 100%)", Accent = "#fb7185", Glyph = "B" },
        new() { Slug = "hollywood", Name = "Hollywood", Description = "Blockbusters, awards and the global entertainment machine.", Icon = "bi-camera-reels-fill", Gradient = "linear-gradient(135deg,#f59e0b 0%,#ec4899 50%,#4c1d95 100%)", Accent = "#fbbf24", Glyph = "H" },
        new() { Slug = "sports", Name = "Sports", Description = "Scores, transfers and the stories that keep the world watching.", Icon = "bi-trophy-fill", Gradient = "linear-gradient(135deg,#84cc16 0%,#14b8a6 50%,#0f172a 100%)", Accent = "#a3e635", Glyph = "S" },
        new() { Slug = "cricket", Name = "Cricket", Description = "Live scores, series coverage and the game that moves a nation.", Icon = "bi-circle-fill", Gradient = "linear-gradient(135deg,#22c55e 0%,#0d9488 45%,#312e81 100%)", Accent = "#4ade80", Glyph = "C" },
        new() { Slug = "gaming", Name = "Gaming", Description = "Releases, esports and the culture of play.", Icon = "bi-controller", Gradient = "linear-gradient(135deg,#8b5cf6 0%,#6366f1 50%,#0e7490 100%)", Accent = "#a78bfa", Glyph = "G" },
        new() { Slug = "education", Name = "Education", Description = "Learning, exams, policy and the future of the classroom.", Icon = "bi-mortarboard-fill", Gradient = "linear-gradient(135deg,#06b6d4 0%,#0ea5e9 50%,#4338ca 100%)", Accent = "#22d3ee", Glyph = "Ed" },
        new() { Slug = "science", Name = "Science", Description = "Discovery, space and the frontiers of human knowledge.", Icon = "bi-rocket-takeoff-fill", Gradient = "linear-gradient(135deg,#3b82f6 0%,#6366f1 50%,#1e1b4b 100%)", Accent = "#818cf8", Glyph = "S" },
        new() { Slug = "health-lifestyle", Name = "Health and Lifestyle", Description = "Wellness, nutrition, fitness and living a longer life.", Icon = "bi-heart-pulse-fill", Gradient = "linear-gradient(135deg,#f43f5e 0%,#db2777 45%,#4c1d95 100%)", Accent = "#fb7185", Glyph = "H" },
        new() { Slug = "automobile", Name = "Automobile", Description = "New launches, EVs and the future of how we move.", Icon = "bi-car-front-fill", Gradient = "linear-gradient(135deg,#0ea5e9 0%,#7c3aed 50%,#1e1b4b 100%)", Accent = "#22d3ee", Glyph = "A" },
        new() { Slug = "startups", Name = "Startups", Description = "Founders, funding rounds and the companies trying to change everything.", Icon = "bi-rocket-fill", Gradient = "linear-gradient(135deg,#f97316 0%,#ec4899 50%,#7c3aed 100%)", Accent = "#fb923c", Glyph = "S" },
        new() { Slug = "government-jobs", Name = "Government and Jobs", Description = "Policy, recruitment, results and everything from the public sector.", Icon = "bi-bank", Gradient = "linear-gradient(135deg,#64748b 0%,#334155 45%,#1e1b4b 100%)", Accent = "#94a3b8", Glyph = "G" },
        new() { Slug = "social-media", Name = "Social Media", Description = "Platforms, creators, virality and the conversations of the internet.", Icon = "bi-share-fill", Gradient = "linear-gradient(135deg,#a855f7 0%,#6366f1 50%,#0891b2 100%)", Accent = "#c084fc", Glyph = "#" }
    };

    public static CategoryInfo? Find(string? slug) =>
        string.IsNullOrWhiteSpace(slug)
            ? null
            : All.FirstOrDefault(c => string.Equals(c.Slug, slug, StringComparison.OrdinalIgnoreCase));

    public static string NameFor(string? slug) => Find(slug)?.Name ?? slug ?? "General";

    /// <summary>Best-effort mapping of a free-text topic to one of the 18 categories.</summary>
    public static string GuessCategory(string title, string? source = null) =>
        GuessCategoryOrNull(title, source) ?? "world-news";

    /// <summary>
    /// Maps a free-text topic to one of the 18 categories, returning <c>null</c> when no
    /// keyword matched. Callers can then fall back to a feed-level category.
    /// </summary>
    public static string? GuessCategoryOrNull(string title, string? source = null)
    {
        var t = (title + " " + (source ?? string.Empty)).ToLowerInvariant();

        // Ordered from the most specific category to the most generic one. The first
        // matching rule wins, so broad topics (technology, business, entertainment) must
        // stay last or they would shadow the narrower categories above them.
        (string Slug, string[] Keys)[] rules =
        {
            ("cricket", new[] { "cricket", "wicket", "batsman", "innings", "test match", "t20", "ipl", "bcci", "icc", "odi", "ashwin", "kohli", "boundary", "cricketer", "champions trophy", "white ball" }),
            ("bollywood", new[] { "bollywood", "hindi film", "hindi cinema", "bollywood actor", "bollywood actress", "bollywood singer", "bollywood movie", "box office collection", "suriya", "rajinikanth", "shah rukh khan", "salman khan", "deepika padukone", "akshay kumar", "ajay devgn", "vijay bhushan", "prabhas", "allu arjun", "rashmika" }),
            ("hollywood", new[] { "hollywood", "oscar", "grammy", "netflix", "hbo", "marvel", "dc studios", "blockbuster", "box office", "disney", "sony pictures", "warner bros", "celebrity" }),
            ("artificial-intelligence", new[] { "artificial intelligence", "machine learning", "llm", "gpt", "chatbot", "openai", "anthropic", "deepseek", "neural", "ai model", "ai chip", "ai agent", "ai tool", "github copilot", "microsoft copilot", "google gemini", "gemini model", "anthropic claude", "claude ai", "nvidia", "midjourney", "stable diffusion", "hugging face" }),
            ("gaming", new[] { "gaming", "gameplay", "video game", "videogame", "playstation", "xbox", "nintendo", "esports", "console", "rpg", "steam deck", "game trailer" }),
            ("startups", new[] { "startup", "start-up", "funding round", "seed round", "series a", "series b", "unicorn", "valuation", "venture capital", "vc fund", "accelerator" }),
            ("social-media", new[] { "social media", "instagram", "facebook", "twitter", "tiktok", "youtube", "whatsapp", "linkedin", "reddit", "influencer", "viral" }),
            ("automobile", new[] { "automobile", "car", "cars", "suv", "sedan", "hatchback", "crossover", "tesla", "electric vehicle", "two-wheeler", "motorcycle", "bmw", "mercedes", "motors" }),
            ("government-jobs", new[] { "government", "jobs", "job", "recruitment", "sarkari", "vacancy", "railway", "ssc", "bank exam", "police", "parliament", "ministry", "new bill", "bill passed", "lottery", "yojana", "scheme" }),
            ("business-finance", new[] { "business", "market", "stock", "shares", "economy", "inflation", "gdp", "ipo", "bank", "rupee", "dollar", "earnings", "trade", "tariff" }),
            ("science", new[] { "science", "space", "nasa", "isro", "research", "physics", "quantum", "satellite", "rocket", "mars", "discovery", "scientists" }),
            ("health-lifestyle", new[] { "health", "wellness", "fitness", "diet", "nutrition", "sleep", "mental health", "yoga", "skin", "doctor", "hospital" }),
            ("education", new[] { "education", "school", "college", "university", "student", "exam result", "board exam", "cbse", "neet", "jee", "upsc", "scholarship", "ibps", "scorecard", "mains exam", "prelims exam" }),
            ("india-news", new[] { "india", "indian", "delhi", "mumbai", "bengaluru", "kerala", "maharashtra", "tamil nadu", "modi", "rahul gandhi", "supreme court", "karnataka", "rajasthan", "bihar", "gujarat" }),
            ("world-news", new[] { "trump", "biden", "putin", "ukraine", "gaza", "israel", "china", "russia", "europe", "united nations", "ceasefire", "election", "washington" }),
            ("sports", new[] { "football", "soccer", "tennis", "olympic", "nba", "formula 1", "f1", "hockey", "badminton", "athletics", "premier league" }),
            ("entertainment", new[] { "entertainment", "celebrity", "tv show", "streaming", "concert", "music", "album", "festival", "awards" }),
            ("technology", new[] { "technology", "tech", "software", "semiconductor", "iphone", "android", "google", "microsoft", "apple", "meta platform", "meta ai", "mark zuckerberg", "samsung", "internet", "smartphone" })
        };

        foreach (var (slug, keys) in rules)
        {
            if (keys.Any(k => ContainsTerm(t, k)))
                return slug;
        }

        return "world-news";
    }

    /// <summary>
    /// Word-boundary aware keyword match. Short keywords (e.g. "car") must not match
    /// inside longer words (e.g. "Suvarna" contains "suv", "Ottawa" contains "ttw").
    /// </summary>
    private static bool ContainsTerm(string haystack, string term)
    {
        if (term.Length < 4)
        {
            var index = haystack.IndexOf(term, StringComparison.Ordinal);
            while (index >= 0)
            {
                var beforeOk = index == 0 || !char.IsLetterOrDigit(haystack[index - 1]);
                var afterIndex = index + term.Length;
                var afterOk = afterIndex >= haystack.Length || !char.IsLetterOrDigit(haystack[afterIndex]);
                if (beforeOk && afterOk) return true;
                index = haystack.IndexOf(term, index + 1, StringComparison.Ordinal);
            }

            return false;
        }

        return haystack.Contains(term, StringComparison.Ordinal);
    }
}
