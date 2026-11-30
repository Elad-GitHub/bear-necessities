namespace BearNecessities.Application.Interfaces;

/// <summary>
/// Short-lived signed links to photos that are not approved yet. An &lt;img&gt; sends no login, so the admin reviewing a
/// photo and the member who just uploaded it see it through such a link, while everyone else gets nothing.
/// </summary>
public interface IMediaPreviewLinks
{
    /// <summary>The API path that shows the photo until the link expires: "/media/{id}/content?expires=…&amp;signature=…".</summary>
    string CreatePath(Guid mediaId);

    bool IsValid(Guid mediaId, long? expires, string? signature);
}
