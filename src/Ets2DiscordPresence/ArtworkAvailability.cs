using System.Net;

namespace Ets2DiscordPresence;

internal enum ArtworkAvailability { Unknown, Available, Missing }

internal static class ArtworkProbe
{
    // A timeout, rate limit, proxy error or unsupported HEAD request does not prove that
    // Discord cannot fetch an image. Only a definitive missing response selects fallback art.
    internal static async Task<ArtworkAvailability> CheckAsync(HttpClient client, string uri, CancellationToken cancellation)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, uri);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            return Classify(response.StatusCode, response.Content.Headers.ContentType?.MediaType);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { return ArtworkAvailability.Unknown; }
        catch (HttpRequestException) { return ArtworkAvailability.Unknown; }
    }

    internal static ArtworkAvailability Classify(HttpStatusCode status, string? contentType) =>
        status is HttpStatusCode.NotFound or HttpStatusCode.Gone ? ArtworkAvailability.Missing
        : (int)status is >= 200 and <= 299 && contentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true
            ? ArtworkAvailability.Available : ArtworkAvailability.Unknown;

    internal static string Select(string requested, string fallback, ArtworkAvailability availability) =>
        availability == ArtworkAvailability.Missing ? fallback : requested;

    internal static int RetryAfter(ArtworkAvailability availability) => availability switch
    {
        ArtworkAvailability.Available => 3_600_000,
        ArtworkAvailability.Missing => 120_000,
        _ => 30_000
    };
}
