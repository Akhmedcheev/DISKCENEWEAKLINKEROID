using System.Windows;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnOpenAudience_Click(object sender, RoutedEventArgs e)
    {
        if (_audienceScreen is null)
        {
            _audienceScreen = new AudienceScreen(_engine);
            _audienceScreen.Closed += (_, _) =>
            {
                _audienceScreen = null;
                RefreshSettingsState();
                AppendLog("Экран зрителей закрыт.");
            };

            _audienceScreen.Show();
            SyncAudienceScreen();
            RefreshSettingsState();
            AppendLog("Экран зрителей открыт.");
            return;
        }

        _audienceScreen.Close();
    }

    private void SyncAudienceScreen()
    {
        if (_audienceScreen is null)
        {
            return;
        }

        if (!_sessionStarted)
        {
            _audienceScreen.UpdateRound(0);
            _audienceScreen.UpdateBank(0, 0);
            _audienceScreen.UpdateTimer("0:00", -1);
            _audienceScreen.UpdateCurrentPlayer(null);
            _audienceScreen.ApplyState(GameState.Idle);
            return;
        }

        _audienceScreen.UpdateRound(_engine.CurrentRound);
        _audienceScreen.UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank);
        _audienceScreen.UpdateTimer(FormatAudienceTimer(), _roundSecondsRemaining);
        _audienceScreen.UpdateCurrentPlayer(GetAudienceCurrentPlayer());
        _audienceScreen.ApplyState(_engine.CurrentState);

        if (_engine.CurrentState == GameState.FinalDuel)
        {
            var finalists = _engine.Finalists.ToArray();
            if (finalists.Length == 2)
            {
                _audienceScreen.ShowFinalDuel(finalists[0], finalists[1]);
                _audienceScreen.UpdateFinalDuel();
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
