using System.Windows;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void PlayerCard_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted || _rosterConfirmed || sender is not FrameworkElement { Tag: PlayerCardModel card })
        {
            return;
        }

        var dialog = new PlayerEditorWindow(card.IsEmpty ? null : card)
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (dialog.DeleteRequested)
        {
            card.Name = string.Empty;
            card.City = string.Empty;
            card.Occupation = string.Empty;
        }
        else
        {
            card.Name = dialog.PlayerName;
            card.City = string.IsNullOrWhiteSpace(dialog.PlayerCity) ? "Москва" : dialog.PlayerCity;
            card.Occupation = string.IsNullOrWhiteSpace(dialog.PlayerOccupation) ? "участник" : dialog.PlayerOccupation;
        }

        _rosterConfirmed = false;
        RefreshSetupState();
        AppendLog($"Карточка игрока #{card.SlotNumber} обновлена.");
    }

    private void BtnFillDemoRoster_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted || _rosterConfirmed)
        {
            return;
        }

        for (var index = 0; index < _playerCards.Count && index < _demoRoster.Count; index++)
        {
            var (name, city, occupation) = _demoRoster[index];
            _playerCards[index].Name = name;
            _playerCards[index].City = city;
            _playerCards[index].Occupation = occupation;
        }

        _rosterConfirmed = false;
        RefreshSetupState();
        AppendLog("Загружен демо-состав.");
    }

    private void BtnConfirmRoster_Click(object sender, RoutedEventArgs e)
    {
        _rosterConfirmed = _playerCards.Count(card => !card.IsEmpty) >= 2;
        if (!_rosterConfirmed)
        {
            MessageBox.Show(this, "Нужно добавить хотя бы двух игроков.", "Состав команды", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        RefreshSetupState();
        AppendLog("Состав утвержден.");
    }

    private void BtnStartSession_Click(object sender, RoutedEventArgs e)
    {
        if (!_rosterConfirmed)
        {
            MessageBox.Show(this, "Сначала утвердите состав.", "Старт сессии", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var players = _playerCards
            .Where(card => !card.IsEmpty)
            .Select(card => card.Name)
            .ToList();

        _engine.InitializeSession(players);
        _sessionStarted = true;
        _questionNumber = 0;
        RefreshSetupState();
        RefreshChrome();
        RefreshPlayState();
        AppendLog("Сессия запущена.");
    }

    private void BtnOpening_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        _engine.TransitionTo(GameState.IntroOpening);
        Broadcast($"{GameCommands.HostMessage}|[ЛОГОТИП ИГРЫ]");
        _audioManager.Play("Assets/Audio/main_theme_full.mp3", false, _musicVolume);
        AppendLog("Стартует opening.");
    }

    private void BtnIntro1_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        _engine.TransitionTo(GameState.IntroNarrative);
        Broadcast($"{GameCommands.HostMessage}|Добро пожаловать в игру!");
        _audioManager.Play("Assets/Audio/intro_track_1st.mp3", false, _musicVolume);
        AppendLog("Стартует intro 1.");
    }

    private void BtnIntro2_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        _engine.TransitionTo(GameState.PlayerIntro);
        Broadcast($"{GameCommands.HostMessage}|Представление участников");
        _audioManager.Play("Assets/Audio/intro_track_2nd.mp3", false, _musicVolume);
        AppendLog("Стартует intro 2.");
    }

    private void BtnRules_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        _engine.TransitionTo(GameState.RulesExplanation);
        Broadcast($"{GameCommands.HostMessage}|Правила: стройте цепочку и говорите БАНК.");
        _audioManager.Play("Assets/Audio/intro_track_3rd.mp3", false, _musicVolume);
        if (_engine.CurrentRound == 0)
        {
            PrepareRound();
        }

        AppendLog("Открыт блок правил.");
    }

    private void BtnAddSidePanel_Click(object sender, RoutedEventArgs e)
    {
        if (_sidePanel is null)
        {
            _sidePanel = new SidePanel();
            _sidePanel.Closed += (_, _) =>
            {
                _sidePanel = null;
                UpdateMonitor2ButtonState();
                RefreshSettingsState();
                AppendLog("Monitor 2 закрыт.");
            };

            var openedOnSecondMonitor = PositionSidePanel(_sidePanel);
            _sidePanel.Show();
            SyncSidePanel();
            UpdateMonitor2ButtonState();
            RefreshSettingsState();
            AppendLog(openedOnSecondMonitor
                ? "Monitor 2 открыт на дополнительном мониторе."
                : "Второй монитор не найден. Monitor 2 открыт в режиме preview.");
            return;
        }

        if (_sidePanel.WindowState == WindowState.Minimized)
        {
            _sidePanel.WindowState = WindowState.Normal;
        }

        _sidePanel.Activate();
    }

    private bool EnsureSessionStarted()
    {
        if (_sessionStarted)
        {
            return true;
        }

        MessageBox.Show(this, "Сначала запустите сессию.", "Пульт оператора", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private void BtnResetSession_Click(object sender, RoutedEventArgs e)
    {
        _roundTimer.Stop();
        _votingTimer.Stop();
        _sessionStarted = false;
        _rosterConfirmed = false;
        _questionNumber = 0;
        _currentQuestion = null;
        _analyticsSnapshot = null;
        _latestVoteCounts.Clear();
        RefreshSetupState();
        RefreshAnalyticsState();
        RefreshPlayState();
        RefreshChrome();
        OpenView("Setup");
        Broadcast($"{GameCommands.ResetGame}|1");
        AppendLog("Сессия сброшена в UI.");
    }
}
