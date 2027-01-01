using Me3Launcher.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Tomlyn;
using Tomlyn.Model;

namespace Me3Launcher.Services;

public class InstanceManager
{
    private readonly string _instancesRootDir;
    private readonly string _sharedModsRootDir;
    private readonly TomlProfileService _tomlService;

    public InstanceManager(TomlProfileService tomlService)
    {
        _tomlService = tomlService;
        _instancesRootDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Instances");
        _sharedModsRootDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SharedMods");

        Directory.CreateDirectory(_instancesRootDir);
        Directory.CreateDirectory(Path.Combine(_sharedModsRootDir, "mods"));
        Directory.CreateDirectory(Path.Combine(_sharedModsRootDir, "natives"));
    }

    public string GetInstanceDirectory(string instanceId) => Path.Combine(_instancesRootDir, instanceId);
    public string GetMe3FilePath(string instanceId) => Path.Combine(GetInstanceDirectory(instanceId), "profile.me3");
    private string GetMetaFilePath(string instanceId) => Path.Combine(GetInstanceDirectory(instanceId), "instance.json");
    public string SharedModsDirectory => _sharedModsRootDir;

    /// <summary>
    /// 構成名からWindowsのフォルダ名に使えない文字をスキップ（除外）した文字列を生成します。
    /// </summary>
    public static string SanitizeFolderName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return "NewInstance";

        var invalidChars = Path.GetInvalidFileNameChars();
        var filtered = new string(rawName.Where(c => !invalidChars.Contains(c)).ToArray()).Trim().TrimEnd('.', ' ');
        return string.IsNullOrWhiteSpace(filtered) ? "NewInstance" : filtered;
    }

    /// <summary>
    /// 既存フォルダと重複しない一意なフォルダ名（Instance.Id）を生成します。
    /// </summary>
    public string GenerateUniqueFolderId(string desiredName, string? currentFolderId = null)
    {
        var baseFolder = SanitizeFolderName(desiredName);

        if (!string.IsNullOrEmpty(currentFolderId) &&
            baseFolder.Equals(currentFolderId, StringComparison.OrdinalIgnoreCase))
            return currentFolderId;

        if (!Directory.Exists(GetInstanceDirectory(baseFolder)))
            return baseFolder;

        int counter = 1;
        while (true)
        {
            var candidate = $"{baseFolder}{counter}";
            if (!string.IsNullOrEmpty(currentFolderId) &&
                candidate.Equals(currentFolderId, StringComparison.OrdinalIgnoreCase))
                return currentFolderId;
            if (!Directory.Exists(GetInstanceDirectory(candidate)))
                return candidate;
            counter++;
        }
    }

    public List<ModInstance> LoadAllInstances()
    {
        Directory.CreateDirectory(_instancesRootDir);
        var list = new List<ModInstance>();
        foreach (var dir in Directory.GetDirectories(_instancesRootDir))
        {
            var metaPath = Path.Combine(dir, "instance.json");
            if (!File.Exists(metaPath)) continue;

            var json = File.ReadAllText(metaPath);
            var instance = JsonSerializer.Deserialize<ModInstance>(json);
            if (instance != null)
            {
                instance.Id = Path.GetFileName(dir);
                var me3Path = GetMe3FilePath(instance.Id);
                _tomlService.LoadFromMe3File(instance, me3Path);
                list.Add(instance);
            }
        }
        return list;
    }

    public void SaveInstance(ModInstance instance)
    {
        var targetFolderId = GenerateUniqueFolderId(instance.Name, instance.Id);

        // 既存フォルダがあり、フォルダ名が変わる場合のみリネーム
        if (!string.IsNullOrEmpty(instance.Id) &&
            !instance.Id.Equals(targetFolderId, StringComparison.Ordinal))
        {
            var oldDir = GetInstanceDirectory(instance.Id);
            var newDir = GetInstanceDirectory(targetFolderId);

            if (Directory.Exists(oldDir))
            {
                try
                {
                    // 大文字・小文字のみの変更（例: test -> Test）に対応するため一時フォルダを経由
                    if (oldDir.Equals(newDir, StringComparison.OrdinalIgnoreCase))
                    {
                        var tempDir = oldDir + "_tmp_" + Guid.NewGuid().ToString("N")[..4];
                        Directory.Move(oldDir, tempDir);
                        Directory.Move(tempDir, newDir);
                    }
                    else if (!Directory.Exists(newDir))
                    {
                        Directory.Move(oldDir, newDir);
                    }
                }
                catch
                {
                    // エクスプローラー等でフォルダがロックされている場合は、無理にリネームせず元のフォルダIDを維持する
                    targetFolderId = instance.Id;
                }
            }
        }

        instance.Id = targetFolderId;

        var dir = GetInstanceDirectory(instance.Id);
        Directory.CreateDirectory(Path.Combine(dir, "mods"));
        Directory.CreateDirectory(Path.Combine(dir, "natives"));

        var json = JsonSerializer.Serialize(instance, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(GetMetaFilePath(instance.Id), json);

        _tomlService.SaveMe3Profile(instance, GetMe3FilePath(instance.Id));
    }

    public void DeleteInstance(string instanceId)
    {
        // 空文字やルートフォルダ自体の誤削除を絶対に防ぐ安全チェック
        if (string.IsNullOrWhiteSpace(instanceId)) return;
        var dir = Path.GetFullPath(GetInstanceDirectory(instanceId));
        var root = Path.GetFullPath(_instancesRootDir);

        if (dir.Equals(root, StringComparison.OrdinalIgnoreCase) || !dir.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return;

        if (Directory.Exists(dir))
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// インスタンス内のコピー済み Mod フォルダまたは DLL ファイルを物理削除します。
    /// </summary>
    public void DeleteInstanceModFiles(string instanceId, ModItem modItem)
    {
        var instanceDir = GetInstanceDirectory(instanceId);
        var fullPath = Path.Combine(instanceDir, modItem.RelativePath.Replace('/', Path.DirectorySeparatorChar));

        if (modItem.Type == ModType.Native && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        else if (modItem.Type == ModType.Package && Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, recursive: true);
        }
    }

    /// <summary>
    /// ランチャー側の共通 Mod フォルダ（SharedMods）に Mod を取り込みます。
    /// </summary>
    public void ImportToSharedMods(string sourcePath)
    {
        var name = Path.GetFileName(sourcePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        if (File.Exists(sourcePath) && sourcePath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            var destPath = Path.Combine(_sharedModsRootDir, "natives", name);
            File.Copy(sourcePath, destPath, overwrite: true);
        }
        else if (Directory.Exists(sourcePath))
        {
            var destDir = Path.Combine(_sharedModsRootDir, "mods", name);
            CopyDirectory(sourcePath, destDir);
        }
        else
        {
            throw new ArgumentException("有効なフォルダまたはDLLファイルではありません。");
        }
    }

    /// <summary>
    /// 共通 Mod フォルダ内の Mod を削除します。
    /// </summary>
    public void DeleteSharedMod(ModItem sharedItem)
    {
        var fullPath = Path.Combine(_sharedModsRootDir, sharedItem.RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (sharedItem.Type == ModType.Native && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        else if (sharedItem.Type == ModType.Package && Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, recursive: true);
        }
    }

    /// <summary>
    /// 共通 Mod フォルダに登録されているすべての Mod 一覧を取得します。
    /// </summary>
    public List<ModItem> GetSharedMods()
    {
        var list = new List<ModItem>();
        var modsDir = Path.Combine(_sharedModsRootDir, "mods");
        var nativesDir = Path.Combine(_sharedModsRootDir, "natives");

        if (Directory.Exists(modsDir))
        {
            foreach (var dir in Directory.GetDirectories(modsDir))
            {
                var name = Path.GetFileName(dir);
                list.Add(new ModItem
                {
                    Name = name,
                    RelativePath = $"mods/{name}",
                    Type = ModType.Package,
                    IsEnabled = true
                });
            }
        }

        if (Directory.Exists(nativesDir))
        {
            foreach (var file in Directory.GetFiles(nativesDir, "*.dll"))
            {
                var fileName = Path.GetFileName(file);
                list.Add(new ModItem
                {
                    Name = Path.GetFileNameWithoutExtension(fileName),
                    RelativePath = $"natives/{fileName}",
                    Type = ModType.Native,
                    IsEnabled = true
                });
            }
        }

        return list;
    }

    /// <summary>
    /// 共通 Mod フォルダ内の指定 Mod を、対象の起動構成へコピーして追加します。
    /// </summary>
    public List<ModItem> CopySharedModToInstance(ModInstance instance, ModItem sharedItem)
    {
        var sourceFullPath = Path.Combine(_sharedModsRootDir, sharedItem.RelativePath.Replace('/', Path.DirectorySeparatorChar));
        return ImportLocalMod(instance, sourceFullPath);
    }


    /// <summary>
    /// 外部の Mod フォルダ、DLL ファイル、または ZIP アーカイブを起動構成へ取り込みます。
    /// ZIP 内に .me3 プロファイルが含まれている場合は、その構成を丸ごと移植します。
    /// </summary>
    public List<ModItem> ImportLocalMod(ModInstance instance, string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(instance.Id))
        {
            instance.Id = GenerateUniqueFolderId(instance.Name);
        }

        // 1. ZIP アーカイブの場合
        if (File.Exists(sourcePath) && sourcePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return ImportZipArchive(instance, sourcePath);
        }

        var instanceDir = GetInstanceDirectory(instance.Id);
        var name = Path.GetFileName(sourcePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        // 2. DLL ファイルの場合
        if (File.Exists(sourcePath) && sourcePath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            var destPath = Path.Combine(instanceDir, "natives", name);
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(sourcePath, destPath, overwrite: true);

            var relPath = $"natives/{name}";
            var existing = instance.Mods.FirstOrDefault(m => m.RelativePath.Equals(relPath, StringComparison.OrdinalIgnoreCase));
            if (existing != null) return new List<ModItem> { existing };

            var item = new ModItem
            {
                Name = Path.GetFileNameWithoutExtension(name),
                RelativePath = relPath,
                Type = ModType.Native,
                IsEnabled = true,
                Priority = instance.Mods.Count
            };
            instance.Mods.Add(item);
            return new List<ModItem> { item };
        }
        // 3. フォルダの場合
        else if (Directory.Exists(sourcePath))
        {
            var destDir = Path.Combine(instanceDir, "mods", name);
            CopyDirectory(sourcePath, destDir);

            var relPath = $"mods/{name}";
            var existing = instance.Mods.FirstOrDefault(m => m.RelativePath.Equals(relPath, StringComparison.OrdinalIgnoreCase));
            if (existing != null) return new List<ModItem> { existing };

            var item = new ModItem
            {
                Name = name,
                RelativePath = relPath,
                Type = ModType.Package,
                IsEnabled = true,
                Priority = instance.Mods.Count
            };
            instance.Mods.Add(item);
            return new List<ModItem> { item };
        }

        throw new ArgumentException("指定されたパスは有効なフォルダ、ZIP、またはDLLファイルではありません。");
    }

    private List<ModItem> ImportZipArchive(ModInstance instance, string zipPath)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "Me3Launcher_Zip", Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(workDir);

        try
        {
            ZipFile.ExtractToDirectory(zipPath, workDir);

            // 解凍フォルダ内に .me3 ファイルが含まれているかチェック
            var me3Files = Directory.GetFiles(workDir, "*.me3", SearchOption.AllDirectories);
            if (me3Files.Length > 0)
            {
                return ImportMe3ProfileDirectoryToInstance(instance, me3Files[0]);
            }

            // .me3 が含まれていない通常の Mod ZIP の場合
            var actualRoot = FindActualModRoot(workDir);
            var modFolderName = Path.GetFileNameWithoutExtension(zipPath);

            var topDirs = Directory.GetDirectories(workDir);
            var topFiles = Directory.GetFiles(workDir);
            if (topDirs.Length == 1 && topFiles.Length == 0)
            {
                modFolderName = Path.GetFileName(topDirs[0]);
            }

            var stagedDir = Path.Combine(workDir, "_staged", SanitizeFolderName(modFolderName));
            CopyDirectory(actualRoot, stagedDir);
            return ImportLocalMod(instance, stagedDir);
        }
        finally
        {
            try { Directory.Delete(workDir, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// 解凍された .me3 プロファイルのディレクトリ一式を現在の起動構成へ丸ごとコピーし、
    /// ルールに則って構成名・セーブファイル名・Mod一覧を反映します。
    /// </summary>
    private List<ModItem> ImportMe3ProfileDirectoryToInstance(ModInstance instance, string me3FilePath)
    {
        var sourceProfileDir = Path.GetDirectoryName(me3FilePath)!;
        var profileBaseName = Path.GetFileNameWithoutExtension(me3FilePath);
        var tomlText = File.ReadAllText(me3FilePath);
        var model = TomlSerializer.Deserialize<TomlTable>(tomlText)
            ?? throw new InvalidDataException(".me3 プロファイルの解析に失敗しました。");

        // 1. .me3 が入っていたフォルダの中身を丸ごと起動構成ディレクトリへコピー（元の .me3 自体は profile.me3 に統合するため除外）
        var instanceDir = GetInstanceDirectory(instance.Id);
        Directory.CreateDirectory(instanceDir);
        CopyDirectoryExcludingMe3(sourceProfileDir, instanceDir);

        // 2. 構成名がデフォルト ("NewInstance...") のままなら .me3 のファイル名を採用
        if (instance.Name.StartsWith("NewInstance", StringComparison.OrdinalIgnoreCase))
        {
            instance.Name = GenerateUniqueInstanceName(profileBaseName, instance.Id);
        }

        // 3. ゲーム種別・オンライン設定・セーブファイル名を引き継ぎ（セーブファイル名は重複回避ルールを適用）
        if (model.TryGetValue("supports", out var supportsObj) && supportsObj is TomlTableArray supports && supports.Count > 0)
        {
            if (supports[0].TryGetValue("game", out var g) && g is string gameId && !string.IsNullOrWhiteSpace(gameId))
                instance.GameId = gameId.Trim().ToLowerInvariant();
        }

        if (model.TryGetValue("start_online", out var onlineObj) && onlineObj is bool startOnline)
            instance.StartOnline = startOnline;

        string? rawSave = model.TryGetValue("savefile", out var saveObj) && saveObj is string s ? s : null;
        instance.SaveFile = GenerateUniqueSaveFileName(rawSave, instance.Name, instance.Id);

        // 4. .me3 に定義されている [[packages]] と [[natives]] を優先度順に ModItem として登録
        var importedItems = new List<ModItem>();
        int basePriority = instance.Mods.Count;

        if (model.TryGetValue("packages", out var pkgObj) && pkgObj is TomlTableArray packages)
        {
            foreach (var item in packages)
            {
                if (item.TryGetValue("path", out var p) && p is string relPath && !string.IsNullOrWhiteSpace(relPath))
                {
                    var normRel = relPath.Replace('\\', '/').TrimEnd('/');
                    var modName = Path.GetFileName(normRel);
                    var existing = instance.Mods.FirstOrDefault(m => m.RelativePath.Equals(normRel, StringComparison.OrdinalIgnoreCase));
                    if (existing == null)
                    {
                        var modItem = new ModItem
                        {
                            Name = modName,
                            RelativePath = normRel,
                            Type = ModType.Package,
                            IsEnabled = true,
                            Priority = basePriority++
                        };
                        instance.Mods.Add(modItem);
                        importedItems.Add(modItem);
                    }
                }
            }
        }

        if (model.TryGetValue("natives", out var natObj) && natObj is TomlTableArray natives)
        {
            foreach (var item in natives)
            {
                if (item.TryGetValue("path", out var p) && p is string relPath && !string.IsNullOrWhiteSpace(relPath))
                {
                    var normRel = relPath.Replace('\\', '/');
                    var modName = Path.GetFileNameWithoutExtension(normRel);
                    var existing = instance.Mods.FirstOrDefault(m => m.RelativePath.Equals(normRel, StringComparison.OrdinalIgnoreCase));
                    if (existing == null)
                    {
                        var modItem = new ModItem
                        {
                            Name = modName,
                            RelativePath = normRel,
                            Type = ModType.Native,
                            IsEnabled = true,
                            Priority = basePriority++
                        };
                        instance.Mods.Add(modItem);
                        importedItems.Add(modItem);
                    }
                }
            }
        }

        return importedItems;
    }

    private static string FindActualModRoot(string extractDir)
    {
        var current = extractDir;
        while (true)
        {
            var dirs = Directory.GetDirectories(current);
            var files = Directory.GetFiles(current);
            if (dirs.Length == 1 && files.Length == 0)
                current = dirs[0];
            else
                return current;
        }
    }

    private static void CopyDirectoryExcludingMe3(string sourceDir, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            if (file.EndsWith(".me3", StringComparison.OrdinalIgnoreCase)) continue;
            File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), overwrite: true);
        }
        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            CopyDirectoryExcludingMe3(dir, Path.Combine(destinationDir, Path.GetFileName(dir)));
        }
    }

    /// <summary>
    /// 既存の全起動構成と重複しない一意な「構成名」を生成します（例: NewInstance, NewInstance1, NewInstance2...）。
    /// </summary>
    public string GenerateUniqueInstanceName(string baseName, string? excludeInstanceId = null)
    {
        var cleanBase = string.IsNullOrWhiteSpace(baseName) ? "NewInstance" : baseName.Trim();
        var existingNames = LoadAllInstances()
            .Where(i => i.Id != excludeInstanceId)
            .Select(i => i.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!existingNames.Contains(cleanBase))
            return cleanBase;

        int counter = 1;
        while (true)
        {
            var candidate = $"{cleanBase}{counter}";
            if (!existingNames.Contains(candidate))
                return candidate;
            counter++;
        }
    }

    /// <summary>
    /// 全起動構成の中で重複しない一意な「セーブファイル名」を生成します（例: NewInstance.sl2, NewInstance1.sl2...）。
    /// </summary>
    public string GenerateUniqueSaveFileName(string? desiredSaveFile, string fallbackBaseName, string? excludeInstanceId = null)
    {
        var raw = string.IsNullOrWhiteSpace(desiredSaveFile) ? fallbackBaseName : desiredSaveFile.Trim();
        if (string.IsNullOrWhiteSpace(raw))
            raw = "NewInstance";

        // 拡張子がない場合は .sl2 を補完
        var ext = Path.GetExtension(raw);
        var baseNameWithoutExt = string.IsNullOrEmpty(ext) ? raw : Path.GetFileNameWithoutExtension(raw);
        if (string.IsNullOrEmpty(ext))
            ext = ".sl2";

        var existingSaves = LoadAllInstances()
            .Where(i => i.Id != excludeInstanceId && !string.IsNullOrWhiteSpace(i.SaveFile))
            .Select(i => i.SaveFile!.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var firstCandidate = $"{baseNameWithoutExt}{ext}";
        if (!existingSaves.Contains(firstCandidate))
            return firstCandidate;

        int counter = 1;
        while (true)
        {
            var candidate = $"{baseNameWithoutExt}{counter}{ext}";
            if (!existingSaves.Contains(candidate))
                return candidate;
            counter++;
        }
    }

    private static void CopyDirectory(string sourceDir, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            File.Copy(file, Path.Combine(destinationDir, Path.GetFileName(file)), overwrite: true);
        }
        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            CopyDirectory(dir, Path.Combine(destinationDir, Path.GetFileName(dir)));
        }
    }
}
