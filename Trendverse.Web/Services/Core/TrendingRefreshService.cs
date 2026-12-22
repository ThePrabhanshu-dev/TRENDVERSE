using Microsoft.Extensions.Caching.Memory;
using Trendverse.Web.Services.Seo;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Background worker that keeps the in-memory trending snapshot warm so page loads
/// are served instantly from cache instead of waiting on live network calls.
/// </summary>
public sealed class TrendingRefreshService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(4);

    private readonly ITrendingService _trending;
    private readonly IWeeklyRoundupService _roundup;
    private readonly ITrendVelocityService _velocity;
    private readonly ISeoService _seo;
    private readonly IIndexNowService _indexNow;
    private readonly ILogger<TrendingRefreshService> _logger;

    public TrendingRefreshService(
        ITrendingService trending,
        IWeeklyRoundupService roundup,
        ITrendVelocityService velocity,
        ISeoService seo,
        IIndexNowService indexNow,
        ILogger<TrendingRefreshService> logger)
    {
        _trending = trending;
        _roundup = roundup;
        _velocity = velocity;
        _seo = seo;
        _indexNow = indexNow;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var snapshot = await _trending.GetSnapshotAsync(stoppingToken).ConfigureAwait(false);

                // Fold what we just observed into the daily history so the weekly roundup
                // grows day by day. Only live snapshots are recorded.
                await _roundup.RecordAsync(snapshot, stoppingToken).ConfigureAwait(false);

                // Fold the same snapshot into the velocity history, which is what powers
                // the movers page, the sparklines and the cross-source counts.
                await _velocity.RecordAsync(snapshot, stoppingToken).ConfigureAwait(false);

                // Tell the search engines the listing pages changed. No-op unless an
                // IndexNow key is configured, and never fired from a local host.
                if (_indexNow.IsEnabled)
                {
                    var urls = await _seo.GetIndexableUrlsAsync(stoppingToken).ConfigureAwait(false);
                    await _indexNow.NotifyAsync(urls, stoppingToken).ConfigureAwait(false);
                }

                _logger.LogInformation(
                    "TRENDVERSE snapshot refreshed: {TopicCount} topics, live={IsLive}, sources={Sources}.",
                    snapshot.Topics.Count,
                    snapshot.IsLive,
                    snapshot.LiveSources.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background refresh of trending topics failed.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
