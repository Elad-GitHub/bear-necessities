using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using BearNecessities.Infrastructure.Services;

namespace BearNecessities.Infrastructure.Tests.Services;

public class MediaPreviewLinksTests
{
    private sealed class MovableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly MovableClock _clock = new(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));

    private MediaPreviewLinks Links(string secret = "a-long-test-secret-for-signing-links") =>
        new(Options.Create(new JwtSettings { SecretKey = secret }), _clock);

    private static (long Expires, string Signature) Parse(string path)
    {
        var match = Regex.Match(path, @"expires=(\d+)&signature=([A-Za-z0-9_-]+)");
        return (long.Parse(match.Groups[1].Value), match.Groups[2].Value);
    }

    [Fact]
    public void ALinkItCreated_IsValidForThatPhoto()
    {
        var mediaId = Guid.NewGuid();
        var (expires, signature) = Parse(Links().CreatePath(mediaId));

        Links().IsValid(mediaId, expires, signature).Should().BeTrue();
    }

    [Fact]
    public void ALink_IsNotValidForAnotherPhotoOrWithAnotherExpiry()
    {
        var mediaId = Guid.NewGuid();
        var (expires, signature) = Parse(Links().CreatePath(mediaId));

        Links().IsValid(Guid.NewGuid(), expires, signature).Should().BeFalse();
        Links().IsValid(mediaId, expires + 3600, signature).Should().BeFalse();
        Links("another-secret-entirely-for-this-test").IsValid(mediaId, expires, signature).Should().BeFalse();
    }

    [Fact]
    public void ALink_ExpiresAfterAnHour()
    {
        var mediaId = Guid.NewGuid();
        var (expires, signature) = Parse(Links().CreatePath(mediaId));

        _clock.Now = _clock.Now.AddMinutes(61);

        Links().IsValid(mediaId, expires, signature).Should().BeFalse();
    }

    [Fact]
    public void MissingParts_AreNotValid() =>
        Links().IsValid(Guid.NewGuid(), null, null).Should().BeFalse();
}
