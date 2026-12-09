using System.Net;
using System.Net.Http.Headers;
using Xunit;

namespace Ets2DiscordPresence.Tests;

public sealed class ArtworkAvailabilityTests
{
    [Theory]
    [InlineData(408)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(403)]
    [InlineData(405)]
    public void TemporaryOrUnsupportedChecksKeepCountryArtwork(int code)
    {
        var status = ArtworkProbe.Classify((HttpStatusCode)code, "text/html");
        Assert.Equal(ArtworkAvailability.Unknown, status);
        var country = DiscordIdentity.ImageFor("PL", english: true, coach: true);
        Assert.Equal(country, ArtworkProbe.Select(country, DiscordIdentity.ImageFor(null, coach: true), status));
    }

    [Theory]
    [InlineData(404)]
    [InlineData(410)]
    public void DefinitivelyMissingCountryArtworkUsesGenericVehicleArt(int code)
    {
        var status = ArtworkProbe.Classify((HttpStatusCode)code, null);
        Assert.Equal(ArtworkAvailability.Missing, status);
        foreach (var coach in new[] { false, true })
        {
            var fallback = DiscordIdentity.ImageFor(null, coach: coach);
            Assert.Equal(fallback, ArtworkProbe.Select(DiscordIdentity.ImageFor("PL", coach: coach), fallback, status));
        }
    }

    [Fact]
    public void SuccessfulImageCheckKeepsCountryButHtmlIsInconclusive()
    {
        Assert.Equal(ArtworkAvailability.Available, ArtworkProbe.Classify(HttpStatusCode.OK, "image/jpeg"));
        Assert.Equal(ArtworkAvailability.Unknown, ArtworkProbe.Classify(HttpStatusCode.OK, "text/html"));
        Assert.Equal(ArtworkAvailability.Unknown, ArtworkProbe.Classify(HttpStatusCode.OK, null));
    }

    [Fact]
    public async Task TimeoutAndNetworkErrorsDoNotRemoveCountryArtwork()
    {
        foreach (var failure in new Exception[] { new TaskCanceledException("timeout"), new HttpRequestException("offline") })
        {
            using var http = new HttpClient(new FakeHandler(_ => throw failure));
            var status = await ArtworkProbe.CheckAsync(http, "https://example.invalid/country.jpg", CancellationToken.None);
            Assert.Equal(ArtworkAvailability.Unknown, status);
            Assert.Equal("country", ArtworkProbe.Select("country", "generic", status));
        }
    }

    [Fact]
    public async Task CancellationIsNotCachedAsAnImageFailure()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var http = new HttpClient(new FakeHandler(_ => throw new OperationCanceledException(cancellation.Token)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ArtworkProbe.CheckAsync(http, "https://example.invalid/country.jpg", cancellation.Token));
    }

    [Fact]
    public async Task RecoverySelectsCountryAgainAfterAMissingResponse()
    {
        var count = 0;
        using var http = new HttpClient(new FakeHandler(_ =>
        {
            var response = new HttpResponseMessage(++count == 1 ? HttpStatusCode.NotFound : HttpStatusCode.OK)
                { Content = new ByteArrayContent([]) };
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            return Task.FromResult(response);
        }));
        var country = DiscordIdentity.ImageFor("PL", english: true, coach: true);
        var generic = DiscordIdentity.ImageFor(null, coach: true);
        var first = await ArtworkProbe.CheckAsync(http, "https://example.invalid/country.jpg", CancellationToken.None);
        var second = await ArtworkProbe.CheckAsync(http, "https://example.invalid/country.jpg", CancellationToken.None);
        Assert.Equal(generic, ArtworkProbe.Select(country, generic, first));
        Assert.Equal(country, ArtworkProbe.Select(country, generic, second));
        Assert.True(ArtworkProbe.RetryAfter(ArtworkAvailability.Unknown) < ArtworkProbe.RetryAfter(ArtworkAvailability.Missing));
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
