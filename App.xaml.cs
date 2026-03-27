using System.IO;
using System.Windows;
using System.Windows.Threading;
using WeakestLink.Core;
using WeakestLink.Core.Services;
using WeakestLink.Views.Styles;

namespace WeakestLink;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        ThemeManager.ApplySkin(Resources, ThemeManager.DefaultSkin);
        DatabaseService.Initialize(Path.Combine(AppContext.BaseDirectory, Constants.DatabaseFile));
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DatabaseService.Close();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(AppContext.BaseDirectory, "error_log.txt"),
                $"{DateTime.Now:O} {e.Exception}\n");
        }
        catch
        {
        }

        MessageBox.Show(
            "Произошла необработанная ошибка. Подробности записаны в error_log.txt. Приложение будет закрыто.",
            "Weakest Link",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
