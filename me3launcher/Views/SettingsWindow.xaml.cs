using System;
using System.IO;
using System.Windows;
using Me3Launcher.Services;
using me3launcher.ViewModels;
using Microsoft.Win32;

namespace me3launcher.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
    }

    private static string? GetDownloadsFolder()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        return Directory.Exists(dir) ? dir : null;
    }

    private void SelectMe3_Click(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFileDialog
        {
            Title = loc["DialogSelectMe3Title"],
            Filter = loc["DialogMe3Filter"]
        };
        if (dialog.ShowDialog() == true)
        {
            _viewModel.UpdateCustomMe3Path(dialog.FileName);
        }
    }

    private void AddSharedFolder_Click(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFolderDialog
        {
            Title = loc["DialogSelectSharedFolderTitle"],
            InitialDirectory = GetDownloadsFolder(),
            Multiselect = true
        };
        if (dialog.ShowDialog() == true)
        {
            _viewModel.ImportSharedPaths(dialog.FolderNames);
        }
    }

    private void AddSharedDll_Click(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFileDialog
        {
            Title = loc["DialogSelectSharedDllTitle"],
            Filter = loc["DialogDllFilter"],
            InitialDirectory = GetDownloadsFolder(),
            Multiselect = true
        };
        if (dialog.ShowDialog() == true)
        {
            _viewModel.ImportSharedPaths(dialog.FileNames);
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            _viewModel.ImportSharedPaths(paths);
        }
    }
}
