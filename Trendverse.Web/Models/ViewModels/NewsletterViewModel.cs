namespace Trendverse.Web.Models.ViewModels;

/// <summary>Model for the newsletter landing page.</summary>
public sealed class NewsletterViewModel
{
    /// <summary>Whether signups are accepted right now.</summary>
    public required bool Enabled { get; init; }

    /// <summary>How often the briefing goes out.</summary>
    public required string Frequency { get; init; }

    /// <summary>Name of the sender shown in the email.</summary>
    public required string SenderName { get; init; }

    /// <summary>How many readers already get the briefing.</summary>
    public required int SubscriberCount { get; init; }

    /// <summary>Message shown after a successful signup.</summary>
    public string? Status { get; init; }

    /// <summary>Whether <see cref="Status"/> is an error.</summary>
    public bool StatusIsError { get; init; }
}
