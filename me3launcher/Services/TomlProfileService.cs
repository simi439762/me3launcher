using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Me3Launcher.Models;
using Tomlyn;
using Tomlyn.Model;

namespace Me3Launcher.Services;

public class TomlProfileService
{
    /// <summary>
    /// ModInstance の設定と有効な Mod リスト（優先度順）を .me3 ファイルとして書き出します。
    /// </summary>
    public void SaveMe3Profile(ModInstance instance, string me3FilePath)
    {
        var root = new TomlTable
        {
            ["profileVersion"] = "v1",
            ["start_online"] = instance.StartOnline
        };

        if (!string.IsNullOrWhiteSpace(instance.SaveFile))
        {
            root["savefile"] = instance.SaveFile.Trim();
        }

        // 対応ゲームの書き込み
        var supportsArray = new TomlTableArray
        {
            new TomlTable { ["game"] = instance.GameId }
        };
        root["supports"] = supportsArray;

        // 有効なパッケージMod（優先度順）
        var enabledPackages = instance.Mods
            .Where(m => m.IsEnabled && m.Type == ModType.Package)
            .OrderBy(m => m.Priority)
            .ToList();

        if (enabledPackages.Count > 0)
        {
            var packagesArray = new TomlTableArray();
            foreach (var pkg in enabledPackages)
            {
                packagesArray.Add(new TomlTable { ["path"] = NormalizePath(pkg.RelativePath) });
            }
            root["packages"] = packagesArray;
        }

        // 有効なネイティブDLL（優先度順）
        var enabledNatives = instance.Mods
            .Where(m => m.IsEnabled && m.Type == ModType.Native)
            .OrderBy(m => m.Priority)
            .ToList();

        if (enabledNatives.Count > 0)
        {
            var nativesArray = new TomlTableArray();
            foreach (var native in enabledNatives)
            {
                nativesArray.Add(new TomlTable { ["path"] = NormalizePath(native.RelativePath) });
            }
            root["natives"] = nativesArray;
        }

        // 最新版 Tomlyn の TomlSerializer を使用して文字列化
        var tomlText = TomlSerializer.Serialize(root);
        Directory.CreateDirectory(Path.GetDirectoryName(me3FilePath)!);
        File.WriteAllText(me3FilePath, tomlText);
    }

    /// <summary>
    /// 既存の .me3 ファイルを読み込み、有効な Mod パス一覧などを復元します。
    /// </summary>
    public void LoadFromMe3File(ModInstance instance, string me3FilePath)
    {
        if (!File.Exists(me3FilePath)) return;

        var tomlText = File.ReadAllText(me3FilePath);
        // 最新版 Tomlyn の TomlSerializer を使用して読み込み
        var model = TomlSerializer.Deserialize<TomlTable>(tomlText);
        if (model == null) return;

        if (model.TryGetValue("start_online", out var onlineObj) && onlineObj is bool startOnline)
            instance.StartOnline = startOnline;

        if (model.TryGetValue("savefile", out var saveObj) && saveObj is string saveFile)
            instance.SaveFile = saveFile;

        if (model.TryGetValue("supports", out var supportsObj) && supportsObj is TomlTableArray supports && supports.Count > 0)
        {
            if (supports[0].TryGetValue("game", out var gameObj) && gameObj is string gameId)
                instance.GameId = gameId;
        }

        // 有効リストの順序を復元するための辞書
        var activeOrder = new List<(string Path, ModType Type)>();

        if (model.TryGetValue("packages", out var pkgObj) && pkgObj is TomlTableArray packages)
        {
            foreach (var item in packages)
            {
                if (item.TryGetValue("path", out var p) && p is string path)
                    activeOrder.Add((NormalizePath(path), ModType.Package));
            }
        }

        if (model.TryGetValue("natives", out var natObj) && natObj is TomlTableArray natives)
        {
            foreach (var item in natives)
            {
                if (item.TryGetValue("path", out var p) && p is string path)
                    activeOrder.Add((NormalizePath(path), ModType.Native));
            }
        }

        // 既存Modリストに有効状態と優先度を反映
        foreach (var mod in instance.Mods)
        {
            var normPath = NormalizePath(mod.RelativePath);
            var index = activeOrder.FindIndex(x => x.Path.Equals(normPath, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                mod.IsEnabled = true;
                mod.Priority = index;
            }
            else
            {
                mod.IsEnabled = false;
                mod.Priority = int.MaxValue;
            }
        }
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}
