namespace Trendverse.Web.Services.Core;

/// <summary>
/// Strongly typed options for the contact details shown on the Contact Us page.
/// Bound from the "Contact" section of <c>appsettings.json</c> so the details can be
/// changed without touching any Razor markup or C# code.
/// </summary>
public sealed class ContactOptions
{
    /// <summary>Full name of the site owner.</summary>
    public string OwnerName { get; set; } = string.Empty;

    /// <summary>Professional headline, e.g. "Full-Stack Developer &amp; DevOps Engineer".</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Primary e-mail address used for contact.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Phone number in international format, e.g. "+91 6394831599".</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>WhatsApp number (digits only are enough - the link is built for you).</summary>
    public string WhatsApp { get; set; } = string.Empty;

    /// <summary>General location, e.g. "India".</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Short availability statement shown on the page.</summary>
    public string Availability { get; set; } = string.Empty;

    /// <summary>Link to the owner's GitHub profile.</summary>
    public string GitHubProfileUrl { get; set; } = string.Empty;

    /// <summary>Link to the TRENDVERSE repository.</summary>
    public string GitHubRepoUrl { get; set; } = string.Empty;

    /// <summary>Optional LinkedIn profile. The page hides the entry when it is empty.</summary>
    public string LinkedInUrl { get; set; } = string.Empty;

    /// <summary>
    /// UPI address that receives voluntary support payments, e.g. "name@bank".
    /// When empty the support page and both support cards are hidden, so the feature
    /// cannot ship with a half-configured payment link.
    /// </summary>
    public string UpiId { get; set; } = string.Empty;

    /// <summary>Payee name shown inside the UPI app when the payment link is opened.</summary>
    public string UpiPayeeName { get; set; } = string.Empty;
}
