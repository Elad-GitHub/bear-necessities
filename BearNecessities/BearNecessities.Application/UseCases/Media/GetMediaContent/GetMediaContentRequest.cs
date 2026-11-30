namespace BearNecessities.Application.UseCases.Media.GetMediaContent;

/// <param name="Expires">With <paramref name="Signature"/>: a preview link for a photo not approved yet (IMediaPreviewLinks).</param>
public record GetMediaContentRequest(Guid MediaId, long? Expires = null, string? Signature = null);
