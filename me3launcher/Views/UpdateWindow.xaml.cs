using System;
using System.Windows;
using Me3Launcher.Services;

namespace me3launcher.Views;

public partial class UpdateWindow : Window
{
    private readonly UpdateReleaseInfo _release;
    private readonly UpdateService _updateService;
    private readonly AppConfigService _configService;

    public UpdateWindow(UpdateReleaseInfo release, UpdateService updateService, AppConfigService configService)
    {
        InitializeComponent();
        _release = release;
        _updateService = updateService;
        _configService = configService;

        var loc = LocalizationService.Instance;
        var currentVer = UpdateService.GetCurrentVersion();
        var currentVerStr = $"{currentVer.Major}.{currentVer.Minor}.{Math.Max(0, currentVer.Build)}";

        HeaderText.Text = loc.Format("UpdateHeader", release.TagName);
        SubHeaderText.Text = loc.Format("UpdateSubHeader", currentVerStr, release.TagName);
        ReleaseNotesText.Text = string.IsNullOrWhiteSpace(release.Body) ? "(No release notes)" : release.Body;
    }

    private void SaveDontShowPreference()
    {
        if (DontShowAgainCheckBox.IsChecked == true)
        {
            _configService.Settings.DisableUpdateCheck = true;
            _configService.Save();
        }
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        SaveDontShowPreference();

        UpdateButton.IsEnabled = false;
        SkipButton.IsEnabled = false;
        CloseButton.IsEnabled = false;
        UpdateButton.Content = LocalizationService.Instance["StatusDownloadingUpdate"];

        try
        {
            await _updateService.DownloadAndInstallAsync(_release);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, LocalizationService.Instance["DialogErrorTitle"], MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateButton.IsEnabled = true;
            SkipButton.IsEnabled = true;
            CloseButton.IsEnabled = true;
            UpdateButton.Content = LocalizationService.Instance["BtnUpdateRestart"];
        }
    }

    private void SkipButton_Click(object sender, RoutedEventArgs e)
    {
        _configService.Settings.SkippedVersion = _release.TagName;
        SaveDontShowPreference();
        _configService.Save();
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        SaveDontShowPreference();
        Close();
    }
}
