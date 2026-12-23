using System.Text;
using Microsoft.Extensions.Options;
using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// TRENDVERSE AI: a local, key-free chat assistant.
/// <para>
/// The site has no database and no paid APIs, so the assistant answers from data it already
/// has: the live trending snapshot, the category catalog, the explainer library and the
/// configured contact details. It never calls an external model and never invents numbers.
/// </para>
/// </summary>
public sealed class ChatBotService : IChatBotService
{
    /// <summary>Longest question the assistant accepts.</summary>
    public const int MaxMessageLength = 600;

    private const int TopicLimit = 5;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "of", "to", "in", "on", "for", "is", "are", "was", "were",
        "be", "been", "being", "what", "whats", "which", "who", "whom", "whose", "when", "where",
        "why", "how", "do", "does", "did", "can", "could", "should", "would", "will", "shall",
        "may", "might", "i", "me", "my", "we", "our", "you", "your", "it", "its", "this", "that",
        "these", "those", "there", "here", "about", "with", "from", "at", "by", "as", "but", "if",
        "not", "no", "so", "than", "then", "too", "very", "just", "now", "today", "current",
        "currently", "recent", "recently", "show", "tell", "give", "find", "list", "please",
        "want", "need", "know", "any", "all", "some", "more", "most", "trend", "trending", "top",
        "news", "latest", "topic", "topics", "story", "stories", "hot", "popular"
    };

    private static readonly string[] DefaultSuggestions =
    {
        "What's trending now?",
        "Top Artificial Intelligence topics",
        "How are topics ranked?",
        "How can I contact the owner?"
    };

    private static readonly Dictionary<string, string[]> CategoryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["artificial-intelligence"] = new[] { "ai", "artificial intelligence", "machine learning", "llm", "chatgpt" },
        ["technology"] = new[] { "tech", "technology", "gadgets" },
        ["india-news"] = new[] { "india", "india news" },
        ["world-news"] = new[] { "world", "world news", "global" },
        ["business-finance"] = new[] { "business", "finance", "markets", "stock market", "economy" },
        ["entertainment"] = new[] { "entertainment" },
        ["bollywood"] = new[] { "bollywood" },
        ["hollywood"] = new[] { "hollywood" },
        ["sports"] = new[] { "sports", "sport" },
        ["cricket"] = new[] { "cricket" },
        ["gaming"] = new[] { "gaming", "games" },
        ["education"] = new[] { "education", "exams" },
        ["science"] = new[] { "science", "space" },
        ["health-lifestyle"] = new[] { "health", "lifestyle", "wellness" },
        ["automobile"] = new[] { "automobile", "auto", "cars" },
        ["startups"] = new[] { "startups", "startup", "start-up" },
        ["government-jobs"] = new[] { "government", "jobs", "job" },
        ["social-media"] = new[] { "social media", "social" }
    };

    private readonly ITrendingService _trending;
    private readonly ContactOptions _contact;

    public ChatBotService(ITrendingService trending, IOptions<ContactOptions> contact)
    {
        _trending = trending;
        _contact = contact.Value;
    }

    public async Task<ChatResponse> AnswerAsync(string? message, CancellationToken ct = default)
    {
        var raw = (message ?? string.Empty).Trim();

        if (raw.Length == 0)
        {
            return Response(HelpText(), isLive: false);
        }

        if (raw.Length > MaxMessageLength)
        {
            return Response(
                $"That question is a bit long for me. Please keep it under {MaxMessageLength} characters.",
                isLive: false);
        }

        var text = raw.ToLowerInvariant();
        var snapshot = await _trending.GetSnapshotAsync(ct);
        var topics = snapshot.Topics;

        // 1. Greetings, identity and help.
        if (IsGreeting(text) || ContainsAny(text, "what can you do", "help me", "how do you work"))
        {
            return Response(HelpText(), snapshot.IsLive, suggestions: DefaultSuggestions);
        }

        // 2. Site knowledge: API, support, contact, newsletter, privacy, explainers.
        if (ContainsWord(text, "api") || text.Contains("developer api"))
        {
            return Response(
                "TRENDVERSE has a free JSON API with no key and no signup.\n\n" +
                "• GET /api/trending - the full snapshot\n" +
                "• GET /api/trending/top - the top topics\n" +
                "• GET /api/trending/category/{slug} - topics in one category\n" +
                "• GET /api/trending/search - keyword search\n" +
                "• GET /api/categories - all 18 categories\n" +
                "• POST /api/chat - this chat assistant\n\n" +
                "Full documentation: /api",
                snapshot.IsLive,
                suggestions: new[] { "What's trending now?", "How are topics ranked?", "Latest news" });
        }

        if (ContainsAny(text, "upi", "support the site", "support trendverse", "donate", "tip the owner", "payment"))
        {
            var upi = string.IsNullOrWhiteSpace(_contact.UpiId)
                ? "No UPI address is configured right now."
                : $"UPI ID: {_contact.UpiId}";
            return Response(
                "Support is voluntary and goes straight to the owner. Nothing on the site is locked behind it.\n\n" +
                upi + "\n\n" +
                "The /support page has a copy button, a UPI app link and a QR code.",
                snapshot.IsLive,
                suggestions: new[] { "How can I contact the owner?", "What is TRENDVERSE?", "What's trending now?" });
        }

        if (ContainsAny(text, "contact", "e-mail", "email", "phone", "whatsapp", "hire", "owner", "creator", "who made", "who built"))
        {
            var lines = new List<string> { "Here is how to reach the creator of TRENDVERSE:" };
            if (!string.IsNullOrWhiteSpace(_contact.OwnerName))
                lines.Add($"• Name: {_contact.OwnerName}" + (string.IsNullOrWhiteSpace(_contact.Role) ? string.Empty : $" ({_contact.Role})"));
            if (!string.IsNullOrWhiteSpace(_contact.Email))
                lines.Add($"• E-mail: {_contact.Email}");
            if (!string.IsNullOrWhiteSpace(_contact.Phone))
                lines.Add($"• Phone: {_contact.Phone}");
            lines.Add("• Contact page: /contact");
            lines.Add("• Hire page: /hire");

            return Response(string.Join("\n", lines), snapshot.IsLive,
                suggestions: new[] { "What's trending now?", "How are topics ranked?", "Do you have an API?" });
        }

        if (ContainsAny(text, "newsletter", "subscribe", "mailing list"))
        {
            return Response(
                "The weekly briefing collects the week's top trends and sends them once a week. " +
                "No spam, and you can unsubscribe at any time.\n\nSign up at /newsletter.",
                snapshot.IsLive,
                suggestions: new[] { "What's trending now?", "Latest news", "What is TRENDVERSE?" });
        }

        if (ContainsAny(text, "privacy", "cookies", "tracking", "personal data", "my data"))
        {
            return Response(
                "TRENDVERSE stores no database and no cookies for visitors. The visitor counter keeps only a " +
                "truncated anonymous hash, never a raw IP address. No account is needed.\n\nRead more at /privacy.",
                snapshot.IsLive,
                suggestions: new[] { "What is TRENDVERSE?", "Do you have an API?", "What's trending now?" });
        }

        if (ContainsAny(text, "google trends", "how are topics ranked", "how do you rank", "how are trends picked",
                "where do topics come from", "data source", "sample data", "is this live", "how does trendverse work",
                "how does this site work", "how do you pick"))
        {
            return Response(
                "TRENDVERSE reads two public source types: the Google Trends RSS feed for India (which publishes a " +
                "real rank and a coarse search-volume bucket) and 29+ publisher RSS/Atom feeds.\n\n" +
                "• Ranked topics come first, sorted by the rank the source published.\n" +
                "• Other topics are sorted by publication time, newest first.\n" +
                "• A number is shown only when a source actually published it - nothing is estimated.\n" +
                "• If every live source fails, the site uses clearly labelled SAMPLE data.\n\n" +
                "Full explanation: /explainer/how-trendverse-picks-trending-topics",
                snapshot.IsLive,
                suggestions: new[] { "What's trending now?", "Top Technology topics", "Do you have an API?" });
        }

        // 3. Category questions (e.g. "top cricket topics", "AI news", "show me cricket").
        var category = MatchCategory(text);
        if (category is not null)
        {
            var inCategory = topics
                .Where(t => string.Equals(t.CategorySlug, category.Slug, StringComparison.OrdinalIgnoreCase))
                .OrderBy(t => t.Rank ?? int.MaxValue)
                .ThenByDescending(t => t.PublishedAt)
                .ToList();

            var picked = inCategory.Take(TopicLimit).ToList();
            var reply = picked.Count > 0
                ? $"The {inCategory.Count} live {category.Name} topic{(inCategory.Count == 1 ? string.Empty : "s")} in the current snapshot. Here are the top {picked.Count}:"
                : $"There are no {category.Name} topics in the snapshot right now. Try another category, or open /category/{category.Slug}.";

            return Response(
                reply,
                snapshot.IsLive,
                picked.Select(ChatTopicRef.From).ToList(),
                new[]
                {
                    "What's trending now?",
                    "Latest news",
                    "How are topics ranked?"
                });
        }

        // 4. Trending / latest questions without a category.
        if (ContainsAny(text, "trending", "what's hot", "whats hot", "what is hot", "top 10", "top ten", "popular"))
        {
            var top = await _trending.GetTopAsync(TopicLimit, ct);
            var picked = top.Take(TopicLimit).ToList();
            var reply = picked.Count > 0
                ? "Here are the top trending topics right now:"
                : "The trending list is empty at the moment. Please try again in a few minutes.";
            return Response(reply, snapshot.IsLive, picked.Select(ChatTopicRef.From).ToList(),
                new[] { "Top Technology topics", "Latest news", "How are topics ranked?" });
        }

        if (ContainsAny(text, "latest", "news", "newest", "recent"))
        {
            var latest = topics
                .OrderByDescending(t => t.PublishedAt)
                .Take(TopicLimit)
                .ToList();
            var reply = latest.Count > 0
                ? "Here are the latest stories across all sources:"
                : "There are no stories in the snapshot at the moment.";
            return Response(reply, snapshot.IsLive, latest.Select(ChatTopicRef.From).ToList(),
                new[] { "What's trending now?", "Top Cricket topics", "How are topics ranked?" });
        }

        // 5. Keyword search over the snapshot.
        var terms = Tokenize(text);
        if (terms.Count > 0)
        {
            var scored = new List<(TrendingTopic Topic, int Score)>();
            foreach (var topic in topics)
            {
                var score = 0;
                var title = topic.Title.ToLowerInvariant();
                var description = (topic.Description ?? string.Empty).ToLowerInvariant();
                var source = topic.Source.ToLowerInvariant();
                var categoryText = topic.Category.ToLowerInvariant();

                foreach (var term in terms)
                {
                    if (ContainsTerm(title, term)) score += 3;
                    if (categoryText.Contains(term, StringComparison.Ordinal)) score += 2;
                    if (source.Contains(term, StringComparison.Ordinal)) score += 1;
                    if (ContainsTerm(description, term)) score += 1;
                }

                if (score > 0) scored.Add((topic, score));
            }

            if (scored.Count > 0)
            {
                var picked = scored
                    .OrderByDescending(x => x.Score)
                    .ThenByDescending(x => x.Topic.PublishedAt)
                    .Take(TopicLimit)
                    .Select(x => x.Topic)
                    .ToList();

                return Response(
                    $"Here is what I found for \"{raw}\":",
                    snapshot.IsLive,
                    picked.Select(ChatTopicRef.From).ToList(),
                    new[] { "What's trending now?", "Latest news", "How are topics ranked?" });
            }
        }

        // 6. Honest fallback.
        return Response(
            "I could not find a matching topic or answer for that.\n\n" +
            "I am a local assistant that answers from live TRENDVERSE data: trending topics, the 18 categories, " +
            "the explainer library and site information. I do not call an external AI model, so I cannot answer " +
            "general questions outside this site.\n\n" +
            "Try asking about a category (for example \"cricket\"), a keyword (for example \"ISRO\"), or open /trending.",
            snapshot.IsLive,
            suggestions: DefaultSuggestions);
    }

    private static bool IsGreeting(string text) =>
        ContainsAny(text, "hello", "hi ", "hey", "namaste", "good morning", "good evening", "who are you", "what are you")
        || text == "hi" || text == "hey";

    private static bool ContainsAny(string text, params string[] phrases) =>
        phrases.Any(p => text.Contains(p, StringComparison.Ordinal));

    private static bool ContainsWord(string text, string word)
    {
        var index = text.IndexOf(word, StringComparison.Ordinal);
        while (index >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var after = index + word.Length;
            var afterOk = after >= text.Length || !char.IsLetterOrDigit(text[after]);
            if (beforeOk && afterOk) return true;
            index = text.IndexOf(word, index + 1, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool ContainsTerm(string haystack, string term) =>
        term.Length < 3 ? ContainsWord(haystack, term) : haystack.Contains(term, StringComparison.Ordinal);

    private static CategoryInfo? MatchCategory(string text)
    {
        foreach (var category in CategoryCatalog.All)
        {
            var aliases = new List<string> { category.Name.ToLowerInvariant(), category.Slug.Replace('-', ' ') };
            if (CategoryAliases.TryGetValue(category.Slug, out var extra))
            {
                aliases.AddRange(extra);
            }

            // Match on whole words / phrases so "ai" does not match "email" and "auto" does not match "automatic".
            if (aliases.Any(alias => ContainsPhrase(text, alias)))
            {
                return category;
            }
        }

        return null;
    }

    private static bool ContainsPhrase(string text, string phrase)
    {
        var index = text.IndexOf(phrase, StringComparison.Ordinal);
        while (index >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var after = index + phrase.Length;
            var afterOk = after >= text.Length || !char.IsLetterOrDigit(text[after]);
            if (beforeOk && afterOk) return true;
            index = text.IndexOf(phrase, index + 1, StringComparison.Ordinal);
        }

        return false;
    }

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        foreach (var ch in text)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
            }
            else if (current.Length > 0)
            {
                AddToken(tokens, current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0) AddToken(tokens, current.ToString());
        return tokens;
    }

    private static void AddToken(List<string> tokens, string token)
    {
        if (token.Length >= 2 && !StopWords.Contains(token) && !tokens.Contains(token, StringComparer.OrdinalIgnoreCase))
        {
            tokens.Add(token);
        }
    }

    private static string HelpText() =>
        "Hi, I am TRENDVERSE AI - the site's built-in trends assistant.\n\n" +
        "I can help you with:\n" +
        "• What is trending right now or the latest stories\n" +
        "• Any of the 18 categories (cricket, artificial intelligence, Bollywood, ...)\n" +
        "• A keyword search over live topics\n" +
        "• How topics are picked and ranked\n" +
        "• Site details such as the API, newsletter, support and contact\n\n" +
        "I answer from live TRENDVERSE data only, with no external AI service.";

    private ChatResponse Response(
        string reply,
        bool isLive,
        IEnumerable<ChatTopicRef>? topics = null,
        IEnumerable<string>? suggestions = null) => new()
    {
        Reply = reply,
        Topics = topics?.ToList() ?? new List<ChatTopicRef>(),
        Suggestions = suggestions?.ToList() ?? new List<string>(),
        IsLive = isLive,
        GeneratedAt = DateTimeOffset.UtcNow
    };
}
