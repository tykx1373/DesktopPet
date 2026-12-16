using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace DesktopPet.Services;

public sealed record UpdateCheckResult(
    bool Success,
    bool HasUpdate,
    string CurrentVersion,
    string LatestVersion,
    string ReleaseUrl,
    string Notes,
    string Message);

/// <summary>通过 GitHub Releases 检查新版本。</summary>
public sealed class UpdateService
{
    private const string LatestReleaseApi = "https://api.github.com/repos/tykx1373/DesktopPet/releases/latest";
    private const string ReleasesUrl = "https://github.com/tykx1373/DesktopPet/releases";

    private readonly HttpClient _http;
    private readonly Version _currentVersion;

    public UpdateService()
        : this(CreateClient(), Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0))
    {
    }

    public UpdateService(HttpClient http, Version currentVersion)
    {
        _http = http;
        _currentVersion = currentVersion;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DesktopPet-UpdateChecker");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        var current = _currentVersion.ToString(3);
        try
        {
            using var response = await _http.GetAsync(LatestReleaseApi, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(
                    true,
                    false,
                    current,
                    current,
                    ReleasesUrl,
                    "",
                    $"当前已是最新版本（{current}）。");
            }

            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = document.RootElement;
            var tag = root.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() ?? "" : "";
            var latest = tag.Trim().TrimStart('v', 'V');
            if (!Version.TryParse(latest, out var latestVersion))
            {
                return new UpdateCheckResult(
                    false,
                    false,
                    current,
                    current,
                    ReleasesUrl,
                    "",
                    "检查更新失败：未找到有效的版本信息。");
            }

            var releaseUrl = root.TryGetProperty("html_url", out var urlElement)
                ? urlElement.GetString() ?? ReleasesUrl
                : ReleasesUrl;
            var notes = root.TryGetProperty("body", out var bodyElement)
                ? bodyElement.GetString() ?? ""
                : "";

            var hasUpdate = latestVersion > _currentVersion;
            var latestText = latestVersion.ToString(3);
            var message = hasUpdate
                ? $"发现新版本 {latestText}（当前 {current}）。"
                : $"当前已是最新版本（{current}）。";
            return new UpdateCheckResult(true, hasUpdate, current, latestText, releaseUrl, notes, message);
        }
        catch (OperationCanceledException)
        {
            LogService.Warn("检查更新超时");
            return new UpdateCheckResult(false, false, current, current, ReleasesUrl, "", "检查更新超时，请检查网络连接后重试。");
        }
        catch (Exception ex)
        {
            LogService.Warn("检查更新失败", ex);
            return new UpdateCheckResult(false, false, current, current, ReleasesUrl, "", "检查更新失败，请检查网络连接后重试。");
        }
    }
}
