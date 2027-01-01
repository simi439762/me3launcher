using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Me3Launcher.Services;

public record LanguageOption(string Code, string DisplayName);

public class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    private readonly string _localesDir;
    private Dictionary<string, string> _currentStrings = new();
    private string _currentLanguage = "en";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CurrentLanguage => _currentLanguage;

    public List<LanguageOption> AvailableLanguages { get; } = new()
    {
        new("ja", "日本語 (Japanese)"),
        new("en", "English (英語)")
    };

    private LocalizationService()
    {
        _localesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "locales");
        Directory.CreateDirectory(_localesDir);
        EnsureDefaultLocaleFiles();
    }

    /// <summary>
    /// 初回起動時はOSの表示言語が日本語なら "ja"、それ以外なら "en" を選択して初期化します。
    /// </summary>
    public void Initialize(AppConfigService configService)
    {
        var lang = configService.Settings.Language;
        if (string.IsNullOrWhiteSpace(lang))
        {
            var uiLang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            lang = uiLang.Equals("ja", StringComparison.OrdinalIgnoreCase) ? "ja" : "en";
            configService.Settings.Language = lang;
            configService.Save();
        }
        LoadLanguage(lang);
    }

    public void LoadLanguage(string langCode)
    {
        var filePath = Path.Combine(_localesDir, $"{langCode}.json");
        if (!File.Exists(filePath))
        {
            langCode = "en";
            filePath = Path.Combine(_localesDir, "en.json");
        }

        try
        {
            var json = File.ReadAllText(filePath);
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (dict != null)
            {
                _currentStrings = dict;
                _currentLanguage = langCode;
                // XAML上のすべての {Binding [Key]} を一斉更新
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            }
        }
        catch { }
    }

    // XAML から {Binding [Key], Source={x:Static svc:LocalizationService.Instance}} で参照
    public string this[string key] =>
        _currentStrings.TryGetValue(key, out var val) ? val : $"[{key}]";

    // C# コードから書式付き文字列（{0} など）を取得
    public string Format(string key, params object[] args)
    {
        var template = this[key];
        try { return string.Format(template, args); }
        catch { return template; }
    }

    private void EnsureDefaultLocaleFiles()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // 起動するたびに最新の標準辞書（ja.json / en.json）で上書き再生成する
        var jaPath = Path.Combine(_localesDir, "ja.json");
        File.WriteAllText(jaPath, JsonSerializer.Serialize(GetJapaneseDefaults(), options));

        var enPath = Path.Combine(_localesDir, "en.json");
        File.WriteAllText(enPath, JsonSerializer.Serialize(GetEnglishDefaults(), options));
    }


    private static Dictionary<string, string> GetJapaneseDefaults() => new()
    {
        ["AppTitle"] = "me3 Launcher",
        ["BtnAddInstance"] = "+ インスタンス追加",
        ["BtnSettings"] = "⚙ 設定（共通Mod管理）",
        ["TooltipSearch"] = "構成名やゲーム名で絞り込み",
        ["StatusMe3Checking"] = "me3 確認中...",
        ["StatusMe3NotSet"] = "me3: 未設定",
        ["StatusMe3Path"] = "me3: {0}",
        ["LabelUnselected"] = "未選択",
        ["BtnLaunch"] = "▶ プレイ（起動）",
        ["BtnEditInstance"] = "構成を編集（Mod / 優先度）",
        ["BtnOpenFolder"] = "フォルダを開く",
        ["BtnDeleteInstance"] = "🗑 起動構成を削除",
        ["MenuCreateInstance"] = "+ 新規起動構成を作成",
        ["MenuSettings"] = "⚙ 設定（共通Mod管理）",
        ["MenuLaunch"] = "▶ プレイ（起動）",
        ["MenuEdit"] = "構成を編集",
        ["MenuOpenFolder"] = "フォルダを開く",
        ["MenuDelete"] = "削除",
        ["CardModCount"] = "有効 Mod: {0} / {1}",

        ["EditWindowTitle"] = "起動構成の編集",
        ["LabelInstanceName"] = "構成名（プロファイル名）",
        ["LabelTargetGame"] = "対象ゲーム",
        ["LabelSaveFile"] = "専用セーブファイル名（任意 / 空欄時は構成名を使用）",
        ["CheckStartOnline"] = "オンラインモードで起動する（start_online）",
        ["LabelAddFromShared"] = "共通 Mod から追加:",
        ["BtnAddSelectedShared"] = "+ 選択した共通Modを追加",
        ["LabelInstalledMods"] = "導入済み Mod 一覧（チェックで有効化 / 上にあるほど高優先度）",
        ["TooltipMoveUp"] = "優先度を上げる",
        ["TooltipMoveDown"] = "優先度を下げる",
        ["TooltipRemoveMod"] = "一覧から削除",
        ["BtnAddZipDll"] = "+ ZIP / DLL を追加",
        ["BtnAddFolder"] = "+ Modフォルダを追加",
        ["HintDragDrop"] = "※ ZIP / フォルダ / DLL のドラッグ＆ドロップ対応",
        ["BtnSaveClose"] = "保存して閉じる",
        ["BtnCancel"] = "キャンセル",

        ["SettingsWindowTitle"] = "ランチャー設定 - 共通 Mod & 言語設定",
        ["LabelLanguage"] = "表示言語 / Language",
        ["LabelCurrentMe3Path"] = "現在の me3.exe パス",
        ["BtnSelectMe3"] = "me3.exe を選択...",
        ["LabelSharedModsTitle"] = "共通 Mod ライブラリ（ランチャー内蔵フォルダ）",
        ["LabelSharedModsDesc"] = "ここに登録した Mod は、各起動構成の編集画面「共通 Mod から追加」から選んで導入できます。",
        ["BtnRegisterFolder"] = "+ Modフォルダを登録",
        ["BtnRegisterDll"] = "+ DLLファイルを登録",
        ["BtnRemoveSharedMod"] = "選択した共通Modを削除",
        ["BtnClose"] = "閉じる",

        ["DialogMe3NotFoundTitle"] = "me3 未検出",
        ["DialogMe3NotFoundBody"] = "Mod Engine 3 (me3) のインストールが見つかりませんでした。\n\n・[はい]：最新の me3 インストーラーを自動ダウンロードして導入する\n・[いいえ]：すでに導入済みのポータブル版 me3.exe を手動で選択する\n・[キャンセル]：後で設定する",
        ["DialogCompleteTitle"] = "完了",
        ["DialogMe3Installed"] = "me3 のインストールと検出が完了しました。",
        ["DialogErrorTitle"] = "エラー",
        ["DialogMe3InstallFailed"] = "自動インストールに失敗しました。手動で me3.exe を選択してください。",
        ["DialogSelectMe3Title"] = "ポータブル版などの me3.exe を選択してください",
        ["DialogMe3Filter"] = "me3 実行ファイル (me3.exe)|me3.exe|すべてのファイル (*.*)|*.*",
        ["DialogDeleteTitle"] = "起動構成の削除",
        ["DialogDeleteConfirm"] = "起動構成「{0}」を削除しますか？\n（この構成専用のModフォルダ・設定ファイルも削除されます）",
        ["DialogLaunchErrorTitle"] = "起動エラー",
        ["DialogLaunchErrorBody"] = "起動に失敗しました:\n{0}",
        ["DialogSelectArchiveTitle"] = "追加する Mod ファイル（ZIP または DLL）を選択してください",
        ["DialogArchiveFilter"] = "Mod ファイル (*.zip;*.dll)|*.zip;*.dll|ZIP アーカイブ (*.zip)|*.zip|DLL ファイル (*.dll)|*.dll",
        ["DialogSelectModFolderTitle"] = "追加する Mod フォルダを選択してください",
        ["DialogSelectSharedFolderTitle"] = "共通ライブラリに登録する Mod フォルダを選択",
        ["DialogSelectSharedDllTitle"] = "共通ライブラリに登録する DLL ファイルを選択",
        ["DialogDllFilter"] = "DLL ファイル (*.dll)|*.dll",
        ["UpdateWindowTitle"] = "アップデートの通知",
        ["UpdateHeader"] = "新しいバージョン（{0}）が利用可能です！",
        ["UpdateSubHeader"] = "現在のバージョン: v{0}  →  最新バージョン: {1}",
        ["CheckDontShowUpdateAgain"] = "今後アップデート通知を表示しない",
        ["BtnUpdateRestart"] = "アップデートして再起動",
        ["BtnSkipVersion"] = "このバージョンをスキップ",
        ["BtnUpdateClose"] = "閉じる",
        ["StatusDownloadingUpdate"] = "アップデートをダウンロード中...",
        ["LabelUpdateSettings"] = "アップデート設定",
        ["CheckEnableAutoUpdate"] = "起動時にアップデートを自動確認する",
        ["BtnCheckUpdateNow"] = "今すぐアップデートを確認",
        ["DialogNoUpdateTitle"] = "アップデート確認",
        ["DialogNoUpdateBody"] = "お使いのランチャーは最新バージョンです（現在のバージョン: v{0}）。",
    };

    private static Dictionary<string, string> GetEnglishDefaults() => new()
    {
        ["AppTitle"] = "me3 Launcher",
        ["BtnAddInstance"] = "+ Add Instance",
        ["BtnSettings"] = "⚙ Settings (Shared Mods)",
        ["TooltipSearch"] = "Filter by profile or game name",
        ["StatusMe3Checking"] = "Checking me3...",
        ["StatusMe3NotSet"] = "me3: Not configured",
        ["StatusMe3Path"] = "me3: {0}",
        ["LabelUnselected"] = "None Selected",
        ["BtnLaunch"] = "▶ Play (Launch)",
        ["BtnEditInstance"] = "Edit Instance (Mods / Priority)",
        ["BtnOpenFolder"] = "Open Folder",
        ["BtnDeleteInstance"] = "🗑 Delete Instance",
        ["MenuCreateInstance"] = "+ Create New Instance",
        ["MenuSettings"] = "⚙ Settings (Shared Mods)",
        ["MenuLaunch"] = "▶ Play (Launch)",
        ["MenuEdit"] = "Edit Instance",
        ["MenuOpenFolder"] = "Open Folder",
        ["MenuDelete"] = "Delete",
        ["CardModCount"] = "Active Mods: {0} / {1}",

        ["EditWindowTitle"] = "Edit Launch Instance",
        ["LabelInstanceName"] = "Instance Name (Profile Name)",
        ["LabelTargetGame"] = "Target Game",
        ["LabelSaveFile"] = "Custom Save File (Optional / Uses instance name if blank)",
        ["CheckStartOnline"] = "Start in Online Mode (start_online)",
        ["LabelAddFromShared"] = "Add from Shared Mods:",
        ["BtnAddSelectedShared"] = "+ Add Selected Mod",
        ["LabelInstalledMods"] = "Installed Mods (Check to enable / Higher = Higher Priority)",
        ["TooltipMoveUp"] = "Move Priority Up",
        ["TooltipMoveDown"] = "Move Priority Down",
        ["TooltipRemoveMod"] = "Remove from List",
        ["BtnAddZipDll"] = "+ Add ZIP / DLL",
        ["BtnAddFolder"] = "+ Add Mod Folder",
        ["HintDragDrop"] = "* Drag & drop ZIP / Folder / DLL supported",
        ["BtnSaveClose"] = "Save & Close",
        ["BtnCancel"] = "Cancel",

        ["SettingsWindowTitle"] = "Launcher Settings - Shared Mods & Language",
        ["LabelLanguage"] = "Language / 表示言語",
        ["LabelCurrentMe3Path"] = "Current me3.exe Path",
        ["BtnSelectMe3"] = "Browse me3.exe...",
        ["LabelSharedModsTitle"] = "Shared Mod Library (Built-in Folder)",
        ["LabelSharedModsDesc"] = "Mods registered here can be added to any instance via 'Add from Shared Mods' in the editor.",
        ["BtnRegisterFolder"] = "+ Register Mod Folder",
        ["BtnRegisterDll"] = "+ Register DLL File",
        ["BtnRemoveSharedMod"] = "Remove Selected Mod",
        ["BtnClose"] = "Close",

        ["DialogMe3NotFoundTitle"] = "me3 Not Found",
        ["DialogMe3NotFoundBody"] = "Mod Engine 3 (me3) installation was not detected.\n\n- [Yes]: Automatically download and run the latest me3 installer\n- [No]: Manually select an existing portable me3.exe\n- [Cancel]: Configure later",
        ["DialogCompleteTitle"] = "Complete",
        ["DialogMe3Installed"] = "me3 installation and detection completed.",
        ["DialogErrorTitle"] = "Error",
        ["DialogMe3InstallFailed"] = "Automatic installation failed. Please select me3.exe manually.",
        ["DialogSelectMe3Title"] = "Select portable me3.exe",
        ["DialogMe3Filter"] = "me3 Executable (me3.exe)|me3.exe|All Files (.)|.",
        ["DialogDeleteTitle"] = "Delete Instance",
        ["DialogDeleteConfirm"] = "Are you sure you want to delete instance '{0}'?\n(All dedicated mod folders and config files for this instance will also be deleted.)",
        ["DialogLaunchErrorTitle"] = "Launch Error",
        ["DialogLaunchErrorBody"] = "Failed to launch:\n{0}",
        ["DialogSelectArchiveTitle"] = "Select Mod Files (ZIP or DLL)",
        ["DialogArchiveFilter"] = "Mod Files (.zip;.dll)|.zip;.dll|ZIP Archives (.zip)|.zip|DLL Files (.dll)|.dll",
        ["DialogSelectModFolderTitle"] = "Select Mod Folders to Add",
        ["DialogSelectSharedFolderTitle"] = "Select Mod Folders for Shared Library",
        ["DialogSelectSharedDllTitle"] = "Select DLL Files for Shared Library",
        ["DialogDllFilter"] = "DLL Files (.dll)|.dll",
        ["UpdateWindowTitle"] = "Software Update Available",
        ["UpdateHeader"] = "A new version ({0}) is available!",
        ["UpdateSubHeader"] = "Current version: v{0}  ->  Latest version: {1}",
        ["CheckDontShowUpdateAgain"] = "Do not show update notifications again",
        ["BtnUpdateRestart"] = "Update & Restart",
        ["BtnSkipVersion"] = "Skip This Version",
        ["BtnUpdateClose"] = "Close",
        ["StatusDownloadingUpdate"] = "Downloading update...",
        ["LabelUpdateSettings"] = "Update Settings",
        ["CheckEnableAutoUpdate"] = "Automatically check for updates on startup",
        ["BtnCheckUpdateNow"] = "Check for Updates Now",
        ["DialogNoUpdateTitle"] = "Update Check",
        ["DialogNoUpdateBody"] = "You are using the latest version (Current: v{0}).",

    };
}