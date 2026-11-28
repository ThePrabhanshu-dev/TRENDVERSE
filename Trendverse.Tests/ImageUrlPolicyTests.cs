using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

public class ImageUrlPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_DropsEmptyValues(string? url)
    {
        Assert.Null(ImageUrlPolicy.Normalize(url));
    }

    [Fact]
    public void Normalize_KeepsHttpsUrls()
    {
        Assert.Equal("https://example.com/a.jpg", ImageUrlPolicy.Normalize("https://example.com/a.jpg"));
    }

    [Fact]
    public void Normalize_DropsPlainHttpUrlsBecauseTheCspRejectsThem()
    {
        Assert.Null(ImageUrlPolicy.Normalize("http://p.imgci.com/db/PICTURES/CMS/425500/425595.jpg"));
    }

    [Fact]
    public void Normalize_KeepsRootRelativePaths()
    {
        Assert.Equal("/img/og-cover.png", ImageUrlPolicy.Normalize("/img/og-cover.png"));
    }

    [Fact]
    public void Normalize_UpgradesProtocolRelativeUrlsToHttps()
    {
        Assert.Equal("https://example.com/a.jpg", ImageUrlPolicy.Normalize("//example.com/a.jpg"));
    }

    [Fact]
    public void Normalize_DropsNonHttpSchemesAndMalformedValues()
    {
        Assert.Null(ImageUrlPolicy.Normalize("javascript:alert(1)"));
        Assert.Null(ImageUrlPolicy.Normalize("data:text/html;base64,PHNjcmlwdD4="));
        Assert.Null(ImageUrlPolicy.Normalize("not a url"));
    }

    [Fact]
    public void Normalize_TrimsSurroundingWhitespace()
    {
        Assert.Equal("https://example.com/a.jpg", ImageUrlPolicy.Normalize("  https://example.com/a.jpg  "));
    }
}
