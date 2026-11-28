using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

public class VisitorIdentityTests
{
    [Fact]
    public void Compute_IsStableForTheSameAddressAndUserAgent()
    {
        var first = VisitorIdentity.Compute("203.0.113.10", "Mozilla/5.0");
        var second = VisitorIdentity.Compute("203.0.113.10", "Mozilla/5.0");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Compute_DiffersPerAddressAndUserAgent()
    {
        var a = VisitorIdentity.Compute("203.0.113.10", "Mozilla/5.0");
        var b = VisitorIdentity.Compute("203.0.113.11", "Mozilla/5.0");
        var c = VisitorIdentity.Compute("203.0.113.10", "curl/8.0");

        Assert.NotEqual(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void Compute_DoesNotLeakTheRawAddress()
    {
        var id = VisitorIdentity.Compute("203.0.113.10", "Mozilla/5.0");

        Assert.DoesNotContain("203.0.113.10", id, StringComparison.Ordinal);
        Assert.Equal(16, id.Length);
    }

    [Fact]
    public void Compute_HandlesMissingValues()
    {
        var id = VisitorIdentity.Compute(null, null);

        Assert.Equal(16, id.Length);
        Assert.Equal(id, VisitorIdentity.Compute("unknown", "unknown"));
    }

    [Fact]
    public void ResolveAddress_PrefersTheFirstForwardedHop()
    {
        var address = VisitorIdentity.ResolveAddress("203.0.113.7, 10.0.0.1", "10.0.0.1");

        Assert.Equal("203.0.113.7", address);
    }

    [Fact]
    public void ResolveAddress_FallsBackToTheRemoteAddress()
    {
        Assert.Equal("10.0.0.1", VisitorIdentity.ResolveAddress(null, "10.0.0.1"));
        Assert.Equal("10.0.0.1", VisitorIdentity.ResolveAddress("  ", "10.0.0.1"));
    }

    [Fact]
    public void ResolveAddress_ReturnsNullWhenNothingIsKnown()
    {
        Assert.Null(VisitorIdentity.ResolveAddress(null, null));
    }
}
