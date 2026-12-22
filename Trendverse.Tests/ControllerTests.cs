using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Trendverse.Web.Controllers;
using Trendverse.Web.Controllers.Api;
using Trendverse.Web.Models;
using Trendverse.Web.Models.ViewModels;
using Trendverse.Web.Services.Core;
using Trendverse.Web.Services.Feeds;

namespace Trendverse.Tests;

/// <summary>
/// Gives a controller the ambient state MVC needs (HttpContext + ViewData) without
/// spinning up a web host.
/// </summary>
internal static class ControllerHarness
{
    public static T WithHttpContext<T>(this T controller) where T : ControllerBase
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "http";
        httpContext.Request.Host = new HostString("localhost:5268");

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        if (controller is Controller mvc)
        {
            mvc.ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary());
        }

        return controller;
    }
}

public class HomeControllerTests
{
    private static HomeController Create(StubTrendingService trending) =>
        new HomeController(
                trending,
                new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance),
                TestSeo.Create(trending),
                new StubTrendVelocityService(),
                new StubDailyPollService(),
                Options.Create(new ContactOptions()))
            .WithHttpContext();

    private static TrendingTopic Topic(string id) => new()
    {
        Id = id,
        Title = $"Topic {id}",
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = "Technology",
        CategorySlug = "technology",
        PublishedAt = DateTimeOffset.UtcNow,
        Origin = "RSS"
    };

    private static NewsArticle Article(string id) => new()
    {
        Id = id,
        Title = $"Article {id}",
        Source = "Example",
        Url = $"https://example.com/a{id}",
        Category = "Technology",
        CategorySlug = "technology",
        PublishedAt = DateTimeOffset.UtcNow
    };

    [Fact]
    public async Task Index_ShowsAtMostTwelveTrendingTopicsAndTwelveStories()
    {
        var trending = new StubTrendingService
        {
            Topics = Enumerable.Range(1, 30).Select(i => Topic($"t{i}")).ToList(),
            Articles = Enumerable.Range(1, 30).Select(i => Article($"a{i}")).ToList()
        };

        var controller = Create(trending);

        var result = await controller.Index(CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<HomeViewModel>(result!.Model);
        Assert.Equal(12, model.TrendingNow.Count);
        Assert.Equal(12, model.LatestStories.Count);
        // The full category grid is always rendered on the home page.
        Assert.Equal(18, model.Categories.Count);
    }

    [Fact]
    public async Task Index_SurfacesTheStatusMessageOnlyWhenTheSiteIsNotLive()
    {
        var offline = new StubTrendingService { IsLive = false, Message = "Live sources are currently unreachable." };
        var online = new StubTrendingService { IsLive = true, Message = null };

        var offlineController = Create(offline);
        await offlineController.Index(CancellationToken.None);
        Assert.Equal("Live sources are currently unreachable.", offlineController.ViewData["StatusMessage"]);

        var onlineController = Create(online);
        await onlineController.Index(CancellationToken.None);
        Assert.False(onlineController.ViewData.ContainsKey("StatusMessage"));
    }

    [Fact]
    public async Task Index_EmitsAnItemListOfStructuredData()
    {
        var controller = Create(new StubTrendingService { Topics = new[] { Topic("abc") } });

        await controller.Index(CancellationToken.None);

        var jsonLd = Assert.IsType<string[]>(controller.ViewData["JsonLd"]);
        Assert.Single(jsonLd);
        Assert.Contains("\"ItemList\"", jsonLd[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Error_UsesTheStatusCodeToPickTheMessage()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.Error(404) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("Error", result!.ViewName);
        var model = Assert.IsType<ErrorViewModel>(result.Model);
        Assert.Equal(404, model.StatusCode);
        Assert.Equal("We could not find that page", model.Title);
        Assert.Equal(404, controller.Response.StatusCode);
    }

    [Fact]
    public void Error_MapsAForbiddenStatusCodeToItsOwnMessage()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.Error(403) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<ErrorViewModel>(result!.Model);
        Assert.Equal("Access denied", model.Title);
        // A 403 must not be rewritten into a 404.
        Assert.Equal(200, controller.Response.StatusCode);
    }

    [Fact]
    public void Error_DefaultsToInternalServerError()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.Error() as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<ErrorViewModel>(result!.Model);
        Assert.Equal(500, model.StatusCode);
        Assert.Equal("Something went wrong", model.Title);
        Assert.Equal(200, controller.Response.StatusCode);
    }

    [Fact]
    public void NotFoundPage_AlwaysRendersThe404Model()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.NotFoundPage() as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("Error", result!.ViewName);
        Assert.Equal(404, Assert.IsType<ErrorViewModel>(result.Model).StatusCode);
        Assert.Equal(404, controller.Response.StatusCode);
    }

    [Fact]
    public void AboutAndPrivacy_SetTheirPageTitles()
    {
        var controller = Create(new StubTrendingService());

        controller.About();
        Assert.Equal("About TRENDVERSE", controller.ViewData["Title"]);

        controller.Privacy();
        Assert.Equal("Privacy Policy", controller.ViewData["Title"]);
    }
}

public class ContactControllerTests
{
    private static ContactController Create(ContactOptions? contact = null) =>
        new ContactController(
            Microsoft.Extensions.Options.Options.Create(contact ?? new ContactOptions
            {
                OwnerName = "Prabhanshu Shukla",
                Role = "Full-Stack Developer",
                Email = "prabhanshukla333@gmail.com",
                Phone = "+91 6394831599",
                WhatsApp = "916394831599",
                Location = "India",
                GitHubProfileUrl = "https://github.com/ThePrabhanshu-dev",
                GitHubRepoUrl = "https://github.com/ThePrabhanshu-dev/TRENDVERSE"
            }),
            TestSeo.Create())
            .WithHttpContext();

    [Fact]
    public void Index_PassesTheConfiguredContactDetailsToTheView()
    {
        var controller = Create();

        var result = controller.Index() as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<ContactOptions>(result!.Model);
        Assert.Equal("Prabhanshu Shukla", model.OwnerName);
        Assert.Equal("prabhanshukla333@gmail.com", model.Email);
        Assert.Equal("+91 6394831599", model.Phone);
        Assert.Equal("https://github.com/ThePrabhanshu-dev", model.GitHubProfileUrl);
    }

    [Fact]
    public void Index_SetsThePageTitleAndDescription()
    {
        var controller = Create();

        controller.Index();

        Assert.Equal("Contact", controller.ViewData["Title"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)controller.ViewData["MetaDescription"]));
    }

    [Fact]
    public void Index_EmitsPersonStructuredDataWithTheContactChannels()
    {
        var controller = Create();

        controller.Index();

        var jsonLd = Assert.IsType<string[]>(controller.ViewData["JsonLd"]);
        Assert.Single(jsonLd);
        Assert.Contains("\"Person\"", jsonLd[0], StringComparison.Ordinal);
        Assert.Contains("prabhanshukla333@gmail.com", jsonLd[0], StringComparison.Ordinal);
        Assert.Contains("91 6394831599", jsonLd[0], StringComparison.Ordinal);
    }
}

public class CategoryControllerTests
{
    private static CategoryController Create(StubTrendingService trending) =>
        new CategoryController(trending, new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance), TestSeo.Create(trending))
            .WithHttpContext();

    [Fact]
    public void All_RendersEveryCategory()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.All() as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("All", result!.ViewName);
        var categories = Assert.IsType<List<CategoryInfo>>(result.Model);
        Assert.Equal(18, categories.Count);
    }

    [Fact]
    public async Task Index_WithoutASlugFallsBackToTheFullCategoryList()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.Index(null, CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("All", result!.ViewName);
    }

    [Fact]
    public async Task Index_WithAnUnknownSlugReturnsThe404View()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.Index("does-not-exist", CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("Error", result!.ViewName);
        Assert.Equal(404, Assert.IsType<ErrorViewModel>(result.Model).StatusCode);
        Assert.Equal(404, controller.Response.StatusCode);
    }

    [Fact]
    public async Task Index_OnlyShowsTopicsFromTheRequestedCategory()
    {
        var trending = new StubTrendingService
        {
            Topics = new[]
            {
                new TrendingTopic
                {
                    Id = "c1", Title = "Cricket story", Source = "Example", Url = "https://example.com/1",
                    Category = "Cricket", CategorySlug = "cricket", PublishedAt = DateTimeOffset.UtcNow, Origin = "RSS"
                },
                new TrendingTopic
                {
                    Id = "t1", Title = "Tech story", Source = "Example", Url = "https://example.com/2",
                    Category = "Technology", CategorySlug = "technology", PublishedAt = DateTimeOffset.UtcNow, Origin = "RSS"
                }
            }
        };

        var controller = Create(trending);

        var result = await controller.Index("cricket", CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<CategoryViewModel>(result!.Model);
        Assert.Equal("cricket", model.Category.Slug);
        Assert.Equal("Cricket story", model.Topics.Single().Title);
    }

    [Fact]
    public async Task Index_EmitsCollectionItemAndBreadcrumbStructuredData()
    {
        var controller = Create(new StubTrendingService());

        await controller.Index("cricket", CancellationToken.None);

        var jsonLd = Assert.IsType<string[]>(controller.ViewData["JsonLd"]);
        Assert.Equal(3, jsonLd.Length);
        Assert.Contains("\"CollectionPage\"", jsonLd[0], StringComparison.Ordinal);
        Assert.Contains("\"ItemList\"", jsonLd[1], StringComparison.Ordinal);
        Assert.Contains("\"BreadcrumbList\"", jsonLd[2], StringComparison.Ordinal);
    }
}

public class SearchControllerTests
{
    private static SearchController Create(StubTrendingService trending) =>
        new SearchController(trending, new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance), TestSeo.Create(trending))
            .WithHttpContext();

    [Fact]
    public async Task Index_NormalisesTheQueryAndCategory()
    {
        var trending = new StubTrendingService();
        var controller = Create(trending);

        await controller.Index("  ai  ", "  CRICKET ", null, CancellationToken.None);

        Assert.Equal("ai", trending.LastSearchQuery);
        Assert.Equal("cricket", trending.LastSearchCategory);
    }

    [Fact]
    public async Task Index_RejectsAnUnsupportedSortOrder()
    {
        var trending = new StubTrendingService();
        var controller = Create(trending);

        await controller.Index("ai", null, "nonsense", CancellationToken.None);

        Assert.Equal("latest", trending.LastSearchSort);
    }

    [Fact]
    public async Task Index_KeepsThePopularitySortOrder()
    {
        var trending = new StubTrendingService();
        var controller = Create(trending);

        await controller.Index("ai", null, "Popularity", CancellationToken.None);

        Assert.Equal("popularity", trending.LastSearchSort);
    }

    [Fact]
    public async Task Index_IsAlwaysMarkedNoIndex()
    {
        var controller = Create(new StubTrendingService());

        await controller.Index("ai", null, null, CancellationToken.None);

        Assert.Equal("noindex, follow", controller.ViewData["Robots"]);
    }

    [Fact]
    public async Task Index_TitlesThePageWithTheSearchTerm()
    {
        var controller = Create(new StubTrendingService());

        await controller.Index("cricket", null, null, CancellationToken.None);

        Assert.Equal("Search results for \"cricket\"", controller.ViewData["Title"]);
    }

    [Fact]
    public async Task Index_UsesAGenericTitleWhenNoQueryWasGiven()
    {
        var controller = Create(new StubTrendingService());

        await controller.Index("   ", null, null, CancellationToken.None);

        Assert.Equal("Search trending topics", controller.ViewData["Title"]);
    }

    [Fact]
    public async Task Index_CapsTheNumberOfReturnedResults()
    {
        var trending = new StubTrendingService
        {
            Topics = Enumerable.Range(1, 200)
                .Select(i => new TrendingTopic
                {
                    Id = $"t{i}", Title = $"Topic {i}", Source = "Example", Url = $"https://example.com/{i}",
                    Category = "Technology", CategorySlug = "technology", PublishedAt = DateTimeOffset.UtcNow, Origin = "RSS"
                })
                .ToList()
        };

        var controller = Create(trending);

        var result = await controller.Index(null, null, null, CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<SearchViewModel>(result!.Model);
        Assert.Equal(120, model.Results.Count);
        // The total count still reflects the full result set.
        Assert.Equal(200, model.TotalCount);
    }
}

public class TrendingControllerTests
{
    private static TrendingController Create(StubTrendingService trending) =>
        new TrendingController(
            trending,
            new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance),
            TestSeo.Create(trending),
            new StubWeeklyRoundupService(),
            new StubTrendVelocityService(),
            new StubReactionService())
            .WithHttpContext();

    private static TrendingTopic Topic(string id, string slug = "cricket") => new()
    {
        Id = id,
        Title = $"Topic {id}",
        Source = "Example",
        Url = $"https://example.com/{id}",
        Category = "Cricket",
        CategorySlug = slug,
        PublishedAt = DateTimeOffset.UtcNow,
        Origin = "RSS"
    };

    [Fact]
    public async Task Index_ShowsAtMostSixtyTopicsButKeepsTheFullTotalCount()
    {
        var trending = new StubTrendingService
        {
            Topics = Enumerable.Range(1, 100).Select(i => Topic($"t{i}")).ToList()
        };

        var controller = Create(trending);

        var result = await controller.Index(CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<SearchViewModel>(result!.Model);
        Assert.Equal(60, model.Results.Count);
        Assert.Equal(100, model.TotalCount);
        Assert.Equal("latest", model.Sort);
    }

    [Fact]
    public async Task Details_WithABlankIdRedirectsBackToTheIndex()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.Details("  ", CancellationToken.None);

        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task Details_WithAnUnknownIdReturnsThe404View()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.Details("missing", CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("Error", result!.ViewName);
        Assert.Equal(404, controller.Response.StatusCode);
    }

    [Fact]
    public async Task Details_SetsTheArticleOpenGraphTypeAndTitle()
    {
        var trending = new StubTrendingService { Topics = new[] { Topic("abc") } };
        var controller = Create(trending);

        var result = await controller.Details("abc", CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        Assert.Equal("Topic abc", controller.ViewData["Title"]);
        Assert.Equal("article", controller.ViewData["OgType"]);
        var model = Assert.IsType<TopicDetailsViewModel>(result!.Model);
        Assert.Equal("abc", model.Topic!.Id);
    }

    [Fact]
    public async Task Details_ExcludesTheTopicItselfFromTheRelatedTopics()
    {
        var trending = new StubTrendingService { Topics = new[] { Topic("abc"), Topic("def") } };
        var controller = Create(trending);

        var result = await controller.Details("abc", CancellationToken.None) as ViewResult;

        Assert.NotNull(result);
        var model = Assert.IsType<TopicDetailsViewModel>(result!.Model);
        Assert.DoesNotContain(model.RelatedTopics, t => t.Id == "abc");
        Assert.Equal("abc", trending.LastRelatedTopic!.Id);
    }

    [Fact]
    public async Task Details_EmitsNewsArticleAndBreadcrumbStructuredData()
    {
        var trending = new StubTrendingService { Topics = new[] { Topic("abc") } };
        var controller = Create(trending);

        await controller.Details("abc", CancellationToken.None);

        var jsonLd = Assert.IsType<string[]>(controller.ViewData["JsonLd"]);
        Assert.Equal(2, jsonLd.Length);
        Assert.Contains("\"NewsArticle\"", jsonLd[0], StringComparison.Ordinal);
        Assert.Contains("\"BreadcrumbList\"", jsonLd[1], StringComparison.Ordinal);
    }
}

public class TrendverseApiControllerTests
{
    private static TrendverseApiController Create(StubTrendingService trending) =>
        new TrendverseApiController(trending,
            new NewsService(trending),
            new CategoryCountProvider(NullLogger<CategoryCountProvider>.Instance))
            .WithHttpContext();

    private static object Property(object payload, string name) =>
        payload.GetType().GetProperty(name)!.GetValue(payload)!;

    [Fact]
    public async Task GetTrending_ReturnsTheSnapshotEnvelope()
    {
        var trending = new StubTrendingService
        {
            Topics = new[]
            {
                new TrendingTopic
                {
                    Id = "abc", Title = "Topic", Source = "Example", Url = "https://example.com/a",
                    Category = "Technology", CategorySlug = "technology", PublishedAt = DateTimeOffset.UtcNow, Origin = "RSS"
                }
            }
        };

        var controller = Create(trending);

        var result = await controller.GetTrending(CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        Assert.NotNull(result!.Value);
        Assert.Equal(1, Property(result.Value, "count"));
    }

    [Fact]
    public async Task GetByCategory_ReturnsNotFoundForAnUnknownCategory()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.GetByCategory("not-a-category", CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task GetByCategory_LowercasesTheSlugBeforeLookingItUp()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.GetByCategory("  CRICKET ", CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Search_DefaultsTheSortOrderToLatest()
    {
        var controller = Create(new StubTrendingService());

        var result = await controller.Search("ai", null, null, CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        Assert.NotNull(result!.Value);
        Assert.Equal("latest", Property(result.Value, "sort"));
    }

    [Fact]
    public void GetCategories_ReturnsTheFullCategoryGrid()
    {
        var controller = Create(new StubTrendingService());

        var result = controller.GetCategories() as OkObjectResult;

        Assert.NotNull(result);
        var categories = Assert.IsAssignableFrom<IReadOnlyList<CategoryInfo>>(result!.Value);
        Assert.Equal(18, categories.Count);
    }

    [Fact]
    public async Task GetLatestNews_ReturnsTheClampedArticleList()
    {
        var trending = new StubTrendingService
        {
            Articles = Enumerable.Range(1, 5)
                .Select(i => new NewsArticle
                {
                    Id = $"a{i}", Title = $"Article {i}", Source = "Example", Url = $"https://example.com/{i}",
                    Category = "Technology", CategorySlug = "technology", PublishedAt = DateTimeOffset.UtcNow
                })
                .ToList()
        };

        var controller = Create(trending);

        var result = await controller.GetLatestNews(3, CancellationToken.None) as OkObjectResult;

        Assert.NotNull(result);
        var articles = Assert.IsAssignableFrom<IReadOnlyList<NewsArticle>>(result!.Value);
        Assert.Equal(3, articles.Count);
    }
}
