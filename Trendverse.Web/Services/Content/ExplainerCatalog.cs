using Trendverse.Web.Models;

namespace Trendverse.Web.Services.Content;

/// <summary>
/// The evergreen explainer library.
/// <para>
/// Trending lists are perishable: the page you land on today is different tomorrow, and
/// search engines treat a page that changes every few minutes as a weak candidate for a
/// durable ranking. Explainers are the opposite - stable URLs, stable answers - and they
/// keep earning traffic on the days when nothing is trending.
/// </para>
/// <para>
/// Every article is written to be genuinely useful and completely honest. None of them
/// invent a search volume or claim a number the site cannot trace to a source.
/// </para>
/// </summary>
public static class ExplainerCatalog
{
    private static readonly DateTimeOffset Reviewed = new(2026, 11, 20, 0, 0, 0, TimeSpan.Zero);

    /// <summary>All explainer articles, newest editorial review first.</summary>
    public static readonly IReadOnlyList<Explainer> All = new List<Explainer>
    {
        new()
        {
            Slug = "how-trendverse-picks-trending-topics",
            Title = "How TRENDVERSE picks and ranks trending topics",
            Summary = "The exact rules behind every card on this site: which sources are read, how topics are classified, and when a number is allowed to appear.",
            MetaDescription = "A transparent look at how TRENDVERSE collects trending topics from Google Trends and publisher RSS feeds, classifies them into 18 categories and ranks them - without inventing any numbers.",
            Topic = "Methodology",
            ReadingMinutes = 4,
            Updated = Reviewed,
            RelatedCategorySlug = "technology",
            Sections = new[]
            {
                new ExplainerSection
                {
                    Heading = "Where the topics come from",
                    Paragraphs = new[]
                    {
                        "TRENDVERSE reads two kinds of public sources. The first is the Google Trends RSS feed for India, which publishes a ranked list of the terms people are searching for most right now, often with a coarse search-volume bucket attached. The second is a catalogue of publisher RSS feeds - news, business, sports, technology and regional outlets - where each entry is a single story with a headline, a summary, a source name and a publication timestamp.",
                        "Nothing else is used. There is no paid API, no database and no third-party trend vendor behind this site. That matters for two reasons: it keeps the site free to run, and it means every headline you see can be traced back to the publisher that wrote it."
                    }
                },
                new ExplainerSection
                {
                    Heading = "How topics are de-duplicated",
                    Paragraphs = new[]
                    {
                        "The same story usually appears in several feeds at once, so the raw list is cleaned before it is shown. Titles are normalised to lower case with punctuation and stop words removed, and near-identical titles are collapsed into a single card that keeps the earliest publisher timestamp and the most complete summary. The remaining cards are the ones you see.",
                        "De-duplication is deliberately conservative. When in doubt the site keeps both stories, because dropping a real story is a worse failure than showing two similar cards."
                    }
                },
                new ExplainerSection
                {
                    Heading = "How a topic gets its category",
                    Paragraphs = new[]
                {
                    "Each headline is matched against a keyword map of eighteen categories - Cricket, Bollywood, Artificial Intelligence, Business and Finance, Government and Jobs and so on. The map is ordered from the most specific category to the most general one, so a headline that mentions both a player and a festival is filed under the narrower category rather than the broader one.",
                    "When no rule matches, the topic inherits the category of the feed it came from. If that is not available either, it lands in World News. The category is therefore an editorial classification, not a publisher-supplied tag, and it can occasionally be arguable."
                }
                },
                new ExplainerSection
                {
                    Heading = "The order of the list",
                    Paragraphs = new[]
                    {
                        "Ordering is a two-step rule. Topics that carry a genuine rank from the trends source are placed first and sorted by that rank, so number one on the page is number one in the source. Everything else follows, sorted by the publication timestamp of the story, newest first.",
                        "That is why the top of the page can be stable for hours while the middle changes constantly: the ranked block only changes when the trends feed publishes a new ranking, and the rest changes with every new story."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Which numbers are allowed to appear",
                    Paragraphs = new[]
                    {
                        "Only three kinds of figure are ever shown: the rank published by the trends source, the search-volume bucket published by that same source, and figures that a publisher printed inside its own story - a box office collection, an exam cut-off, a funding round.",
                        "No number is estimated, smoothed or extrapolated. If a topic has no published rank, the card simply has no rank badge. If a story contains no figures, no figure is inferred from the headline. This is the single rule that makes the rest of the site's claims checkable, and it is the reason the data on TRENDVERSE can be cited."
                    }
                },
                new ExplainerSection
                {
                    Heading = "How fresh the page is",
                    Paragraphs = new[]
                    {
                        "A background worker rebuilds the snapshot every few minutes and the result is cached in memory, so a page load never waits on a slow upstream feed. The timestamp under each heading is the moment the snapshot was built, and the timestamp on each card is the moment the publisher published that story.",
                        "If every live source fails at once, the site falls back to a bundled offline dataset and labels every card with a Sample badge. It never silently presents old data as new."
                    }
                }
            },
            KeyTakeaways = new[]
            {
                "Two public source types are read: Google Trends RSS for India and publisher RSS feeds.",
                "Titles are normalised and de-duplicated before anything is shown.",
                "Ranked topics come first, everything else is sorted by publication time.",
                "A number only appears when a source actually published it.",
                "Failing live sources fall back to a clearly labelled sample dataset."
            }
        },

        new()
        {
            Slug = "how-google-trends-ranks-searches",
            Title = "How Google Trends ranks searches (and what its numbers mean)",
            Summary = "What a search-volume bucket really says, why a rank of one is not a measure of volume, and how TRENDVERSE uses - and does not use - the Trends feed.",
            MetaDescription = "An explanation of how Google Trends ranks searches, what the search-volume buckets mean, and why TRENDVERSE shows the published rank without pretending to know the exact search count.",
            Topic = "Data explained",
            ReadingMinutes = 4,
            Updated = Reviewed,
            RelatedCategorySlug = "technology",
            Sections = new[]
            {
                new ExplainerSection
                {
                    Heading = "What the Trends feed actually returns",
                    Paragraphs = new[]
                    {
                        "The public Trends feed publishes a list of rising terms for a region and a period. Each entry carries the term, its position in the list, a traffic bucket and the two related queries that led to it. The list is a ranking of interest, not a count of searches.",
                        "The traffic bucket is the part most often misunderstood. It is a band - roughly \"more than 100K\", \"50K+\", \"10K+\" and so on - not a measured number. Google publishes it that way on purpose, so the exact volume of a term is never exposed."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Why rank one is not the biggest search",
                    Paragraphs = new[]
                    {
                        "The ranking reflects how fast a term is rising relative to the other terms in the same list, weighted by how much search interest the region has for that topic overall. A small but sharply accelerating term can sit above a very large but flat one.",
                        "This is why TRENDVERSE never turns a rank into a volume claim. Position one on the Trends list means \"rising fastest right now\", not \"searched the most times\". The badge on the card reads Source rank for exactly this reason."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Relative numbers are still useful",
                    Paragraphs = new[]
                    {
                        "Although the absolute numbers are withheld, the relative ordering is stable enough to be worth publishing. If a term sits at rank three in a feed that also contains four other terms from the same publishers, that is a real, citable signal about what the audience is searching for this hour.",
                        "TRENDVERSE keeps that signal and labels it accurately. It also mixes publisher feeds into the same list, so the final page shows both what people are searching for and what publishers are writing about - two different signals that usually agree and occasionally reveal something interesting when they do not."
                    }
                },
                new ExplainerSection
                {
                    Heading = "What the site does not claim",
                    Paragraphs = new[]
                    {
                        "It does not claim an exact monthly search count, it does not project a number from a bucket, and it does not compare buckets across different feeds as if they were the same scale. Where a publisher prints a figure inside a story - a collection total, a subscriber count - that figure is shown as the publisher's own, with the link attached."
                    }
                }
            },
            KeyTakeaways = new[]
            {
                "The Trends feed publishes a ranking of rising terms, not a search count.",
                "Traffic buckets are bands, so an exact volume is never available.",
                "Rank one means rising fastest, not searched most.",
                "Relative order is a real signal; TRENDVERSE publishes it with that label."
            }
        },

        new()
        {
            Slug = "what-is-upi-and-how-upi-payments-work",
            Title = "What is UPI and how do UPI payments work?",
            Summary = "A plain-English guide to UPI - the rails behind most Indian payments - how a UPI ID works, what happens when you tap a QR code, and why it matters for supporting small sites.",
            MetaDescription = "What is UPI, how does a UPI ID work, what happens when you scan a QR code, and how UPI payments reach a small website owner within seconds.",
            Topic = "Payments",
            ReadingMinutes = 5,
            Updated = Reviewed,
            RelatedCategorySlug = "business-finance",
            Sections = new[]
            {
                new ExplainerSection
                {
                    Heading = "UPI in one paragraph",
                    Paragraphs = new[]
                    {
                        "UPI - the Unified Payments Interface - is the payment system that lets two bank accounts exchange money through a phone number-like identifier, a bank app or a payment app, without card numbers, without IFSC codes and usually without typing anything. It was built in India by the National Payments Corporation of India and now handles an enormous share of everyday retail payments in the country.",
                        "What makes UPI unusual is not the money movement - that has always been instant between banks - but the interface. It is a plain string that identifies a bank account, plus a set of open APIs that any app can call."
                    }
                },
                new ExplainerSection
                {
                    Heading = "What a UPI ID is",
                    Paragraphs = new[]
                    {
                        "A UPI ID looks like a handle: a name, an at-sign and a bank suffix, for example prabhanshu1432@naviaxis. The part before the at-sign is chosen by the account holder and the part after it identifies the bank or the payment provider that handles the request. The handle is not a secret and not a card number - it is an address, closer to an e-mail address than to a credit card.",
                        "Because it is an address and not a credential, a UPI ID is safe to publish. That is the whole reason a site like this can accept a tip without asking anyone to type anything into a hosted payment page."
                    }
                },
                new ExplainerSection
                {
                    Heading = "What happens when you scan a QR code",
                    Paragraphs = new[]
                    {
                        "A UPI QR code encodes a deep link - a upi:// URL - that carries the payee handle, the payee name, the currency and an optional note. Scanning it with a camera, or tapping the link, hands that instruction to the payment app installed on the phone.",
                        "The app shows you the payee name and the amount you typed, you approve it with your UPI PIN, and the money moves. The payment instruction is settled by the banks, not by the app and not by the merchant. The app is only the interface.",
                        "The part people get wrong is that the payee name is the check. If a QR code says the payee name is TRENDVERSE and the app shows a different name, do not pay - you are probably on a spoofed page."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Why it matters for small websites",
                    Paragraphs = new[]
                    {
                        "For a small independent site, UPI removes every intermediary. There is no payment gateway taking a percentage, no merchant account to apply for, no settlement delay and no minimum balance. The money arrives in the account within seconds, and the site owner receives exactly what the reader chose to send.",
                        "That makes it possible for a site with a few hundred visitors a day to be funded by its readers at all - which is why TRENDVERSE asks for tips rather than putting a paywall in front of a free page."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Practical things to know",
                    Paragraphs = new[]
                    {
                        "A UPI transfer needs the UPI PIN set on the bank app and, for most banks, one of the transaction limits applies. Notes and QR codes are free. A transfer to a wrong or invalid handle fails and the money never leaves the account.",
                        "UPI is also not anonymous in the way cash is: the payer's bank sees the transaction and the receiving handle. That is why a site should treat a supporter's address as private and ask before publishing any name."
                    }
                }
            },
            KeyTakeaways = new[]
            {
                "UPI is an open interface for instant bank-to-bank transfers in India.",
                "A UPI ID is an address, not a credential - safe to publish.",
                "A QR code simply carries the payee details to your payment app.",
                "Always check the payee name shown in the app before approving.",
                "Tips are voluntary gifts; nothing is unlocked and no receipt is issued."
            }
        },

        new()
        {
            Slug = "how-to-read-a-trending-topic",
            Title = "How to read a trending topic (without being fooled by the numbers)",
            Summary = "What a rank badge means, what a traffic bucket does and does not promise, and the three questions to ask before you trust any trending list.",
            MetaDescription = "How to read a trending topic page: what the rank and traffic badges mean, why trending lists are a signal and not a fact, and how to check the source yourself.",
            Topic = "Guides",
            ReadingMinutes = 3,
            Updated = Reviewed,
            RelatedCategorySlug = "india-news",
            Sections = new[]
            {
                new ExplainerSection
                {
                    Heading = "A trending list is a signal, not a fact",
                    Paragraphs = new[]
                    {
                        "A topic is trending because many people searched or read about it in a short window. That makes it a good guide to what is worth a look, and a poor guide to what is true. The same list that points you at a record-breaking launch also points you at a rumour that was published by mistake.",
                        "The habit worth building is simple: read the headline, then follow the link. Every card on TRENDVERSE links to the publisher that wrote the story, so the verification step is one click and never more."
                    }
                },
                new ExplainerSection
                {
                    Heading = "The three badges",
                    Paragraphs = new[]
                    {
                        "A card can carry three pieces of information. The Source rank badge appears only when the trends feed published a position for that term. The search-volume badge appears only when the feed published a traffic band for it. The category badge tells you which of the eighteen categories the headline was classified into.",
                        "If a card has no rank badge, it means no rank was published for that term - not that the topic is unpopular. Many cards never have one, and the site leaves the badge off rather than inventing a position."
                    }
                },
                new ExplainerSection
                {
                    Heading = "Freshness beats position",
                    Paragraphs = new[]
                    {
                        "Position on this site is decided by the source ranking first, then by publication time. In practice that means the ranked block at the top is stable and the rest of the page is a live tape of the last few minutes. If you want what is happening right now, read the newest timestamps. If you want what the audience cares about most, read the top block.",
                        "Both views are useful, and mixing them up is the most common way people misread a trending page."
                    }
                },
                new ExplainerSection
                {
                    Heading = "What the site will not do",
                    Paragraphs = new[]
                    {
                        "It will not estimate a search count, will not project a number from a band, and will not present an old snapshot as a live one. When the live feeds are down, every card is labelled as sample data instead of pretending to be current.",
                        "That restraint is deliberate. A trending site that invents its numbers is easy to copy, and impossible to cite."
                    }
                }
            },
            KeyTakeaways = new[]
            {
                "Trending lists point at what to look at, not at what is true.",
                "A missing badge means no number was published - not a low number.",
                "The ranked block is stable; the rest of the page is a live tape.",
                "Follow the source link: verification is one click away."
            }
        }
    };

    /// <summary>Finds an explainer by slug (case-insensitive).</summary>
    public static Explainer? Find(string? slug) =>
        string.IsNullOrWhiteSpace(slug)
            ? null
            : All.FirstOrDefault(e => string.Equals(e.Slug, slug.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Number of articles in the library.</summary>
    public static int Count => All.Count;
}
