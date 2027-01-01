using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Me3Launcher.Models;
using Me3Launcher.Services;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System;
using System.Threading.Tasks;

namespace me3launcher.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly InstanceManager _instanceManager;
    private readonly AppConfigService _configService;
    private readonly Me3Service _me3Service;

    public ObservableCollection<ModItem> SharedMods { get; } = new();

    [ObservableProperty]
    private ModItem? _selectedSharedMod;

    [ObservableProperty]
    private string _me3PathText;

    public List<LanguageOption> AvailableLanguages => LocalizationService.Instance.AvailableLanguages;

    [ObservableProperty]
    private LanguageOption _selectedLanguage;

    partial void OnSelectedLanguageChanged(LanguageOption value)
    {
        if (value == null) return;
        _configService.Settings.Language = value.Code;
        _configService.Save();
        LocalizationService.Instance.LoadLanguage(value.Code);
    }

    public SettingsViewModel(InstanceManager instanceManager, AppConfigService configService, Me3Service me3Service)
    {
        _instanceManager = instanceManager;
        _configService = configService;
        _me3Service = me3Service;

        _me3PathText = _me3Service.Me3ExecutablePath ?? LocalizationService.Instance["StatusMe3NotSet"];
        _selectedLanguage = AvailableLanguages.FirstOrDefault(l => l.Code == LocalizationService.Instance.CurrentLanguage)
                            ?? AvailableLanguages[0];
        RefreshSharedMods();
    }

    public void RefreshSharedMods()
    {
        SharedMods.Clear();
        foreach (var item in _instanceManager.GetSharedMods())
        {
            SharedMods.Add(item);
        }
    }

    public void ImportSharedPaths(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try { _instanceManager.ImportToSharedMods(path); }
            catch { }
        }
        RefreshSharedMods();
    }

    [RelayCommand]
    private void RemoveSelectedSharedMod()
    {
        if (SelectedSharedMod == null) return;
        _instanceManager.DeleteSharedMod(SelectedSharedMod);
        RefreshSharedMods();
    }

    public void UpdateCustomMe3Path(string path)
    {
        _configService.Settings.CustomMe3Path = path;
        _configService.Save();
        _me3Service.DetectMe3(path);
        Me3PathText = _me3Service.Me3ExecutablePath ?? LocalizationService.Instance["StatusMe3NotSet"];
    }
    // 「自動確認を有効にする」チェックボックス用（内部の DisableUpdateCheck を反転して扱う）
    public bool IsAutoUpdateEnabled
    {
        get => !_configService.Settings.DisableUpdateCheck;
        set
        {
            if (_configService.Settings.DisableUpdateCheck == value)
            {
                _configService.Settings.DisableUpdateCheck = !value;
                // 有効に戻したときはスキップ済みバージョンもリセットする
                if (value) _configService.Settings.SkippedVersion = null;
                _configService.Save();
                OnPropertyChanged();
            }
        }
    }

    [RelayCommand]
    private async Task CheckUpdateNowAsync()
    {
        var loc = LocalizationService.Instance;
        var updateService = new UpdateService();
        // 手動確認時は「スキップ済み」「通知オフ」を無視して強制チェック
        var info = await updateService.CheckForUpdatesAsync(_configService.Settings, ignoreUserPreferences: true);

        if (info != null)
        {
            var win = new Views.UpdateWindow(info, updateService, _configService)
            {
                Owner = Application.Current.MainWindow
            };
            win.ShowDialog();
            // ダイアログ内で「今後表示しない」がチェックされた場合に画面の表示を同期
            OnPropertyChanged(nameof(IsAutoUpdateEnabled));
        }
        else
        {
            var cur = UpdateService.GetCurrentVersion();
            var verStr = $"{cur.Major}.{cur.Minor}.{Math.Max(0, cur.Build)}.{Math.Max(0, cur.Revision)}";
            MessageBox.Show(loc.Format("DialogNoUpdateBody", verStr), loc["DialogNoUpdateTitle"], MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}