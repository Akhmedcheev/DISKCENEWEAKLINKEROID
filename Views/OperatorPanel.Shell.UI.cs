using System.Windows;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnNavSetup_Click(object sender, RoutedEventArgs e)
    {
        if (_isFinalWinnerSummaryActive)
        {
            TryLeaveFinalWinnerSummary();
            return;
        }

        OpenView("Setup");
    }

    private void BtnNavPlay_Click(object sender, RoutedEventArgs e) => OpenView("Play");

    private void BtnNavSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_currentView == "Settings")
        {
            OpenView(ResolveSettingsReturnView());
            return;
        }

        RefreshSettingsState();
        OpenView("Settings");
    }

    private void BtnNavEditor_Click(object sender, RoutedEventArgs e)
    {
        if (_questionRows.Count == 0)
        {
            LoadEditorRows();
        }
        else
        {
            ApplyQuestionFilter();
        }

        OpenView("Editor");
    }

    private void BtnLaunchHostScreen_Click(object sender, RoutedEventArgs e)
    {
        if (_hostScreen is not null)
        {
            if (!_hostScreen.IsVisible)
            {
                _hostScreen.Show();
            }

            if (_hostScreen.WindowState == WindowState.Minimized)
            {
                _hostScreen.WindowState = WindowState.Normal;
            }

            _hostScreen.Activate();
            SyncHostScreen();
            RefreshSettingsState();
            AppendLog("Экран ведущего активирован.");
            return;
        }

        _hostScreen = new HostScreenPremium();
        _hostScreen.Closed += (_, _) =>
        {
            _hostScreen = null;
            RefreshSettingsState();
            AppendLog("Экран ведущего закрыт.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(_hostScreen, 1024, 576);
        _hostScreen.Show();
        SyncHostScreen();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Экран ведущего открыт на отдельном мониторе."
            : "Свободный монитор не найден. Экран ведущего открыт в preview.");
    }

    private void OpenAdditionalHostScreen()
    {
        var screen = new HostScreenPremium();
        screen.Closed += (_, _) =>
        {
            _hostScreenMirrors.Remove(screen);
            RefreshSettingsState();
            AppendLog("Дополнительный экран ведущего закрыт.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(screen, 1024, 576);
        _hostScreenMirrors.Add(screen);
        screen.Show();
        SyncHostScreen();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Дополнительный экран ведущего открыт на студийном мониторе."
            : "Свободный монитор не найден. Дополнительный экран ведущего открыт в preview.");
    }

    private void OnEngineStateChanged(object? sender, StateChangedEventArgs e)
    {
        RefreshChrome();
        RefreshPlayState();

        if (e.CurrentState is GameState.Playing or GameState.RoundReady or GameState.RoundSummary or GameState.FinalDuel)
        {
            OpenView("Play");
        }

        if (e.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion)
        {
            RefreshAnalyticsData();
            OpenView("Analytics");
        }

        Broadcast($"{GameCommands.State}|{e.CurrentState}");
    }

    private void OnEngineBankChanged(object? sender, BankChangedEventArgs e)
    {
        RefreshPlayState();
        RefreshChrome();
        Broadcast($"{GameCommands.UpdateBank}|{e.CurrentChainIndex}|{e.RoundBank}");
        Broadcast($"{GameCommands.CurrentPlayer}|{e.CurrentPlayer}");
    }

    private void OnFinalDuelEnded(object? sender, FinalDuelEndedEventArgs e)
    {
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _isFinalWinnerSummaryActive = true;
        _selectedFinalStarter = null;
        _completedSessionWinnerName = e.WinnerName;
        _completedSessionWinnings = e.Winnings;
        _completedSessionReportExported = false;
        _currentQuestion = null;
        ClearDisplayedQuestionCache();
        Broadcast($"{GameCommands.Winner}|{e.WinnerName}|{e.Winnings}");
        _audioManager.Play("Assets/Audio/duel_winner.mp3", false, _musicVolume);
        AppendLog($"ПОБЕДИТЕЛЬ: {e.WinnerName} — {e.Winnings:N0} ₽".Replace(",", " "));
        ShowFooterSuccess($"{e.WinnerName} побеждает и забирает {e.Winnings:N0} ₽!".Replace(",", " "), "WIN");

        _sessionStarted = false;
        _rosterConfirmed = false;
        CancelPendingRoundStart();
        _roundTimer.Stop();
        _votingTimer.Stop();
        AppendLog("Сессия завершена. Setup разблокирован для новой игры.");
        RefreshChrome();
        RefreshSetupState();
        RefreshPlayState();
        OpenView("Play");
    }

    private void OnMaxBankReached(object? sender, EventArgs e)
    {
        _audioManager.Play("Assets/Audio/Full_Bank_End.mp3", false, _musicVolume);
        AppendLog($"Достигнут полный банк раунда ({_engine.MaxRoundBank:N0} ₽).".Replace(",", " "));
        if (_engine.CurrentState == GameState.Playing)
        {
            CompleteRoundAndShowSummary();
        }
    }
}
