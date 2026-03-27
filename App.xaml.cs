using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using WeakestLink.Core;
using WeakestLink.Core.Services;
using WeakestLink.Views;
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

        if (!TryCloseRunningInstances())
        {
            Shutdown();
            return;
        }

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

    private static bool TryCloseRunningInstances()
    {
        var runningInstances = FindRunningInstances();
        if (runningInstances.Count == 0)
        {
            return true;
        }

        var detectedMessage = runningInstances.Count == 1
            ? "Обнаружена уже работающая копия Weakest Link."
            : $"Обнаружено уже работающих копий Weakest Link: {runningInstances.Count}.";
        var message =
            $"{detectedMessage} " +
            "Завершить её и продолжить запуск?\n\n" +
            "Внимание: текущая сессия и открытые окна в уже запущенной программе будут принудительно закрыты.";

        var shouldTerminate = ObsidianMessageBox.Confirm(
            owner: null,
            message,
            "Weakest Link",
            "Завершить и запустить",
            "Отмена");

        if (!shouldTerminate)
        {
            DisposeProcesses(runningInstances);
            return false;
        }

        var failedProcesses = TerminateProcesses(runningInstances);
        if (failedProcesses.Count == 0)
        {
            return true;
        }

        var failedList = string.Join(", ", failedProcesses.Select(process => process.Id.ToString()));
        ObsidianMessageBox.Warn(
            owner: null,
            $"Не удалось завершить все копии Weakest Link (PID: {failedList}). Закройте их вручную и попробуйте снова.",
            "Weakest Link");

        DisposeProcesses(failedProcesses);
        return false;
    }

    private static List<Process> FindRunningInstances()
    {
        using var currentProcess = Process.GetCurrentProcess();
        var currentPath = NormalizeProcessPath(TryGetProcessPath(currentProcess));
        var sameNameProcesses = Process.GetProcessesByName(currentProcess.ProcessName)
            .Where(process => process.Id != currentProcess.Id)
            .ToList();

        if (string.IsNullOrWhiteSpace(currentPath))
        {
            return sameNameProcesses;
        }

        var matchingProcesses = new List<Process>();
        foreach (var process in sameNameProcesses)
        {
            var candidatePath = NormalizeProcessPath(TryGetProcessPath(process));
            if (string.Equals(candidatePath, currentPath, StringComparison.OrdinalIgnoreCase))
            {
                matchingProcesses.Add(process);
            }
            else
            {
                process.Dispose();
            }
        }

        return matchingProcesses;
    }

    private static List<Process> TerminateProcesses(IEnumerable<Process> processes)
    {
        var failedProcesses = new List<Process>();

        foreach (var process in processes)
        {
            try
            {
                if (process.HasExited)
                {
                    process.Dispose();
                    continue;
                }

                process.Kill(entireProcessTree: true);
                if (process.WaitForExit(8000))
                {
                    process.Dispose();
                    continue;
                }
            }
            catch
            {
            }

            failedProcesses.Add(process);
        }

        return failedProcesses;
    }

    private static void DisposeProcesses(IEnumerable<Process> processes)
    {
        foreach (var process in processes)
        {
            process.Dispose();
        }
    }

    private static string? TryGetProcessPath(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    private static string? NormalizeProcessPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(path);
        }
        catch
        {
            return path;
        }
    }
}
