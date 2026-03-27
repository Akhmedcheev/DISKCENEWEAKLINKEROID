using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeakestLink.Core.Models;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private bool _skipIntro;
    private bool _soundEvents = true;
    private bool _inlineVotingCollectionVariant;
    private double _musicVolume = 0.8;
    private double _sfxVolume = 1.0;
    private string _currentLang = "RU";

    private void BtnLangRu_Click(object sender, RoutedEventArgs e)
    {
        _currentLang = "RU";
        RefreshLanguageButtons();
        AppendLog("Язык интерфейса: RU");
        SaveOperatorSettings();
    }

    private void BtnLangEn_Click(object sender, RoutedEventArgs e)
    {
        _currentLang = "EN";
        RefreshLanguageButtons();
        AppendLog("Язык интерфейса: EN");
        SaveOperatorSettings();
    }

    private void RefreshLanguageButtons()
    {
        var isRussian = string.Equals(_currentLang, "RU", StringComparison.OrdinalIgnoreCase);
        BtnLangEn.Style = (Style)FindResource("AccentButton");
        BtnLangRu.Style = (Style)FindResource("GhostButton");

        if (isRussian)
        {
            BtnLangRu.Style = (Style)FindResource("AccentButton");
            BtnLangEn.Style = (Style)FindResource("GhostButton");
        }
    }

    private void ChkSkipIntro_Click(object sender, RoutedEventArgs e)
    {
        _skipIntro = ChkSkipIntro.IsChecked == true;
        AppendLog(_skipIntro ? "Вступление будет пропущено." : "Вступление включено.");
        SaveOperatorSettings();
    }

    private void ChkSoundEvents_Click(object sender, RoutedEventArgs e)
    {
        _soundEvents = ChkSoundEvents.IsChecked == true;
        AppendLog(_soundEvents ? "Озвучка событий включена." : "Озвучка событий выключена.");
        SaveOperatorSettings();
    }

    private void ChkInlineVotingCollectionVariant_Click(object sender, RoutedEventArgs e)
    {
        _inlineVotingCollectionVariant = ChkInlineVotingCollectionVariant.IsChecked == true;
        // Legacy: popup/inline toggle removed — votes are now collected via VotingMatrixGrid
        RefreshAnalyticsData();
        RefreshAnalyticsState();
        SaveOperatorSettings();
    }

    private void SliderMusicVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _musicVolume = e.NewValue / 100.0;
        if (TxtMusicVolumeValue is not null)
        {
            TxtMusicVolumeValue.Text = ((int)e.NewValue).ToString();
        }

        if (!_isApplyingOperatorSettings && _isOperatorSettingsReady)
        {
            _audioManager.SetMusicVolume(_musicVolume);
            SaveOperatorSettings();
        }
    }

    private void SliderSfxVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _sfxVolume = e.NewValue / 100.0;
        if (TxtSfxVolumeValue is not null)
        {
            TxtSfxVolumeValue.Text = ((int)e.NewValue).ToString();
        }

        if (!_isApplyingOperatorSettings && _isOperatorSettingsReady)
        {
            _audioManager.SetSfxVolume(_sfxVolume);
            SaveOperatorSettings();
        }
    }

    private void BtnChromaKey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string hex })
        {
            return;
        }

        Broadcast($"{GameCommands.Chromakey}|{hex}");
        TxtChromaStatus.Text = $"Хромакей: {hex}";
        AppendLog($"Хромакей установлен: {hex}");
    }

    private void BtnResetPin_Click(object sender, RoutedEventArgs e)
    {
        TxtPinCode.Text = "0000";
        ApplyOperatorPanelPin(pushToSidePanel: true);
        AppendLog("PIN-код сброшен на 0000.");
        SaveOperatorSettings();
    }

    private void HandleSidePanelSettingChanged(string settingName, object? value)
    {
        switch (settingName)
        {
            case "Pin":
                var pin = value?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(pin))
                {
                    pin = "0000";
                }

                TxtPinCode.Text = pin;
                _webRemote.Pin = pin;
                PushSettingsToSidePanel();
                AppendLog($"Смена PIN пульта: {pin}");
                SaveOperatorSettings();
                return;

            case "NetshAccess" when value is true:
                RunNetshUrlAcl();
                return;

            case "ApplyPreset" when int.TryParse(value?.ToString(), out var presetId):
                ApplyGamePreset(presetId);
                return;
        }
    }

    private void PushSettingsToSidePanel()
    {
        ForEachPanel(panel => panel.RefreshWebRemote(_remoteUrl, _webRemote.IsLocalhostOnly, _webRemote.Pin));
    }

    private void ApplyOperatorPanelPin(bool pushToSidePanel = true, bool logChange = false)
    {
        var pin = NormalizeOperatorPin(TxtPinCode?.Text);

        _webRemote.Pin = pin;
        if (pushToSidePanel)
        {
            PushSettingsToSidePanel();
        }

        if (logChange)
        {
            AppendLog($"Смена PIN пульта: {pin}");
        }
    }

    private void ApplyOperatorSettings(OperatorPanelSettings settings)
    {
        _isApplyingOperatorSettings = true;

        try
        {
            _skipIntro = settings.SkipIntro;
            _soundEvents = settings.SoundEvents;
            _inlineVotingCollectionVariant = settings.InlineVotingCollectionVariant;
            _musicVolume = Math.Clamp(settings.MusicVolume, 0, 1);
            _sfxVolume = Math.Clamp(settings.SfxVolume, 0, 1);
            _currentLang = NormalizeOperatorLanguage(settings.CurrentLanguage);

            ChkSkipIntro.IsChecked = _skipIntro;
            ChkSoundEvents.IsChecked = _soundEvents;
            ChkInlineVotingCollectionVariant.IsChecked = _inlineVotingCollectionVariant;
            SliderMusicVolume.Value = Math.Round(_musicVolume * 100);
            SliderSfxVolume.Value = Math.Round(_sfxVolume * 100);
            TxtMusicVolumeValue.Text = ((int)Math.Round(_musicVolume * 100)).ToString();
            TxtSfxVolumeValue.Text = ((int)Math.Round(_sfxVolume * 100)).ToString();
            TxtPinCode.Text = NormalizeOperatorPin(settings.PinCode);
            RefreshLanguageButtons();
        }
        finally
        {
            _isApplyingOperatorSettings = false;
        }

        ApplyOperatorPanelPin(pushToSidePanel: true);
        _audioManager.SetMusicVolume(_musicVolume);
        _audioManager.SetSfxVolume(_sfxVolume);
    }

    private void SaveOperatorSettings()
    {
        if (!_isOperatorSettingsReady || _isApplyingOperatorSettings)
        {
            return;
        }

        _operatorSettingsStore.Save(CaptureOperatorSettings());
    }

    private OperatorPanelSettings CaptureOperatorSettings()
    {
        return new OperatorPanelSettings
        {
            SkipIntro = _skipIntro,
            SoundEvents = _soundEvents,
            InlineVotingCollectionVariant = _inlineVotingCollectionVariant,
            MusicVolume = _musicVolume,
            SfxVolume = _sfxVolume,
            CurrentLanguage = NormalizeOperatorLanguage(_currentLang),
            PinCode = NormalizeOperatorPin(TxtPinCode?.Text)
        };
    }

    private void BtnResetSettings_Click(object sender, RoutedEventArgs e)
    {
        ApplyOperatorSettings(new OperatorPanelSettings());
        SaveOperatorSettings();
        RefreshSettingsState();
        AppendLog("Настройки панели сброшены к значениям по умолчанию.");
    }

    private static string NormalizeOperatorPin(string? pin)
    {
        return string.IsNullOrWhiteSpace(pin)
            ? "0000"
            : pin.Trim();
    }

    private static string NormalizeOperatorLanguage(string? language)
    {
        return string.Equals(language?.Trim(), "EN", StringComparison.OrdinalIgnoreCase)
            ? "EN"
            : "RU";
    }

    private void RunNetshUrlAcl()
    {
        try
        {
            var port = _webRemote?.Port ?? 8080;
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"http add urlacl url=http://+:{port}/ user=Everyone",
                Verb = "runas",
                UseShellExecute = true,
                CreateNoWindow = true
            });

            process?.WaitForExit(10000);
            AppendLog($"netsh urlacl выполнен для порта {port}. Перезапустите приложение для полного доступа.");
        }
        catch (Exception ex)
        {
            AppendLog($"netsh ошибка: {ex.Message}");
        }
    }

    private void BtnStopAudio_Click(object sender, RoutedEventArgs e)
    {
        CancelPendingRoundStart();
        _audioManager.StopAll();
        AppendLog("Аудио остановлено.");
    }

    private void BtnRestartRound_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        CancelPendingRoundStart();
        _roundTimer.Stop();
        PrepareRound();
        AppendLog("Раунд перезапущен.");
    }

    private void BtnCloseSession_Click(object sender, RoutedEventArgs e)
    {
        BtnResetSession_Click(sender, e);
    }

    private void BtnPanic_Click(object sender, RoutedEventArgs e)
    {
        CancelPendingRoundStart();
        _roundTimer.Stop();
        _votingTimer.Stop();
        _audioManager.StopAll();
        Broadcast($"{GameCommands.Panic}|EMERGENCY_STOP");
        AppendLog("!!! ПАНИКА — аварийная остановка !!!");
    }

    private void BtnUtilityService_Click(object sender, RoutedEventArgs e)
    {
        AddSidePanelPopup.IsOpen = false;
        ServiceActionsPopup.PlacementTarget = sender as UIElement;
        ServiceActionsPopup.IsOpen = !ServiceActionsPopup.IsOpen;
    }

    private void BtnPopupStopAudio_Click(object sender, RoutedEventArgs e)
    {
        ServiceActionsPopup.IsOpen = false;
        BtnStopAudio_Click(BtnStopAudio, e);
        RefreshChrome();
    }

    private void BtnPopupRestartRound_Click(object sender, RoutedEventArgs e)
    {
        ServiceActionsPopup.IsOpen = false;
        BtnRestartRound_Click(BtnRestartRound, e);
        RefreshChrome();
    }

    private void BtnPopupCloseSession_Click(object sender, RoutedEventArgs e)
    {
        ServiceActionsPopup.IsOpen = false;
        BtnCloseSession_Click(BtnCloseSession, e);
        RefreshChrome();
    }

    private void BtnPopupPanic_Click(object sender, RoutedEventArgs e)
    {
        ServiceActionsPopup.IsOpen = false;
        BtnPanic_Click(BtnPanic, e);
        RefreshChrome();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (HandleScreenshotHotkeys(e))
        {
            e.Handled = true;
            return;
        }

        if (HandleQuestionEditorHotkeys(e))
        {
            e.Handled = true;
            return;
        }

        if (HandleRoundControlHotkeys(e))
        {
            e.Handled = true;
            return;
        }

        if (HandleGameplayHotkeys(e))
        {
            e.Handled = true;
            return;
        }
    }

    private bool HandleScreenshotHotkeys(KeyEventArgs e)
    {
        if (Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift) || IsTextInputFocused())
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.A:
                OpenScreenshotCapture(ScreenshotCaptureMode.FullScreen);
                return true;
            case Key.Z:
                OpenScreenshotCapture(ScreenshotCaptureMode.Region);
                return true;
            default:
                return false;
        }
    }

    private bool HandleGameplayHotkeys(KeyEventArgs e)
    {
        if (_engine.CurrentState is not (Core.GameState.Playing or Core.GameState.FinalDuel))
        {
            return false;
        }

        if (Keyboard.Modifiers != ModifierKeys.None || IsTextInputFocused())
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.Right:
            case Key.C:
                TriggerMacroPadFeedback(BtnCorrect);
                BtnCorrect_Click(this, new RoutedEventArgs());
                return true;
            case Key.Left:
            case Key.W:
                TriggerMacroPadFeedback(BtnWrong);
                BtnWrong_Click(this, new RoutedEventArgs());
                return true;
            case Key.Space:
            case Key.B:
                TriggerMacroPadFeedback(BtnBank);
                BtnBank_Click(this, new RoutedEventArgs());
                return true;
            default:
                return false;
        }
    }

    private bool HandleRoundControlHotkeys(KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None)
        {
            return false;
        }

        if (string.Equals(_currentView, "Editor", StringComparison.Ordinal) || IsTextInputFocused())
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.F6 when _sessionStarted && !IsFinalTransitionPending && CanPrepareRoundNow():
                TriggerMacroPadFeedback(BtnReadyRound);
                BtnReadyRound_Click(this, new RoutedEventArgs());
                return true;
            case Key.F7 when _engine.CurrentState == Core.GameState.RoundReady:
                TriggerMacroPadFeedback(BtnStartClockMain, BtnStartClock);
                BtnStartClock_Click(this, new RoutedEventArgs());
                return true;
            case Key.S when _engine.CurrentState == Core.GameState.RoundReady:
                TriggerMacroPadFeedback(BtnStartClockMain, BtnStartClock);
                BtnStartClock_Click(this, new RoutedEventArgs());
                return true;
            case Key.S when _sessionStarted && !IsFinalTransitionPending && CanPrepareRoundNow():
                TriggerMacroPadFeedback(BtnReadyRound);
                BtnReadyRound_Click(this, new RoutedEventArgs());
                return true;
            case Key.F8 when _awaitingFinalTransition || _engine.CurrentState == Core.GameState.RoundSummary:
                TriggerMacroPadFeedback(BtnTransitionAction, BtnToFinal);
                BtnTransitionAction_Click(this, new RoutedEventArgs());
                return true;
            case Key.F9 when _engine.CurrentState == Core.GameState.Playing ||
                             Core.OperatorRoundFlowRules.CanCloseRoundBlock(_engine.CurrentState):
                TriggerMacroPadFeedback(BtnEndRound, BtnNextRoundFromAnalytics);
                HandleWebRemoteCommand("endround");
                return true;
            default:
                return false;
        }
    }

    private static bool IsTextInputFocused()
    {
        return Keyboard.FocusedElement is TextBox or PasswordBox or ComboBox;
    }
}
