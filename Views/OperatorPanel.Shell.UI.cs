using System.Windows;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnNavSetup_Click(object sender, RoutedEventArgs e) => OpenView("Setup");

    private void BtnNavPlay_Click(object sender, RoutedEventArgs e) => OpenView("Play");

    private void BtnNavSettings_Click(object sender, RoutedEventArgs e)
    {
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
        if (_hostScreen is null)
        {
            _hostScreen = new HostScreenPremium();
            _hostScreen.Closed += (_, _) =>
            {
                _hostScreen = null;
                RefreshSettingsState();
            };
            _hostScreen.Show();
        }
        else
        {
            _hostScreen.Activate();
        }

        SyncHostScreen();
        RefreshSettingsState();
    }

    private void OnEngineStateChanged(object? sender, StateChangedEventArgs e)
    {
        RefreshChrome();
        RefreshPlayState();

        if (e.CurrentState is GameState.Playing or GameState.RoundReady or GameState.FinalDuel)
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
        Broadcast($"{GameCommands.Winner}|{e.WinnerName}|{e.Winnings}");
        _audioManager.Play("Assets/Audio/victory.mp3", false, _musicVolume);
        AppendLog($"ПОБЕДИТЕЛЬ: {e.WinnerName} — {e.Winnings:N0} ₽".Replace(",", " "));

        MessageBox.Show(
            this,
            $"{e.WinnerName} побеждает и забирает {e.Winnings:N0} ₽!".Replace(",", " "),
            "Финальная дуэль",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        _sessionStarted = false;
        _roundTimer.Stop();
        _votingTimer.Stop();
        RefreshChrome();
        RefreshSetupState();
        RefreshPlayState();
        OpenView("Setup");
    }

    private void OnMaxBankReached(object? sender, EventArgs e)
    {
        _audioManager.PlaySfx("Assets/Audio/full_bank.mp3", _sfxVolume);
        AppendLog("Достигнут полный банк раунда (50 000 ₽).");
        if (_engine.CurrentState == GameState.Playing)
        {
            CompleteRoundAndOpenAnalytics();
        }
    }
}
