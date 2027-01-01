using System.Collections.Generic;

namespace Me3Launcher.Models;

public class ModInstance
{
    public string Id { get; set; } = string.Empty;           // フォルダ名として使用
    public string Name { get; set; } = "新規プロファイル";
    public string GameId { get; set; } = "eldenring";
    public string? SaveFile { get; set; }                    // 例: "ER0000_mod.sl2"
    public bool StartOnline { get; set; } = false;
    public List<ModItem> Mods { get; set; } = new();         // 管理下の全Mod（有効・無効両方含む）
}
