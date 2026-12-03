using System.Text.RegularExpressions;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Detects automated clients so the visitor counter only counts people.
/// <para>
/// The counter records a visit for every rendered HTML page, so a search crawler, a
/// link-preview fetcher or a monitoring probe would otherwise be reported as a real
/// visitor. Matching happens on well-known, unambiguous product tokens; a plain
/// browser user agent never contains any of them.
/// </para>
/// </summary>
public static partial class BotUserAgent
{
    /// <summary>
    /// Product tokens that only ever appear in automated clients. They are matched as
    /// substrings of the lower-cased user agent, so casing does not matter. Every token
    /// is specific enough that a real browser never sends it.
    /// </summary>
    private static readonly string[] CrawlerTokens =
    {
        // Search engines and crawlers.
        "googlebot", "googleother", "google-inspectiontool", "googleimageproxy",
        "google-appscript", "bingbot", "bingpreview", "yandexbot", "yandeximages",
        "duckduckbot", "baiduspider", "sogou spider", "exabot", "applebot",
        "seznambot", "petalbot", "archive.org_bot", "ia_archiver", "gsa-crawler",
        "ichiro", "qwantify", "mojeekbot", "gigabot", "teoma",

        // Social and link-preview fetchers.
        "facebookexternalhit", "facebookbot", "mediapartners", "twitterbot",
        "linkedinbot", "embedly", "quora link preview", "skypeuripreview",
        "nuzzel", "outbrain", "vkshare", "w3c_validator", "tumblr", "slackbot",

        // SEO, marketing and monitoring bots.
        "ahrefsbot", "ahrefssiteaudit", "semrushbot", "mj12bot", "dotbot",
        "dataprovider", "sitebulb", "screaming frog", "uptimerobot", "pingdom",
        "statuscake", "betteruptime", "site24x7", "newrelicpinger", "datadog",
        "lighthouse", "pagespeed", "gtmetrix", "chrome-lighthouse", "phantomjs",
        "headlesschrome", "puppeteer", "playwright", "selenium", "webdriver",

        // HTTP clients and scripts - never a human reading the page.
        "curl/", "wget", "python-requests", "python-urllib", "python-httpx",
        "go-http-client", "apache-httpclient", "okhttp", "libwww-perl",
        "node-fetch", "axios/", "postmanruntime", "insomnia", "zgrab",
        "masscan", "nmap", "nikto", "sqlmap", "feedfetcher", "feedburner",
        "feedly", "newsblur",

        // AI crawlers and assistants.
        "gptbot", "chatgpt-user", "claudebot", "anthropic-ai", "perplexitybot",
        "ccbot", "amazonbot", "meta-externalagent", "bytespider", "cohere-ai",
        "youbot", "omgili", "omgilibot"
    };

    /// <summary>
    /// Apps that publish a link-preview crawler under their own name. The same name is
    /// also used by the app's own in-app browser, so these tokens are only treated as a
    /// bot when the user agent does not report a real browser engine.
    /// </summary>
    private static readonly string[] AppTokens =
    {
        "telegram", "whatsapp", "discord", "snapchat", "instagram", "messenger"
    };

    /// <summary>
    /// Matches a user agent that ends in a generic bot name, such as "SomeBot/1.0",
    /// without matching real words that merely contain "bot" (for example "Cubot").
    /// </summary>
    [GeneratedRegex(@"\bbot\b|bot/", RegexOptions.IgnoreCase)]
    private static partial Regex GenericBotPattern();

    /// <summary>
    /// Matches the rendering engines a real browser reports. The Telegram app on
    /// Android, for instance, appends a bot-like vendor name to an otherwise normal
    /// browser user agent, so the presence of a real engine means the request was
    /// rendered by a person even though the name looks automated.
    /// </summary>
    [GeneratedRegex(@"applewebkit|chrome/|safari/|gecko/|firefox/", RegexOptions.IgnoreCase)]
    private static partial Regex BrowserEnginePattern();

    /// <summary>
    /// Returns <c>true</c> when the user agent belongs to an automated client.
    /// <para>
    /// An empty or missing user agent is not treated as a bot: the request may come
    /// from a privacy-minded client that strips the header, and excluding it would
    /// silently drop a real visit.
    /// </para>
    /// </summary>
    public static bool IsBot(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return false;

        var agent = userAgent.ToLowerInvariant();

        foreach (var token in CrawlerTokens)
        {
            if (agent.Contains(token, StringComparison.Ordinal))
                return true;
        }

        var hasBrowserEngine = BrowserEnginePattern().IsMatch(agent);

        foreach (var token in AppTokens)
        {
            if (!agent.Contains(token, StringComparison.Ordinal))
                continue;

            // The app's in-app browser reports a real engine, the preview crawler does not.
            return !hasBrowserEngine;
        }

        return GenericBotPattern().IsMatch(agent);
    }
}
