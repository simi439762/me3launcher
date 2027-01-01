using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Me3Launcher.Models;
using Me3Launcher.Services;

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
}
