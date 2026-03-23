using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private bool _skipIntro;
    private bool _soundEvents = true;
    private double _musicVolume = 0.8;
    private double _sfxVolume = 1.0;
    private string _currentLang = "RU";

    private void BtnLangRu_Click(object sender, RoutedEventArgs e)
    {
        _currentLang = "RU";
        BtnLangRu.Style = (Style)FindResource("AccentButton");
        BtnLangEn.Style = (Style)FindResource("GhostButton");
        AppendLog("Язык интерфейса: RU");
    }

    private void BtnLangEn_Click(object sender, RoutedEventArgs e)
    {
        _currentLang = "EN";
        BtnLangEn.Style = (Style)FindResource("AccentButton");
        BtnLangRu.Style = (Style)FindResource("GhostButton");
        AppendLog("Язык интерфейса: EN");
    }

    private void ChkSkipIntro_Click(object sender, RoutedEventArgs e)
    {
        _skipIntro = ChkSkipIntro.IsChecked == true;
        AppendLog(_skipIntro ? "Вступление будет пропущено." : "Вступление включено.");
    }

    private void ChkSoundEvents_Click(object sender, RoutedEventArgs e)
    {
        _soundEvents = ChkSoundEvents.IsChecked == true;
        AppendLog(_soundEvents ? "Озвучка событий включена." : "Озвучка событий выключена.");
    }

    private void SliderMusicVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _musicVolume = e.NewValue / 100.0;
        if (TxtMusicVolumeValue is not null)
        {
            TxtMusicVolumeValue.Text = ((int)e.NewValue).ToString();
        }
    }

    private void SliderSfxVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _sfxVolume = e.NewValue / 100.0;
        if (TxtSfxVolumeValue is not null)
        {
            TxtSfxVolumeValue.Text = ((int)e.NewValue).ToString();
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
        AppendLog("PIN-код сброшен на 0000.");
    }

    private void BtnStopAudio_Click(object sender, RoutedEventArgs e)
    {
        _audioManager.StopAll();
        AppendLog("Аудио остановлено.");
    }

    private void BtnRestartRound_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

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
        _roundTimer.Stop();
        _votingTimer.Stop();
        _audioManager.StopAll();
        Broadcast($"{GameCommands.Panic}|EMERGENCY_STOP");
        AppendLog("!!! ПАНИКА — аварийная остановка !!!");
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (_engine.CurrentState is not (Core.GameState.Playing or Core.GameState.FinalDuel))
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Right:
                BtnCorrect_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.Left:
                BtnWrong_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.Space:
                BtnBank_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
        }
    }
}
