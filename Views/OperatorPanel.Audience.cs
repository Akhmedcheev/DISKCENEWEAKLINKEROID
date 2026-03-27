using System.Windows;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnOpenAudience_Click(object sender, RoutedEventArgs e)
    {
        if (_audienceScreen is not null)
        {
            _audienceScreen.Close();
            return;
        }

        _audienceScreen = new AudienceScreen(_engine);
        _audienceScreen.Closed += (_, _) =>
        {
            _audienceScreen = null;
            RefreshSettingsState();
            AppendLog("Студийный экран статистики закрыт.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(_audienceScreen, 960, 540);
        _audienceScreen.Show();
        SyncAudienceScreen();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Студийный экран статистики открыт на отдельном мониторе."
            : "Свободный монитор не найден. Студийная статистика открыта в preview.");
    }

    private void OpenAdditionalAudienceScreen()
    {
        var screen = new AudienceScreen(_engine);
        screen.Closed += (_, _) =>
        {
            _audienceMirrors.Remove(screen);
            RefreshSettingsState();
            AppendLog("Дополнительный студийный экран статистики закрыт.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(screen, 960, 540);
        _audienceMirrors.Add(screen);
        screen.Show();
        SyncAudienceScreen();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Дополнительный студийный экран статистики открыт на отдельном мониторе."
            : "Свободный монитор не найден. Дополнительная студийная статистика открыта в preview.");
    }

    private void SyncAudienceScreen()
    {
        var audienceScreens = EnumerateAudienceScreens().ToArray();
        if (audienceScreens.Length == 0)
        {
            return;
        }

        foreach (var screen in audienceScreens)
        {
            screen.UpdateBankChain(_engine.BankChain);

            if (!_sessionStarted)
            {
                screen.UpdateRound(0);
                screen.UpdateBank(0, 0);
                screen.UpdateTimer("0:00", -1);
                screen.UpdateCurrentPlayer(null);
                screen.ApplyState(GameState.Idle);
                screen.HandleCommand($"{GameCommands.Vote}|CLEAR");
                screen.HandleCommand($"{GameCommands.ClearElimination}");
                continue;
            }

            screen.UpdateRound(_engine.CurrentRound);
            screen.UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank);
            screen.UpdateTimer(FormatAudienceTimer(), _roundSecondsRemaining);
            screen.UpdateCurrentPlayer(GetAudienceCurrentPlayer());
            screen.ApplyState(_engine.CurrentState);
            screen.HandleCommand(BuildVotingBroadcastMessage());

            if (_engine.CurrentState == GameState.FinalDuel)
            {
                var finalists = _engine.Finalists.ToArray();
                if (finalists.Length == 2)
                {
                    screen.ShowFinalDuel(finalists[0], finalists[1]);
                    screen.UpdateFinalDuel();
                }
            }
        }
    }

    private string FormatAudienceTimer()
    {
        var clamped = Math.Max(_roundSecondsRemaining, 0);
        return $"{clamped / 60}:{clamped % 60:00}";
    }

    private string? GetAudienceCurrentPlayer()
    {
        return _engine.CurrentState == GameState.FinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _engine.CurrentPlayer;
    }
}
