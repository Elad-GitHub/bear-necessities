using FluentAssertions;
using Moq;
using BearNecessities.Application.DTOs.Media;
using BearNecessities.Application.Interfaces;
using BearNecessities.Application.UseCases.Media.GetMediaContent;
using BearNecessities.Domain.Enums;
using BearNecessities.Domain.Interfaces;
using BearNecessities.Domain.ValueObjects;

namespace BearNecessities.Application.Tests.UseCases.Photos;

public class GetMediaContentHandlerTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork = new() { DefaultValue = DefaultValue.Mock };
    private readonly Mock<IStorageService> _mockStorage = new();
    private readonly Mock<IMediaPreviewLinks> _mockPreviewLinks = new();

    private Domain.Entities.Media GivenPhoto(ModerationStatus status)
    {
        var media = Domain.Entities.Media.Create(MediaOwnerType.Place, Guid.NewGuid(), "place/photo.jpg", "https://cdn/photo.jpg", "image/jpeg", 2048, new UserId(Guid.NewGuid()));
        media.SetModerationStatus(status);
        Mock.Get(_mockUnitOfWork.Object.Media).Setup(x => x.GetByIdAsync(media.Id, It.IsAny<CancellationToken>())).ReturnsAsync(media);
        _mockStorage.Setup(x => x.OpenReadAsync(media.StoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StorageDownload(new MemoryStream([1, 2, 3]), "image/jpeg"));
        return media;
    }

    private Task<GetMediaContentResponse?> Get(Guid mediaId, long? expires = null, string? signature = null) =>
        new GetMediaContentHandler(_mockUnitOfWork.Object, _mockStorage.Object, _mockPreviewLinks.Object)
            .HandleAsync(new GetMediaContentRequest(mediaId, expires, signature));

    [Fact]
    public async Task ApprovedPhoto_IsServedToAnyoneAndMayBeCached()
    {
        var media = GivenPhoto(ModerationStatus.Approved);

        var content = await Get(media.Id);

        content.Should().NotBeNull();
        content!.IsPublic.Should().BeTrue();
    }

    [Theory]
    [InlineData(ModerationStatus.Pending)]
    [InlineData(ModerationStatus.Rejected)]
    public async Task UnapprovedPhoto_WithoutAValidLink_IsNotServed(ModerationStatus status)
    {
        var media = GivenPhoto(status);
        _mockPreviewLinks.Setup(x => x.IsValid(media.Id, 123, "forged")).Returns(false);

        (await Get(media.Id)).Should().BeNull();
        (await Get(media.Id, 123, "forged")).Should().BeNull();
    }

    [Fact]
    public async Task PendingPhoto_WithAValidLink_IsServedButNotCached()
    {
        var media = GivenPhoto(ModerationStatus.Pending);
        _mockPreviewLinks.Setup(x => x.IsValid(media.Id, 123, "good")).Returns(true);

        var content = await Get(media.Id, 123, "good");

        content.Should().NotBeNull();
        content!.IsPublic.Should().BeFalse();
    }
}
