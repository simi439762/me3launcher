using System.Windows;
using Me3Launcher.Services;
using me3launcher.ViewModels;
using Microsoft.Win32;

namespace me3launcher;

public partial class MainWindow : Window
{
    private readonly AppConfigService _configService;
    private readonly Me3Service _me3Service;
    private readonly InstanceManager _instanceManager;
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        _configService = new AppConfigService();
        LocalizationService.Instance.Initialize(_configService);

        InitializeComponent();

        _me3Service = new Me3Service();
        var tomlService = new TomlProfileService();
        _instanceManager = new InstanceManager(tomlService);

        _viewModel = new MainViewModel(_instanceManager, _me3Service, _configService);
        DataContext = _viewModel;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (!_me3Service.DetectMe3(_configService.Settings.CustomMe3Path))
        {
            var result = MessageBox.Show(
                loc["DialogMe3NotFoundBody"],
                loc["DialogMe3NotFoundTitle"],
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                bool installed = await _me3Service.DownloadAndRunInstallerAsync();
                if (installed)
                    MessageBox.Show(loc["DialogMe3Installed"], loc["DialogCompleteTitle"], MessageBoxButton.OK, MessageBoxImage.Information);
                else
                    MessageBox.Show(loc["DialogMe3InstallFailed"], loc["DialogErrorTitle"], MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (result == MessageBoxResult.No)
            {
                PromptSelectPortableMe3();
                var updateService = new UpdateService();
                var updateInfo = await updateService.CheckForUpdatesAsync(_configService.Settings);
                if (updateInfo != null)
                {
                    var updateWin = new me3launcher.Views.UpdateWindow(updateInfo, updateService, _configService)
                    {
                        Owner = this
                    };
                    updateWin.ShowDialog();
                }

            }
        }

        _viewModel.UpdateMe3Status();
    }

    private void SelectMe3Path_Click(object sender, RoutedEventArgs e)
    {
        PromptSelectPortableMe3();
        _viewModel.UpdateMe3Status();
    }

    private void PromptSelectPortableMe3()
    {
        var loc = LocalizationService.Instance;
        var dialog = new OpenFileDialog
        {
            Title = loc["DialogSelectMe3Title"],
            Filter = loc["DialogMe3Filter"]
        };

        if (dialog.ShowDialog() == true)
        {
            _configService.Settings.CustomMe3Path = dialog.FileName;
            _configService.Save();
            _me3Service.DetectMe3(dialog.FileName);
        }
    }

    private void InstanceListBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var dep = e.OriginalSource as DependencyObject;
        while (dep != null && dep is not System.Windows.Controls.ListBoxItem)
        {
            dep = System.Windows.Media.VisualTreeHelper.GetParent(dep);
        }

        if (dep is System.Windows.Controls.ListBoxItem && _viewModel.SelectedInstance != null)
        {
            _viewModel.LaunchSelectedInstanceCommand.Execute(null);
        }
    }
}
