namespace Trendverse.Web.Services.Content;

/// <summary>
/// Original editorial copy for every category page.
/// <para>
/// Category landing pages are the bulk of the indexable surface of the site, and a page with
/// nothing but a heading and a list of headlines is exactly what search engines classify as
/// "Crawled - currently not indexed". Each intro below explains, in plain words, what the
/// category covers, where the topics come from and how often the page changes.
/// </para>
/// <para>
/// The copy is deliberately honest: it describes the real pipeline (Google Trends RSS plus
/// publisher RSS feeds, refreshed every few minutes) and never claims a search volume, a rank
/// or a traffic number that the upstream source did not publish.
/// </para>
/// </summary>
public static class CategoryContent
{
    /// <summary>
    /// Shared paragraph used on every category page. It explains the picking rules once, in
    /// the same words, so readers learn what the badges on the cards mean.
    /// </summary>
    public const string HowTopicsArePicked =
        "Topics are collected from the public Google Trends feed for India and from publisher RSS " +
        "feeds, then classified into categories by the words in each headline. A rank or a " +
        "search-volume badge is only shown when the source itself published that number, so " +
        "every figure on this page can be traced back to its origin. The list is rebuilt every " +
        "few minutes and the timestamp under the heading shows when the current snapshot was made.";

    private static readonly Dictionary<string, string> Intros = new(StringComparer.OrdinalIgnoreCase)
    {
        ["artificial-intelligence"] =
            "Artificial intelligence is the fastest-moving category on TRENDVERSE, and the one where " +
            "headlines travel fastest too. A model release, a chip announcement or a new agent " +
            "framework can be trending across every publisher before breakfast, so this page is " +
            "refreshed more often than almost any other. Expect to see model launches, funding " +
            "rounds, benchmark results, regulation and the developer tooling around them. Each " +
            "entry links straight back to the publication that broke the story, so you can judge the " +
            "claim yourself instead of taking a summary on faith. When the Google Trends feed does " +
            "publish a rank or a search-volume bucket for an AI term, that number is shown as a badge " +
            "so you can see how the term compares with the rest of the chart - and when no such " +
            "number exists, nothing is displayed in its place.",

        ["technology"] =
            "Technology is where products launch, platforms change and the tools people actually use " +
            "every day get rewritten. This page collects launch news, platform announcements, " +
            "hardware and semiconductor moves, developer tooling and the smaller engineering " +
            "changes that quietly alter how software gets built. Topics arrive through publisher RSS " +
            "feeds and the Google Trends feed for India, and they are ordered by the position the " +
            "source published them in, with the most recent story first inside each rank. Because " +
            "the category spans everything from chips to browsers, expect the mix to change hour to " +
            "hour - a phone launch in the morning can be replaced by a developer platform story by " +
            "the afternoon. Each card links back to the original publisher, and no traffic estimate " +
            "is shown unless the source published one.",

        ["india-news"] =
            "India news moves faster than any category on the site. State elections, board results, " +
            "weather warnings, policy announcements and viral stories all surface here, and most of " +
            "them matter to someone within a few hundred kilometres. Topics are pulled from national " +
            "and regional publisher feeds plus the Google Trends feed for India, then classified by " +
            "the place and institution named in the headline. The page is rebuilt every few minutes, " +
            "so the timestamp under the heading is the honest answer to \"how fresh is this?\" - the " +
            "source publication time is shown on every card as well, so you can see which stories are " +
            "minutes old and which are from earlier in the day. Nothing is summarised or rewritten: " +
            "every headline points at the publisher that wrote it.",

        ["world-news"] =
            "World news on TRENDVERSE covers the stories that cross borders - diplomacy, conflicts, " +
            "elections, climate and the economic decisions that ripple outwards. The feed is built " +
            "from international publisher RSS plus GDELT wire stories that mention the same terms " +
            "that are trending in India, so a story that matters to the world but is not yet popular " +
            "here can still surface early. Ordering follows the source's own ranking first and the " +
            "story's timestamp second, which means the list reflects what publishers and readers " +
            "are treating as important rather than a local opinion. Every card links out to the " +
            "original report. Where a source publishes a rank or a search-volume figure it appears " +
            "as a badge; where it does not, the card simply carries the headline and the time.",

        ["business-finance"] =
            "Business and finance is the category for people whose money is affected by the news: " +
            "markets, earnings, IPOs, interest rates, currency moves and the policy decisions that " +
            "change prices. Topics come from market and business publisher feeds and from the " +
            "trends feed, classified by terms such as shares, rupee, inflation, GDP or tariff. The " +
            "card badges are strict here: a market figure appears only when the publisher printed " +
            "it, and a trend badge appears only when the trends source published a real bucket or " +
            "rank. That makes this page useful as a quick index of what the market is reacting to, " +
            "without turning an RSS headline into a trading recommendation. Every item links back to " +
            "the publisher, and the page refreshes every few minutes.",

        ["entertainment"] =
            "Entertainment gathers the stories the world is actually watching - streaming releases, " +
            "box office numbers, festival line-ups, celebrity news and the shows that take over " +
            "conversation for a week. This category sits on top of the more specific film and " +
            "music categories, so anything that is mainly about a Hindi film or a Hollywood " +
            "release is filed there instead, and appears here only when it is genuinely about the " +
            "wider entertainment world. Topics are collected from publisher RSS feeds and the " +
            "Google Trends feed, and are ordered by the source ranking first and recency second. " +
            "Every card carries the original headline and links to the publisher, and no audience " +
            "or viewership number is shown unless it was published by the source.",

        ["bollywood"] =
            "Bollywood coverage concentrates on Hindi cinema - release dates, box office collections, " +
            "reviews, casting news and the fan conversations around a release. The category is fed by " +
            "entertainment publisher RSS feeds and the Google Trends feed for India, and headlines " +
            "are classified here when they name a film, a studio or an industry figure. Box office " +
            "figures appear as badges only where the publisher printed them, which matters in this " +
            "category more than most: weekend collection numbers are quoted, corrected and revised " +
            "constantly, and the source link is the safest way to read the current number. The page " +
            "refreshes every few minutes, so a release-day headline usually appears within minutes " +
            "of the publishers carrying it.",

        ["hollywood"] =
            "Hollywood on TRENDVERSE tracks the global studio machine: box office weekends, awards " +
            "seasons, streaming launches, casting and the business decisions behind them. Stories " +
            "reach this page through entertainment and technology feeds as well as the trends feed, " +
            "and are filed here when the headline is about the international film and television " +
            "industry rather than a specific Hindi release. Ordering follows the source ranking " +
            "first, then the story's publication time, so the newest and the most important both " +
            "surface. Figures such as opening-weekend totals appear only when a publisher actually " +
            "printed them, and every headline links back to the original story.",

        ["sports"] =
            "Sports collects everything outside the specialist categories - football, tennis, the " +
            "Olympics, Formula 1, the NBA and the wider business of sport. Fixtures, results, " +
            "transfers, injuries and analysis all appear here, classified by the sport named in " +
            "the headline. Cricket has its own page because in India it generates enough volume to " +
            "deserve one, and everything else stays here. Topics come from publisher RSS feeds and " +
            "the Google Trends feed, and are ordered by the position the source ranked them in. " +
            "Scores and standings are shown only when the publisher published them in the feed - " +
            "TRENDVERSE never computes a score of its own - and every card links back to the " +
            "original report.",

        ["cricket"] =
            "Cricket is the highest-volume category for an Indian audience and the one that changes " +
            "hourly rather than daily. Series results, playing XIs, injuries, auction news, " +
            "controversies and the flood of reactions after every match are collected from cricket " +
            "publisher feeds and the Google Trends feed for India, and classified here by terms such " +
            "as wicket, innings, IPL, Test or the names of active players. The page refreshes every " +
            "few minutes, so a breaking story about a live match appears long before the evening " +
            "recap. Rank and search-volume badges appear only when the trends source published " +
            "them for that term, and every headline links to the publisher that wrote it.",

        ["gaming"] =
            "Gaming covers releases, patches, esports, console and PC hardware, and the culture that " +
            "grows around them. Publisher game feeds and the Google Trends feed are the source, and " +
            "headlines are filed here when they are about a game, a platform or the business of " +
            "play. Because the games industry has its own calendar - awards, showcases, seasonal " +
            "events - the mix on this page shifts on a weekly rhythm rather than only on news days. " +
            "Sales figures, player counts and review scores are shown only where a publisher printed " +
            "them in the feed, and the site does not compute its own. Every card links straight to " +
            "the original article so you can read the context the headline dropped.",

        ["education"] =
            "Education gathers exam results, admission and recruitment news, policy changes, " +
            "scholarships and the everyday business of studying in India. Results days produce a " +
            "sharp spike in interest, and the topics here are classified by the board, the exam or " +
            "the institution named in the headline - CBSE, NEET, JEE, UPSC, IBPS and university " +
            "admissions all appear. Publisher education feeds and the Google Trends feed provide " +
            "the topics; ordering follows the source ranking first and the publication time second, " +
            "so a scorecard published this morning sits above a policy story from last week. Cut-off " +
            "and result figures appear only when the source published them.",

        ["science"] =
            "Science covers the discoveries, missions and research that sit outside daily news - " +
            "space launches, telescopes, climate science, medicine and the physics that rarely makes " +
            "the front page. Topics come from research and science publisher feeds and from the " +
            "trends feed, and are classified here by terms such as NASA, ISRO, satellite, discovery " +
            "or research. Results pages and mission updates can move quickly, so this list is " +
            "refreshed on the same few-minute cycle as the rest of the site, and the publication " +
            "timestamp is always visible. Scientific claims are linked to the publisher that made " +
            "them; TRENDVERSE does not verify or restate them.",

        ["health-lifestyle"] =
            "Health and lifestyle collects the practical side of the news - public health guidance, " +
            "nutrition, fitness, sleep, mental health and wellness trends. Publisher health feeds " +
            "and the Google Trends feed provide the topics, classified by terms such as diet, " +
            "fitness, hospital or doctor. This category is read more carefully than most, so the " +
            "site keeps one rule: nothing here is medical advice. Each headline links to the " +
            "publisher, and study figures are shown only when the source printed them. The page is " +
            "rebuilt every few minutes and the timestamp under the heading shows the snapshot time.",

        ["automobile"] =
            "Automobile covers new launches, electric vehicles, price changes, safety recalls and the " +
            "shifts in how people move. Publisher auto feeds and the Google Trends feed supply the " +
            "topics, classified by terms such as SUV, sedan, EV or a manufacturer name. This " +
            "category is unusually useful in India right now, because a price announcement or a " +
            "new model changes what a buyer should look at the same week. Price and specification " +
            "figures appear only when a publisher printed them - they are never estimated here - " +
            "and every card links to the original launch report so the full spec sheet is one click " +
            "away.",

        ["startups"] =
            "Startups follows funding rounds, product launches, founders and the companies trying to " +
            "change how something works. Topics come from startup and business publisher feeds plus " +
            "the trends feed, classified by terms such as funding, seed round, Series A, valuation " +
            "or venture capital. Round size and valuation are shown only when the announcement " +
            "actually published them, because both numbers are routinely rounded in the first report " +
            "and corrected later - the source link is the fastest way to the corrected figure. The " +
            "list refreshes every few minutes and is ordered by the source ranking first, then by " +
            "how recently the story ran.",

        ["government-jobs"] =
            "Government and jobs collects recruitment notices, results, exam calendars, public " +
            "policy and the announcements that matter to people looking for work in the public " +
            "sector. Topics arrive from job and general-news publisher feeds and from the trends " +
            "feed, classified by terms such as vacancy, recruitment, railway, SSC, bank exam or " +
            "ministry. This category has one of the sharpest peaks on the whole site, so it is " +
            "refreshed every few minutes and the top of the list usually changes on announcement " +
            "days. Dates and vacancies are shown only where the notification itself was published; " +
            "every card links back to the official notice or the report carrying it.",

        ["social-media"] =
            "Social media covers the platforms themselves - policy changes, new features, outages - " +
            "and the people and conversations moving across them: creators, viral posts, platform " +
            "announcements and the wider economics of attention. Publisher feeds and the Google " +
            "trends feed supply the topics, classified by terms such as Instagram, WhatsApp, TikTok, " +
            "YouTube or influencer. These stories travel fast and decay fast, so the publication " +
            "timestamp matters more here than anywhere else on the site, and it is shown on every " +
            "card. Platform view and follower counts appear only when a publisher printed them; " +
            "TRENDVERSE does not estimate them and every headline links to its origin."
    };

    /// <summary>
    /// Returns the editorial intro for a category slug, or <c>null</c> when the category is
    /// unknown. The lookup is case-insensitive so a slug arriving from a URL still matches.
    /// </summary>
    public static string? IntroFor(string? slug) =>
        !string.IsNullOrWhiteSpace(slug) && Intros.TryGetValue(slug.Trim(), out var intro)
            ? intro
            : null;

    /// <summary>All category slugs that currently have an intro.</summary>
    public static IReadOnlyCollection<string> CoveredSlugs => Intros.Keys;
}
