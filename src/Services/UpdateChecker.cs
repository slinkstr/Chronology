using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace Chronology.Services;

public sealed record AvailableUpdate(Version Version, Uri ReleaseUri);

public static class UpdateChecker
{
    private const string RepositoryUrl    = "https://github.com/slinkstr/Chronology";
    private const string LatestReleaseUrl = "https://api.github.com/repos/slinkstr/Chronology/releases/latest";

    private static readonly HttpClient Http = CreateClient();

    public static Version CurrentVersion => Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

    // HttpClient's first request on Windows can block synchronously during system proxy discovery.
    public static Task<AvailableUpdate?> FindAvailableUpdateAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => QueryLatestReleaseAsync(cancellationToken));
    }

    private static async Task<AvailableUpdate?> QueryLatestReleaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await Http.GetAsync(LatestReleaseUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("tag_name", out var tagElement)
                || !root.TryGetProperty("html_url", out var urlElement)
                || !TryParseTag(tagElement.GetString(), out var latest)
                || !Uri.TryCreate(urlElement.GetString(), UriKind.Absolute, out var releaseUri))
            {
                return null;
            }

            return latest > CurrentVersion ? new AvailableUpdate(latest, releaseUri) : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    internal static bool TryParseTag(string? tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag))
        {
            return false;
        }

        var core = tag.Trim().TrimStart('v', 'V');
        var suffixIndex = core.IndexOfAny(['-', '+']);
        if (suffixIndex >= 0)
        {
            core = core[..suffixIndex];
        }
        if (!Version.TryParse(core.Contains('.') ? core : core + ".0", out var parsed))
        {
            return false;
        }

        version = Normalize(parsed);
        return true;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Chronology", CurrentVersion.ToString(3)));
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue($"(+{RepositoryUrl})"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private static Version Normalize(Version version)
    {
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }
}
