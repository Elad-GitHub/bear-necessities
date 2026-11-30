using BearNecessities.Application.Exceptions;
using BearNecessities.Application.Interfaces;
using BearNecessities.Domain.Enums;
using BearNecessities.Domain.Interfaces;

namespace BearNecessities.Application.UseCases.Media.ConfirmUpload;

public sealed class ConfirmUploadHandler : IRequestHandler<ConfirmUploadRequest, ConfirmUploadResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IStorageService _storage;
    private readonly IMediaPreviewLinks _previewLinks;

    public ConfirmUploadHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IStorageService storage, IMediaPreviewLinks previewLinks)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _storage = storage;
        _previewLinks = previewLinks;
    }

    public async Task<ConfirmUploadResponse> HandleAsync(ConfirmUploadRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            throw new UnauthorizedException("Authentication required.");

        var media = await _unitOfWork.Media.GetByIdAsync(request.MediaId, cancellationToken)
            ?? throw new NotFoundException("Media", request.MediaId);

        var isAdmin = _currentUser.HasRole(UserRole.Admin);
        if (media.UploadedBy != _currentUser.UserId && !isAdmin)
            throw new ForbiddenException();

        var exists = await _storage.ObjectExistsAsync(media.StoragePath, cancellationToken);
        if (!exists)
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["objectKey"] = ["Upload not found in storage. Please re-upload the file."]
            });

        // Admin photos and a member's own profile photo go live; anything else waits in Paw of Approval
        var isLiveRightAway = isAdmin || media.OwnerType == MediaOwnerType.User;
        media.SetModerationStatus(isLiveRightAway ? ModerationStatus.Approved : ModerationStatus.Pending);
        await _unitOfWork.Media.UpdateAsync(media, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var previewPath = media.ModerationStatus == ModerationStatus.Approved
            ? $"/media/{media.Id}/content"
            : _previewLinks.CreatePath(media.Id);
        return new ConfirmUploadResponse(media.Id, media.Url, media.ModerationStatus.ToString(), previewPath);
    }
}
