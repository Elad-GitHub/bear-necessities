using BearNecessities.Application.DTOs.Media;
using BearNecessities.Application.Interfaces;
using BearNecessities.Domain.Enums;
using BearNecessities.Domain.Interfaces;

namespace BearNecessities.Application.UseCases.Media.GetMediaContent;

/// <param name="IsPublic">Approved photos may be cached by anyone; previews of photos under review may not.</param>
public sealed record GetMediaContentResponse(StorageDownload Download, bool IsPublic);

/// <summary>Streams a photo from storage: approved photos to anyone, others only through a valid preview link.</summary>
public sealed class GetMediaContentHandler : IRequestHandler<GetMediaContentRequest, GetMediaContentResponse?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStorageService _storage;
    private readonly IMediaPreviewLinks _previewLinks;

    public GetMediaContentHandler(IUnitOfWork unitOfWork, IStorageService storage, IMediaPreviewLinks previewLinks)
    {
        _unitOfWork = unitOfWork;
        _storage = storage;
        _previewLinks = previewLinks;
    }

    public async Task<GetMediaContentResponse?> HandleAsync(GetMediaContentRequest request, CancellationToken cancellationToken = default)
    {
        var media = await _unitOfWork.Media.GetByIdAsync(request.MediaId, cancellationToken);
        if (media is null) return null;

        var isApproved = media.ModerationStatus == ModerationStatus.Approved;
        if (!isApproved && !_previewLinks.IsValid(media.Id, request.Expires, request.Signature)) return null;

        var download = await _storage.OpenReadAsync(media.StoragePath, cancellationToken);
        return download is null ? null : new GetMediaContentResponse(download, isApproved);
    }
}
