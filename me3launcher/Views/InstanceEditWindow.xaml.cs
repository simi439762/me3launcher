using System;
using System.IO;
using System.Windows;
using Me3Launcher.Services;
using me3launcher.ViewModels;
using Microsoft.Win32;

namespace me3launcher.Views;

public partial class InstanceEditWindow : Window
{
    private readonly InstanceEditViewModel _viewModel;

    public InstanceEditWindow(InstanceEditViewModel viewModel)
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

    private void AddFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFolderDialog
        {
            Title = loc["DialogSelectModFolderTitle"],
            InitialDirectory = GetDownloadsFolder(),
            Multiselect = true
        };
        if (dialog.ShowDialog() == true)
        {
            _viewModel.ImportPaths(dialog.FolderNames);
        }
    }

    private void AddArchiveOrDllButton_Click(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFileDialog
        {
            Title = loc["DialogSelectArchiveTitle"],
            Filter = loc["DialogArchiveFilter"],
            InitialDirectory = GetDownloadsFolder(),
            Multiselect = true
        };
        if (dialog.ShowDialog() == true)
        {
            _viewModel.ImportPaths(dialog.FileNames);
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            _viewModel.ImportPaths(paths);
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SaveChanges();
        DialogResult = true;
        Close();
    }
}
