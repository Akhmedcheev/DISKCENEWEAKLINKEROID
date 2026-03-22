using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace WeakestLink;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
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
