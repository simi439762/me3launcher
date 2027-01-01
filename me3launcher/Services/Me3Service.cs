using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Me3Launcher.Services;

public class Me3Service
{
    private const string GitHubLatestReleaseApi = "https://github.com";
    private readonly HttpClient _httpClient;

    public string? Me3ExecutablePath { get; private set; }

    public Me3Service()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Me3Launcher/1.0");
    }

    /// <summary>
    /// 保存済みパス、環境変数 PATH、および標準インストール先から me3.exe を検出します。
    /// </summary>
    public bool DetectMe3(string? savedCustomPath = null)
    {
        // 1. ユーザーが手動指定したポータブル版等のパスを確認
        if (!string.IsNullOrWhiteSpace(savedCustomPath) && File.Exists(savedCustomPath))
        {
            Me3ExecutablePath = savedCustomPath;
            return true;
        }

        // 2. 環境変数 PATH から me3.exe を検索
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            var candidate = Path.Combine(dir.Trim(), "me3.exe");
            if (File.Exists(candidate))
            {
                Me3ExecutablePath = candidate;
                return true;
            }
        }

        // 3. 標準のインストール先 (%LocalAppData%\Programs\me3\bin\me3.exe 等) を確認
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var defaultInstallPath = Path.Combine(localAppData, "Programs", "me3", "bin", "me3.exe");
        if (File.Exists(defaultInstallPath))
        {
            Me3ExecutablePath = defaultInstallPath;
            return true;
        }

        Me3ExecutablePath = null;
        return false;
    }

    /// <summary>
    /// GitHub Releases から最新の me3_installer.exe をダウンロードして実行します。
    /// </summary>
    public async Task<bool> DownloadAndRunInstallerAsync()
    {
        try
        {
            var jsonResponse = await _httpClient.GetStringAsync(GitHubLatestReleaseApi);
            using var doc = JsonDocument.Parse(jsonResponse);
            var assets = doc.RootElement.GetProperty("assets");

            string? installerUrl = null;
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? string.Empty;
                if (name.EndsWith("installer.exe", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("me3_installer.exe", StringComparison.OrdinalIgnoreCase))
                {
                    installerUrl = asset.GetProperty("browser_download_url").GetString();
                    break;
                }
            }

            if (string.IsNullOrEmpty(installerUrl))
                return false;

            var tempInstallerPath = Path.Combine(Path.GetTempPath(), "me3_installer.exe");
            var bytes = await _httpClient.GetByteArrayAsync(installerUrl);
            await File.WriteAllBytesAsync(tempInstallerPath, bytes);

            var process = Process.Start(new ProcessStartInfo
            {
                FileName = tempInstallerPath,
                UseShellExecute = true
            });

            if (process != null)
            {
                await process.WaitForExitAsync();
                return DetectMe3(); // インストール完了後に再検出
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 指定した .me3 プロファイルを使ってゲームを起動します。
    /// </summary>
    public void LaunchProfile(string me3FilePath)
    {
        if (string.IsNullOrEmpty(Me3ExecutablePath) || !File.Exists(Me3ExecutablePath))
            throw new InvalidOperationException("me3.exe が見つかりません。");

        var startInfo = new ProcessStartInfo
        {
            FileName = Me3ExecutablePath,
            Arguments = $"launch -p \"{me3FilePath}\"",
            WorkingDirectory = Path.GetDirectoryName(me3FilePath) ?? Environment.CurrentDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process.Start(startInfo);
    }
}
