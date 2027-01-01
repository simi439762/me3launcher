using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace me3launcher;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogAndShowError(e.Exception);
        e.Handled = true; // アプリの即死を防止
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogAndShowError(ex);
        }
    }

    private static void LogAndShowError(Exception ex)
    {
        try
        {
            var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\n{ex}\n\n");
        }
        catch { }

        MessageBox.Show(
            $"予期しないエラーが発生しました（詳細は crash.log に保存されました）:\n\n{ex.Message}",
            "エラー",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
