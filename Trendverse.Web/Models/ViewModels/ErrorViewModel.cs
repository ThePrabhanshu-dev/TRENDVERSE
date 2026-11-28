namespace Trendverse.Web.Models.ViewModels;

/// <summary>View model backing the branded error page.</summary>
public sealed class ErrorViewModel
{
    public string? RequestId { get; init; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    public int StatusCode { get; init; } = 500;
    public string Title { get; init; } = "Something went wrong";
    public string Message { get; init; } = "An unexpected error occurred while loading TRENDVERSE.";
}
