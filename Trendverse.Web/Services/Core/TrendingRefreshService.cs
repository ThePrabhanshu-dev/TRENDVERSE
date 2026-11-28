using Microsoft.Extensions.Caching.Memory;

namespace Trendverse.Web.Services.Core;

/// <summary>
/// Background worker that keeps the in-memory trending snapshot warm so page loads
/// are served instantly from cache instead of waiting on live network calls.
/// </summary>
public sealed class TrendingRefreshService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(4);

    private readonly ITrendingService _trending;
    private readonly ILogger<TrendingRefreshService> _logger;

    public TrendingRefreshService(ITrendingService trending, ILogger<TrendingRefreshService> logger)
    {
        _trending = trending;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var snapshot = await _trending.GetSnapshotAsync(stoppingToken).ConfigureAwait(false);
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
