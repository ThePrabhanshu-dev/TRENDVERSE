using System.Net;
using Microsoft.AspNetCore.Http;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

/// <summary>
/// Covers the visitor address chosen for the <c>POST /api/chat</c> rate limit and the bounded
/// memory of the limiter itself.
/// </summary>
public class ChatRateLimitTests
{
    private static DefaultHttpContext CreateContext(string? cloudflare = null, string? remoteIp = null, string? forwardedFor = null)
    {
        var context = new DefaultHttpContext();
        if (cloudflare is not null)
            context.Request.Headers[ChatClientIp.CloudflareHeader] = cloudflare;
        if (forwardedFor is not null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        if (remoteIp is not null)
            context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        return context;
    }

    [Fact]
    public void Resolve_PrefersCloudflareVisitorAddress_OverTheSharedProxyAddress()
    {
        // All visitors arrive through the same Cloudflare edge address (198.51.100.7), but the
        // CF-Connecting-IP header carries each visitor's own address.
        var alice = CreateContext(cloudflare: "203.0.113.10", remoteIp: "198.51.100.7");
        var bob = CreateContext(cloudflare: "203.0.113.20", remoteIp: "198.51.100.7");

        Assert.Equal("203.0.113.10", ChatClientIp.Resolve(alice));
        Assert.Equal("203.0.113.20", ChatClientIp.Resolve(bob));
        Assert.NotEqual(ChatClientIp.Resolve(alice), ChatClientIp.Resolve(bob));
    }

    [Fact]
    public void Resolve_UsesConnectionAddress_WhenCloudflareHeaderIsMissing()
    {
        // ASP.NET Core already copied the proxy's forwarded headers into RemoteIpAddress.
        var context = CreateContext(remoteIp: "198.51.100.7", forwardedFor: "203.0.113.10");

        Assert.Equal("198.51.100.7", ChatClientIp.Resolve(context));
    }

    [Fact]
    public void Resolve_IgnoresAnInvalidCloudflareHeader()
    {
        var context = CreateContext(cloudflare: "not-an-ip", remoteIp: "203.0.113.10");

        Assert.Equal("203.0.113.10", ChatClientIp.Resolve(context));
    }

    [Fact]
    public void Resolve_NormalizesIpv4MappedIpv6_ToThePlainIpv4Address()
    {
        var context = CreateContext(cloudflare: "::ffff:203.0.113.10");

        Assert.Equal("203.0.113.10", ChatClientIp.Resolve(context));
    }

    [Fact]
    public void Resolve_GroupsIpv6VisitorsByTheirSlash64Network()
    {
        var first = CreateContext(cloudflare: "2001:db8:1:2:aaaa:bbbb:cccc:1");
        var second = CreateContext(cloudflare: "2001:db8:1:2:1111:2222:3333:4444");
        var other = CreateContext(cloudflare: "2001:db8:1:3::1");

        Assert.Equal("2001:db8:1:2::", ChatClientIp.Resolve(first));
        Assert.Equal(ChatClientIp.Resolve(first), ChatClientIp.Resolve(second));
        Assert.NotEqual(ChatClientIp.Resolve(first), ChatClientIp.Resolve(other));
    }

    [Fact]
    public void Resolve_ReturnsUnknown_WhenThereIsNoAddressAtAll()
    {
        Assert.Equal(ChatClientIp.UnknownKey, ChatClientIp.Resolve(new DefaultHttpContext()));
    }

    [Fact]
    public void TryAcquire_AllowsTheLimit_ThenBlocks_AndResetsAfterTheWindow()
    {
        var clock = new FakeClock();
        var limiter = new ChatRateLimiter(permitLimit: 2, window: TimeSpan.FromMinutes(1), maxTrackedClients: 10, clock);

        Assert.True(limiter.TryAcquire("203.0.113.10"));
        Assert.True(limiter.TryAcquire("203.0.113.10"));
        Assert.False(limiter.TryAcquire("203.0.113.10"));

        // Another visitor keeps their own budget.
        Assert.True(limiter.TryAcquire("203.0.113.20"));

        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(limiter.TryAcquire("203.0.113.10"));
    }

    [Fact]
    public void TrackedClients_NeverGrowsPastTheCap()
    {
        var clock = new FakeClock();
        const int cap = 100;
        var limiter = new ChatRateLimiter(permitLimit: 5, window: TimeSpan.FromMinutes(1), maxTrackedClients: cap, clock);

        for (var i = 0; i < 5000; i++)
        {
            limiter.TryAcquire($"2001:db8::{i:x}");
            Assert.True(limiter.TrackedClients <= cap, $"Tracked clients grew to {limiter.TrackedClients}.");
        }

        Assert.Equal(cap, limiter.TrackedClients);

        // Once the windows expire, old visitors are dropped and the newest visitor still works.
        clock.Advance(TimeSpan.FromMinutes(2));
        for (var i = 0; i < cap; i++)
            Assert.True(limiter.TryAcquire($"198.51.100.{i}"));
        Assert.True(limiter.TrackedClients <= cap);
    }

    private sealed class FakeClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }
}
