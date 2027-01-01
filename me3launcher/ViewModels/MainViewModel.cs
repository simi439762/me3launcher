using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Me3Launcher.Models;
using Me3Launcher.Services;
using me3launcher.Views;

namespace me3launcher.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly InstanceManager _instanceManager;
    private readonly Me3Service _me3Service;
    private readonly AppConfigService _configService;

    private readonly List<InstanceCardViewModel> _allInstances = new();
    public ObservableCollection<InstanceCardViewModel> Instances { get; } = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private InstanceCardViewModel? _selectedInstance;

    [ObservableProperty]
    private string _me3StatusText = "me3 確認中...";

    public bool HasSelection => SelectedInstance != null;

    public MainViewModel(InstanceManager instanceManager, Me3Service me3Service, AppConfigService configService)
    {
        _instanceManager = instanceManager;
        _me3Service = me3Service;
        _configService = configService;
        RefreshInstances();
        UpdateMe3Status();
    }

    public void UpdateMe3Status()
    {
        var loc = LocalizationService.Instance;
        Me3StatusText = string.IsNullOrEmpty(_me3Service.Me3ExecutablePath)
            ? loc["StatusMe3NotSet"]
            : loc.Format("StatusMe3Path", _me3Service.Me3ExecutablePath);
    }

    public void RefreshInstances()
    {
        _allInstances.Clear();
        foreach (var inst in _instanceManager.LoadAllInstances())
        {
            _allInstances.Add(new InstanceCardViewModel(inst));
        }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var currentId = SelectedInstance?.Instance.Id;
        var keyword = SearchText?.Trim() ?? string.Empty;

        Instances.Clear();
        var filtered = string.IsNullOrEmpty(keyword)
            ? _allInstances
            : _allInstances.Where(x =>
                x.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                x.GameDisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        foreach (var item in filtered)
        {
            Instances.Add(item);
        }

        if (currentId != null)
            SelectedInstance = Instances.FirstOrDefault(x => x.Instance.Id == currentId);
        if (SelectedInstance == null && Instances.Count > 0)
            SelectedInstance = Instances[0];
    }

    [RelayCommand]
    private void CreateInstance()
    {
        var initialName = _instanceManager.GenerateUniqueInstanceName("NewInstance");

        var newInstance = new ModInstance
        {
            Id = string.Empty,
            Name = initialName,
            GameId = "eldenring",
            SaveFile = null,
            StartOnline = false
        };

        var editorVm = new InstanceEditViewModel(newInstance, _instanceManager);
        var editorWindow = new InstanceEditWindow(editorVm) { Owner = Application.Current.MainWindow };
        if (editorWindow.ShowDialog() == true)
        {
            RefreshInstances();
            SelectedInstance = Instances.FirstOrDefault(x => x.Instance.Id == newInstance.Id);
        }
        else
        {
            _instanceManager.DeleteInstance(newInstance.Id);
        }
    }

    [RelayCommand]
    private void EditSelectedInstance()
    {
        if (SelectedInstance == null) return;

        var editorVm = new InstanceEditViewModel(SelectedInstance.Instance, _instanceManager);
        var editorWindow = new InstanceEditWindow(editorVm) { Owner = Application.Current.MainWindow };
        if (editorWindow.ShowDialog() == true)
        {
            RefreshInstances();
        }
    }

    [RelayCommand]
    private void DeleteSelectedInstance()
    {
        if (SelectedInstance == null) return;

        var target = SelectedInstance.Instance;
        var loc = LocalizationService.Instance;
        var res = MessageBox.Show(
            loc.Format("DialogDeleteConfirm", target.Name),
            loc["DialogDeleteTitle"],
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (res == MessageBoxResult.Yes)
        {
            _instanceManager.DeleteInstance(target.Id);
            RefreshInstances();
        }
    }

    [RelayCommand]
    private void LaunchSelectedInstance()
    {
        if (SelectedInstance == null) return;

        try
        {
            var me3File = _instanceManager.GetMe3FilePath(SelectedInstance.Instance.Id);
            _me3Service.LaunchProfile(me3File);
        }
        catch (Exception ex)
        {
            var loc = LocalizationService.Instance;
            MessageBox.Show(loc.Format("DialogLaunchErrorBody", ex.Message), loc["DialogLaunchErrorTitle"], MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }



    [RelayCommand]
    private void OpenInstanceFolder()
    {
        if (SelectedInstance == null) return;
        var dir = _instanceManager.GetInstanceDirectory(SelectedInstance.Instance.Id);
        System.Diagnostics.Process.Start("explorer.exe", dir);
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settingsVm = new SettingsViewModel(_instanceManager, _configService, _me3Service);
        var settingsWindow = new SettingsWindow(settingsVm) { Owner = Application.Current.MainWindow };
        settingsWindow.ShowDialog();
        UpdateMe3Status();
        RefreshInstances();
    }
}
