using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace Me3Launcher.Services;

public record UpdateReleaseInfo(string TagName, string Body, string DownloadUrl, string AssetName);

public class UpdateService
{
    // ★ ご自身の GitHub ユーザー名/リポジトリ名 に書き換えてください
    private const string GitHubRepo = "simi439762/me3launcher";
    private const string LatestReleaseApi = $"https://github.com{GitHubRepo}/releases/latest";

    private readonly HttpClient _httpClient = new();

    public UpdateService()
    {
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Me3Launcher-Updater/1.0");
    }

    public static Version GetCurrentVersion()
    {
        return Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
    }

    /// <summary>
    /// GitHub Releases から新しいバージョンがあるか確認します。通知すべき更新があれば情報を返します。
    /// </summary>
    public async Task<UpdateReleaseInfo?> CheckForUpdatesAsync(LauncherSettings settings, bool ignoreUserPreferences = false)
    {
        if (!ignoreUserPreferences && settings.DisableUpdateCheck)
            return null;

        try
        {
            var json = await _httpClient.GetStringAsync(LatestReleaseApi);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tagName = root.GetProperty("tag_name").GetString() ?? string.Empty;
            var body = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() ?? string.Empty : string.Empty;

            if (string.IsNullOrWhiteSpace(tagName))
                return null;

            if (!ignoreUserPreferences && tagName.Equals(settings.SkippedVersion, StringComparison.OrdinalIgnoreCase))
                return null;

            // "v1.0.1" -> "1.0.1" に変換してバージョン比較
            var cleanTag = tagName.TrimStart('v', 'V');
            if (!Version.TryParse(cleanTag, out var latestVersion))
                return null;

            var current = GetCurrentVersion();
            // Build番号が -1 の場合があるため 3桁 (Major.Minor.Build) で比較
            var currentNorm = new Version(current.Major, current.Minor, Math.Max(0, current.Build), Math.Max(0, current.Revision));
            var latestNorm = new Version(latestVersion.Major, latestVersion.Minor, Math.Max(0, latestVersion.Build), Math.Max(0, latestVersion.Revision));

            if (latestNorm <= currentNorm)
                return null;

            // アセットからインストーラー (.exe) のURLを探す
            string? downloadUrl = null;
            string? assetName = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.GetProperty("name").GetString() ?? string.Empty;
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.GetProperty("browser_download_url").GetString();
                        assetName = name;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(downloadUrl) || string.IsNullOrEmpty(assetName))
                return null;

            return new UpdateReleaseInfo(tagName, body, downloadUrl, assetName);
        }
        catch
        {
            return null; // オフライン時やAPI制限時は静かにスキップ
        }
    }

    /// <summary>
    /// インストーラーをダウンロードして実行し、現在のアプリを終了します（Inno Setupの完了後自動起動と連携）。
    /// </summary>
    public async Task DownloadAndInstallAsync(UpdateReleaseInfo release)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), release.AssetName);
        var bytes = await _httpClient.GetByteArrayAsync(release.DownloadUrl);
        await File.WriteAllBytesAsync(tempPath, bytes);

        // Inno Setup インストーラーを自動進行 (/SILENT) で起動し、完了後に [Run] セクションでアプリが自動再起動される
        Process.Start(new ProcessStartInfo
        {
            FileName = tempPath,
            Arguments = "/SILENT",
            UseShellExecute = true
        });

        Application.Current.Shutdown();
    }
}
