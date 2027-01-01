namespace Me3Launcher.Models;

public enum ModType
{
    Package, // 通常のModフォルダ ([[packages]])
    Native   // DLLファイル ([[natives]])
}

public class ModItem
{
    public string Name { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty; // プロファイルフォルダからの相対パス
    public ModType Type { get; set; } = ModType.Package;
    public bool IsEnabled { get; set; }
    public int Priority { get; set; } // 数値が小さいほど優先度が高い（リストの上位）
}
