using System;
using System.IO;
using System.Text.Json;

namespace Me3Launcher.Services;

public class LauncherSettings
{
    public string? CustomMe3Path { get; set; }
    public string? Language { get; set; } // "ja" または "en"（null なら初回自動判定）
    public string? SkippedVersion { get; set; }     // スキップしたタグ名 (例: "v1.0.1")
    public bool DisableUpdateCheck { get; set; }    // 今後表示しないフラグ
}

public class AppConfigService
{
    private readonly string _configPath;
    public LauncherSettings Settings { get; private set; }

    public AppConfigService()
    {
        _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_settings.json");
        Settings = Load();
    }

    private LauncherSettings Load()
    {
        if (!File.Exists(_configPath)) return new LauncherSettings();
        try
        {
            var json = File.ReadAllText(_configPath);
            return JsonSerializer.Deserialize<LauncherSettings>(json) ?? new LauncherSettings();
        }
        catch
        {
            return new LauncherSettings();
        }
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }
}
