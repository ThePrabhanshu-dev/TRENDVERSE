using System.Text.Json;
using System.Text.Json.Serialization;

namespace Trendverse.Web.Services.Seo;

/// <summary>
/// Builds schema.org JSON-LD payloads (WebSite, Organization, BreadcrumbList, ItemList, NewsArticle).
/// Serialisation uses <see cref="JsonSerializer"/> with the default HTML escaping encoder, so
/// untrusted titles/URLs can never break out of the script block.
/// </summary>
/// <remarks>
/// The payloads are built from dictionaries rather than anonymous types on purpose: C# identifiers such
/// as <c>@context</c> or <c>@type</c> lose the leading "@" when compiled, so anonymous types would emit
/// <c>"context"</c>/<c>"type"</c> and break schema.org validation. Dictionaries keep the exact JSON-LD
/// keys the specification requires.
/// </remarks>
public static class StructuredDataBuilder
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Default
    };

    /// <summary>WebSite + SearchAction, emitted on every page so the site can qualify for a sitelinks search box.</summary>
    public static string WebSite(string siteUrl, string siteName = SeoMetadata.SiteName)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebSite",
            ["name"] = siteName,
            ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/"),
            ["potentialAction"] = new Dictionary<string, object?>
            {
                ["@type"] = "SearchAction",
                ["target"] = new Dictionary<string, object?>
                {
                    ["@type"] = "EntryPoint",
                    ["urlTemplate"] = SeoUrlBuilder.Absolute(siteUrl, "/search?query={search_term_string}")
                },
                ["query-input"] = new Dictionary<string, string>
                {
                    ["@type"] = "SearchInput",
                    ["query-input"] = "required name=search_term_string"
                }
            }
        };

        return Serialize(payload);
    }

    /// <summary>Organization / publisher markup.</summary>
    public static string Organization(string siteUrl, string siteName = SeoMetadata.SiteName)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Organization",
            ["name"] = siteName,
            ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/"),
            ["logo"] = SeoUrlBuilder.Absolute(siteUrl, "/img/logo.png"),
            ["sameAs"] = new[] { "https://github.com/ThePrabhanshu-dev/TRENDVERSE" }
        };

        return Serialize(payload);
    }

    /// <summary>Breadcrumb trail for a page.</summary>
    public static string BreadcrumbList(string siteUrl, params (string Name, string Path)[] items)
    {
        var elements = new List<object>();

        elements.Add(new Dictionary<string, object?>
        {
            ["@type"] = "ListItem",
            ["position"] = 1,
            ["name"] = "Home",
            ["item"] = SeoUrlBuilder.Absolute(siteUrl, "/")
        });

        var position = 2;
        foreach (var (name, path) in items ?? Array.Empty<(string, string)>())
        {
            elements.Add(new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = position++,
                ["name"] = name,
                ["item"] = SeoUrlBuilder.Absolute(siteUrl, path)
            });
        }

        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = elements
        };

        return Serialize(payload);
    }

    /// <summary>ItemList describing a list of trending topics.</summary>
    public static string ItemList(string siteUrl, string name, IEnumerable<(string Name, string Path, string? Image)> items)
    {
        var list = new List<object>();
        var position = 1;

        foreach (var (itemName, path, image) in items ?? Enumerable.Empty<(string, string, string?)>())
        {
            var entry = new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = position++,
                ["name"] = itemName,
                ["url"] = SeoUrlBuilder.Absolute(siteUrl, path)
            };

            // A null "image" is not valid schema.org, so the key is omitted instead.
            if (!string.IsNullOrWhiteSpace(image))
            {
                entry["image"] = image;
            }

            list.Add(entry);
        }

        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "ItemList",
            ["name"] = name,
            ["numberOfItems"] = list.Count,
            ["itemListElement"] = list
        };

        return Serialize(payload);
    }

    /// <summary>NewsArticle markup for a single trending topic.</summary>
    public static string NewsArticle(string siteUrl, string title, string description, string source,
        string url, DateTimeOffset publishedAt, string? image = null, string? author = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "NewsArticle",
            ["headline"] = title,
            ["description"] = description,
            ["articleSection"] = source,
            ["mainEntityOfPage"] = new Dictionary<string, object?>
            {
                ["@type"] = "WebPage",
                ["@id"] = SeoUrlBuilder.Absolute(siteUrl, url)
            },
            ["datePublished"] = publishedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ["dateModified"] = publishedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ["author"] = new Dictionary<string, object?>
            {
                ["@type"] = "Organization",
                ["name"] = author ?? source
            },
            ["publisher"] = new Dictionary<string, object?>
            {
                ["@type"] = "Organization",
                ["name"] = SeoMetadata.SiteName,
                ["logo"] = new Dictionary<string, object?>
                {
                    ["@type"] = "ImageObject",
                    ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/img/logo.png")
                }
            },
            ["isAccessibleForFree"] = true
        };

        // A null "image" is not valid schema.org, so the key is omitted instead.
        if (!string.IsNullOrWhiteSpace(image))
        {
            payload["image"] = new[] { image };
        }

        return Serialize(payload);
    }

    /// <summary>
    /// Article markup for an evergreen explainer. <see cref="NewsArticle"/> is used for
    /// perishable news cards; this variant carries the author and publisher fields that
    /// Google expects for a long-lived, editorial page.
    /// </summary>
    public static string Article(string siteUrl, string title, string description, string url,
        DateTimeOffset publishedAt, DateTimeOffset modifiedAt, string? author = null,
        string? section = null, IEnumerable<string>? keywords = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Article",
            ["headline"] = title,
            ["description"] = description,
            ["mainEntityOfPage"] = new Dictionary<string, object?>
            {
                ["@type"] = "WebPage",
                ["@id"] = SeoUrlBuilder.Absolute(siteUrl, url)
            },
            ["datePublished"] = publishedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ["dateModified"] = modifiedAt.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            ["author"] = new Dictionary<string, object?>
            {
                ["@type"] = "Person",
                ["name"] = author ?? "TRENDVERSE Editorial"
            },
            ["publisher"] = new Dictionary<string, object?>
            {
                ["@type"] = "Organization",
                ["name"] = SeoMetadata.SiteName,
                ["logo"] = new Dictionary<string, object?>
                {
                    ["@type"] = "ImageObject",
                    ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/img/logo.png")
                }
            },
            ["isAccessibleForFree"] = true
        };

        if (!string.IsNullOrWhiteSpace(section))
            payload["articleSection"] = section;

        var keywordList = keywords?.Where(k => !string.IsNullOrWhiteSpace(k)).ToArray();
        if (keywordList is { Length: > 0 })
            payload["keywords"] = keywordList;

        return Serialize(payload);
    }

    /// <summary>Person markup for the site owner, used on the Contact Us page.</summary>
    public static string Person(string siteUrl, string name, string? jobTitle = null, string? email = null,
        string? telephone = null, IEnumerable<string>? sameAs = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Person",
            ["name"] = name,
            ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/contact")
        };

        if (!string.IsNullOrWhiteSpace(jobTitle))
            payload["jobTitle"] = jobTitle;

        if (!string.IsNullOrWhiteSpace(email))
            payload["email"] = email;

        if (!string.IsNullOrWhiteSpace(telephone))
            payload["telephone"] = telephone;

        var profiles = sameAs?
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .Select(url => url.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (profiles is { Length: > 0 })
            payload["sameAs"] = profiles;

        return Serialize(payload);
    }

    /// <summary>CollectionPage markup used by category and listing pages.</summary>
    public static string CollectionPage(string siteUrl, string name, string description, string path)
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "CollectionPage",
            ["name"] = name,
            ["description"] = description,
            ["url"] = SeoUrlBuilder.Absolute(siteUrl, path),
            ["isPartOf"] = new Dictionary<string, object?>
            {
                ["@type"] = "WebSite",
                ["name"] = SeoMetadata.SiteName,
                ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/")
            }
        };

        return Serialize(payload);
    }

    /// <summary>
    /// Dataset markup for the trend data TRENDVERSE publishes. Search engines and data
    /// catalogues use it to understand that /data/trends.csv is a downloadable dataset
    /// rather than a page.
    /// </summary>
    public static string Dataset(string siteUrl, string name, string description,
        string distributionPath = "/data/trends.csv")
    {
        var payload = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Dataset",
            ["name"] = name,
            ["description"] = description,
            ["url"] = SeoUrlBuilder.Absolute(siteUrl, "/movers"),
            ["creator"] = new Dictionary<string, object?>
            {
                ["@type"] = "Organization",
                ["name"] = SeoMetadata.SiteName
            },
            ["isAccessibleForFree"] = true,
            ["license"] = "https://creativecommons.org/licenses/by/4.0/",
            ["distribution"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["@type"] = "DataDownload",
                    ["encodingFormat"] = "text/csv",
                    ["contentUrl"] = SeoUrlBuilder.Absolute(siteUrl, distributionPath)
                }
            }
        };

        return Serialize(payload);
    }

    /// <summary>Serialises a payload to compact JSON-LD.</summary>
    public static string Serialize(object payload) => JsonSerializer.Serialize(payload, Options);

    /// <summary>
    /// Wraps a JSON-LD payload in a complete <c>&lt;script type="application/ld+json"&gt;</c> element.
    /// </summary>
    /// <remarks>
    /// The element is emitted as raw markup rather than as Razor markup so that the MIME type keeps the
    /// literal "+" instead of being HTML-encoded to "&amp;#x2B;", which some crawlers and validators read
    /// verbatim. Any "</script" sequence inside the payload is defused so the JSON cannot break out of
    /// the script block.
    /// </remarks>
    public static string ScriptTag(string jsonLd)
    {
        var safe = (jsonLd ?? string.Empty).Replace("</", "<\\/");
        return $"<script type=\"application/ld+json\">{safe}</script>";
    }
}