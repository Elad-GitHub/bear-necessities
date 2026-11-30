namespace BearNecessities.Application.UseCases.Media.ConfirmUpload;

/// <param name="PreviewPath">API path the uploader can show the photo from right away, even while it waits for review.</param>
public record ConfirmUploadResponse(Guid MediaId, string CdnUrl, string ModerationStatus, string PreviewPath);
