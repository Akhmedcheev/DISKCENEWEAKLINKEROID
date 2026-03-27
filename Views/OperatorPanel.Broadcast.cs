using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnOpenBroadcast_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastWindow is not null)
        {
            _broadcastWindow.Close();
            return;
        }

        _broadcastWindow = new BroadcastWindow(_engine);
        _broadcastWindow.Closed += (_, _) =>
        {
            _broadcastWindow = null;
            RefreshSettingsState();
            AppendLog("Окно трансляции закрыто.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(_broadcastWindow, 960, 540);
        _broadcastWindow.Show();
        SyncBroadcastWindow();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Окно трансляции открыто на отдельном мониторе."
            : "Свободный монитор не найден. Трансляция открыта в preview.");
    }

    private void OpenAdditionalBroadcastWindow()
    {
        var screen = new BroadcastWindow(_engine);
        screen.Closed += (_, _) =>
        {
            _broadcastMirrors.Remove(screen);
            RefreshSettingsState();
            AppendLog("Дополнительное окно трансляции закрыто.");
        };

        var openedOnSecondMonitor = PositionStudioWindow(screen, 960, 540);
        _broadcastMirrors.Add(screen);
        screen.Show();
        SyncBroadcastWindow();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? "Дополнительное окно трансляции открыто на студийном мониторе."
            : "Свободный монитор не найден. Дополнительная трансляция открыта в preview.");
    }

    private void SyncBroadcastWindow()
    {
        var broadcastWindows = EnumerateBroadcastSyncTargets().ToArray();
        if (broadcastWindows.Length == 0)
        {
            return;
        }

        ApplyBroadcastGraphicsSettings();

        foreach (var screen in broadcastWindows)
        {
            SyncBroadcastWindowState(screen);
        }
    }

    private void ApplyBroadcastGraphicsSettings()
    {
        foreach (var screen in EnumerateBroadcastSyncTargets())
        {
            ApplyBroadcastGraphicsSettings(screen);
        }
    }

    private void ApplyBroadcastGraphicsSettings(BroadcastWindow screen)
    {
        screen.SetVisualStyle(_broadcastVisualStyle);
        screen.SetElementsMode(_broadcastElementMode);
        screen.SetForceRoundGraphics(_broadcastForceRoundGraphics);
        screen.SetBankOverlayVisible(_broadcastShowBankOverlay);
        screen.SetForceDuelOverlay(_broadcastForceDuelOverlay);
    }

    private void SyncBroadcastWindowState(BroadcastWindow screen)
    {
        screen.UpdateBankChain(_engine.BankChain);

        if (!_sessionStarted)
        {
            screen.UpdateRound(0);
            screen.UpdateBank(0, 0, 0);
            screen.UpdateTimer("0:00", -1);
            screen.UpdateCurrentPlayer(null);
            screen.ApplyState(GameState.Idle);
            screen.HandleCommand($"{GameCommands.Vote}|CLEAR");
            screen.HandleCommand($"{GameCommands.ClearElimination}");
            screen.HideLogo();
            return;
        }

        screen.UpdateRound(_engine.CurrentRound);
        screen.UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank, _engine.TotalBank);
        screen.UpdateTimer(
            _engine.CurrentState == GameState.FinalDuel ? "ДУЭЛЬ" : FormatAudienceTimer(),
            _engine.CurrentState == GameState.FinalDuel ? -1 : _roundSecondsRemaining);
        screen.UpdateCurrentPlayer(GetAudienceCurrentPlayer());
        screen.ApplyState(_engine.CurrentState);

        if (_currentQuestion is not null)
        {
            screen.HandleCommand($"{GameCommands.Question}|{EscapePipe(_currentQuestion.Text)}|{EscapePipe(_currentQuestion.Answer)}|{_questionNumber}");
        }

        screen.HandleCommand(BuildVotingBroadcastMessage());

        var finalists = _engine.Finalists.ToArray();
        if (finalists.Length == 2 && (_engine.CurrentState == GameState.FinalDuel || _broadcastForceDuelOverlay))
        {
            screen.ShowFinalDuel(finalists[0], finalists[1]);
            screen.UpdateFinalDuel();
        }
        else if (!_broadcastForceDuelOverlay)
        {
            screen.HideFinalDuel();
        }

        if (_engine.CurrentState == GameState.IntroOpening)
        {
            screen.ShowLogo();
        }
        else
        {
            screen.HideLogo();
        }
    }

    private void RefreshBroadcastGraphicsControls()
    {
        var commandStyle = (Style)FindResource("DirectorIconCommandButton");
        var activeCommandStyle = (Style)FindResource("DirectorIconCommandButtonActive");
        var roundGraphicsActive = !_broadcastShowBankOverlay && !_broadcastForceDuelOverlay;

        BtnBroadcastStyleClassic.Style = _broadcastVisualStyle == BroadcastVisualStyle.Classic ? activeCommandStyle : commandStyle;
        BtnBroadcastStylePremium.Style = _broadcastVisualStyle == BroadcastVisualStyle.Premium ? activeCommandStyle : commandStyle;
        BtnBroadcastElementsTimer.Style = roundGraphicsActive && _broadcastElementMode == BroadcastElementMode.TimerOnly ? activeCommandStyle : commandStyle;
        BtnBroadcastElementsChain.Style = roundGraphicsActive && _broadcastElementMode == BroadcastElementMode.ChainOnly ? activeCommandStyle : commandStyle;
        BtnBroadcastElementsBoth.Style = _broadcastForceRoundGraphics ? activeCommandStyle : commandStyle;
        BtnBroadcastOverlayBank.Style = _broadcastShowBankOverlay ? activeCommandStyle : commandStyle;
        BtnBroadcastOverlayDuel.Style = _broadcastForceDuelOverlay ? activeCommandStyle : commandStyle;

        var logoActive = _engine.CurrentState == GameState.IntroOpening;
        DirectorGraphicsLogoBorder.Background = logoActive
            ? new SolidColorBrush(Color.FromRgb(24, 39, 62))
            : new SolidColorBrush(Color.FromRgb(17, 24, 33));
        DirectorGraphicsLogoBorder.BorderBrush = logoActive
            ? new SolidColorBrush(Color.FromRgb(90, 119, 184))
            : new SolidColorBrush(Color.FromRgb(35, 45, 60));
    }

    private void BtnBroadcastStyleClassic_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastVisualStyle == BroadcastVisualStyle.Classic)
        {
            return;
        }

        _broadcastVisualStyle = BroadcastVisualStyle.Classic;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog("Трансляция: включён стиль Classic.");
    }

    private void BtnBroadcastStylePremium_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastVisualStyle == BroadcastVisualStyle.Premium)
        {
            return;
        }

        _broadcastVisualStyle = BroadcastVisualStyle.Premium;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog("Трансляция: включён стиль Premium.");
    }

    private void BtnBroadcastElementsTimer_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastElementMode == BroadcastElementMode.TimerOnly && !_broadcastShowBankOverlay && !_broadcastForceDuelOverlay)
        {
            return;
        }

        _broadcastElementMode = BroadcastElementMode.TimerOnly;
        _broadcastShowBankOverlay = false;
        _broadcastForceDuelOverlay = false;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog("Трансляция: включена графика раунда (только таймер).");
    }

    private void BtnBroadcastElementsChain_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastElementMode == BroadcastElementMode.ChainOnly && !_broadcastShowBankOverlay && !_broadcastForceDuelOverlay)
        {
            return;
        }

        _broadcastElementMode = BroadcastElementMode.ChainOnly;
        _broadcastShowBankOverlay = false;
        _broadcastForceDuelOverlay = false;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog("Трансляция: включена графика раунда (только цепочка).");
    }

    private void BtnBroadcastElementsBoth_Click(object sender, RoutedEventArgs e)
    {
        if (_broadcastForceRoundGraphics && !_broadcastShowBankOverlay && !_broadcastForceDuelOverlay)
        {
            return;
        }

        _broadcastElementMode = BroadcastElementMode.Both;
        _broadcastForceRoundGraphics = true;
        _broadcastShowBankOverlay = false;
        _broadcastForceDuelOverlay = false;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog("Трансляция: включена графика раунда (таймер и цепочка).");
    }

    private void BtnBroadcastOverlayBank_Click(object sender, RoutedEventArgs e)
    {
        _broadcastShowBankOverlay = !_broadcastShowBankOverlay;
        if (_broadcastShowBankOverlay)
        {
            _broadcastForceRoundGraphics = false;
            _broadcastForceDuelOverlay = false;
        }

        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();
        AppendLog(_broadcastShowBankOverlay
            ? "Трансляция: включена графика общего банка."
            : "Трансляция: графика общего банка отключена.");
    }

    private void BtnBroadcastOverlayDuel_Click(object sender, RoutedEventArgs e)
    {
        _broadcastForceDuelOverlay = !_broadcastForceDuelOverlay;
        if (_broadcastForceDuelOverlay)
        {
            _broadcastForceRoundGraphics = false;
            _broadcastShowBankOverlay = false;
        }

        ApplyBroadcastGraphicsSettings();
        SyncBroadcastWindow();
        RefreshBroadcastGraphicsControls();
        AppendLog(_broadcastForceDuelOverlay
            ? "Трансляция: включена графика финала."
            : "Трансляция: графика финала отключена.");
    }
}
