using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;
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

        if (_isAwaitingNewTeamCreation)
        {
            ShowFooterWarning("Сначала создайте новую команду или загрузите готовый состав.", "СОСТАВ");
            return;
        }

        OpenPlayerCardEditor(card);
    }

    private void OpenPlayerCardEditor(PlayerCardModel card)
    {
        var dialog = new PlayerEditorWindow(card.IsEmpty ? null : card)
        {
            Owner = this
        };

        DimOverlay.Visibility = Visibility.Visible;
        var result = dialog.ShowDialog();
        DimOverlay.Visibility = Visibility.Collapsed;

        if (result != true)
        {
            if (!_sessionStarted &&
                !string.IsNullOrWhiteSpace(_completedSessionWinnerName) &&
                GetFilledRosterCount() == 0)
            {
                _isAwaitingNewTeamCreation = true;
                RefreshSetupState();
            }

            return;
        }

        if (dialog.DeleteRequested)
        {
            card.Name = string.Empty;
            card.City = string.Empty;
            card.Occupation = string.Empty;
            card.FullName = string.Empty;
            card.Bio = string.Empty;
            card.PhotoPath = string.Empty;
            card.Age = 0;
            card.RemoteNumber = 0;
        }
        else
        {
            card.Name = dialog.PlayerName;
            card.City = string.IsNullOrWhiteSpace(dialog.PlayerCity) ? "Москва" : dialog.PlayerCity;
            card.Occupation = string.IsNullOrWhiteSpace(dialog.PlayerOccupation) ? "участник" : dialog.PlayerOccupation;
            card.FullName = dialog.PlayerFullName;
            card.Bio = dialog.PlayerBio;
            card.PhotoPath = dialog.PlayerPhotoPath;
            card.Age = dialog.PlayerAge;
            card.RemoteNumber = dialog.PlayerRemoteNumber;
        }

        _rosterConfirmed = false;
        RefreshSetupState();
        AppendLog($"Карточка игрока #{card.SlotNumber} обновлена.");
    }

    private void ClearRosterCards()
    {
        foreach (var card in _playerCards)
        {
            card.Name = string.Empty;
            card.City = string.Empty;
            card.Occupation = string.Empty;
            card.FullName = string.Empty;
            card.Bio = string.Empty;
            card.PhotoPath = string.Empty;
            card.Age = 0;
            card.RemoteNumber = 0;
        }
    }

    private void PrepareFreshRosterForNextSession(bool openFirstCard = false)
    {
        ClearRosterCards();
        _rosterConfirmed = false;
        _isAwaitingNewTeamCreation = !openFirstCard;
        RefreshSetupState();

        if (openFirstCard && _playerCards.FirstOrDefault() is { } firstCard)
        {
            _isAwaitingNewTeamCreation = false;
            RefreshSetupState();
            OpenPlayerCardEditor(firstCard);
        }
    }

    private void RestoreDefaultSetupAfterCompletedSession()
    {
        ClearRosterCards();
        _rosterConfirmed = false;
        _isAwaitingNewTeamCreation = false;
        _completedSessionWinnerName = null;
        _completedSessionWinnings = 0;
        _completedSessionReportExported = false;
        RefreshSetupState();
    }

    private void OpenNewTeamRosterScreen()
    {
        _isAwaitingNewTeamCreation = false;
        RefreshSetupState();
    }

    private void BtnFillDemoRoster_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted || _rosterConfirmed)
        {
            return;
        }

        _isAwaitingNewTeamCreation = false;
        for (var index = 0; index < _playerCards.Count && index < _demoRoster.Count; index++)
        {
            var (name, city, occupation) = _demoRoster[index];
            _playerCards[index].Name = name;
            _playerCards[index].City = city;
            _playerCards[index].Occupation = occupation;
        }

        _rosterConfirmed = false;
        RefreshSetupState();
        AppendLog(string.IsNullOrWhiteSpace(_completedSessionWinnerName)
            ? "Загружен демо-состав."
            : "Создан демо-состав для новой сессии.");
    }

    private void BtnSaveRoster_Click(object sender, RoutedEventArgs e)
    {
        if (!_sessionStarted &&
            !_rosterConfirmed &&
            !string.IsNullOrWhiteSpace(_completedSessionWinnerName) &&
            _isAwaitingNewTeamCreation)
        {
            OpenNewTeamRosterScreen();
            AppendLog("Открыт основной экран с карточками для новой команды.");
            return;
        }

        var players = _playerCards
            .Where(card => !card.IsEmpty)
            .Select(card => new
            {
                card.Name, card.City, card.Occupation,
                card.FullName, card.Age, card.RemoteNumber,
                card.Bio, card.PhotoPath
            })
            .ToArray();

        if (players.Length == 0)
        {
            ShowFooterWarning("Нечего сохранять — добавьте хотя бы одного игрока.", "СОСТАВ");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить состав команды",
            Filter = "JSON файл (*.json)|*.json",
            DefaultExt = ".json",
            FileName = $"roster_{DateTime.Now:yyyyMMdd_HHmmss}.json",
            InitialDirectory = Path.Combine(AppContext.BaseDirectory, "Rosters")
        };

        var rostersDir = Path.Combine(AppContext.BaseDirectory, "Rosters");
        if (!Directory.Exists(rostersDir))
        {
            Directory.CreateDirectory(rostersDir);
        }

        dialog.InitialDirectory = rostersDir;

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var json = JsonSerializer.Serialize(players, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(dialog.FileName, json);
        AppendLog($"Состав сохранён: {Path.GetFileName(dialog.FileName)}");
    }

    private void BtnLoadRoster_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted || _rosterConfirmed)
        {
            ShowFooterWarning("Нельзя загружать состав после утверждения или старта сессии.", "СОСТАВ");
            return;
        }

        var rostersDir = Path.Combine(AppContext.BaseDirectory, "Rosters");
        var dialog = new OpenFileDialog
        {
            Title = "Загрузить состав команды",
            Filter = "JSON файл (*.json)|*.json",
            DefaultExt = ".json",
            InitialDirectory = Directory.Exists(rostersDir) ? rostersDir : AppContext.BaseDirectory
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(dialog.FileName);
            var players = JsonSerializer.Deserialize<JsonElement[]>(json);
            if (players is null || players.Length == 0)
            {
                ShowFooterWarning("Файл пуст или повреждён.", "СОСТАВ");
                return;
            }

            ClearRosterCards();
            _isAwaitingNewTeamCreation = false;

            for (var i = 0; i < Math.Min(players.Length, _playerCards.Count); i++)
            {
                var p = players[i];
                _playerCards[i].Name = p.TryGetProperty("Name", out var name) ? name.GetString() ?? "" : "";
                _playerCards[i].City = p.TryGetProperty("City", out var city) ? city.GetString() ?? "Москва" : "Москва";
                _playerCards[i].Occupation = p.TryGetProperty("Occupation", out var occ) ? occ.GetString() ?? "участник" : "участник";
                _playerCards[i].FullName = p.TryGetProperty("FullName", out var fn) ? fn.GetString() ?? "" : "";
                _playerCards[i].Bio = p.TryGetProperty("Bio", out var bio) ? bio.GetString() ?? "" : "";
                _playerCards[i].PhotoPath = p.TryGetProperty("PhotoPath", out var photo) ? photo.GetString() ?? "" : "";
                _playerCards[i].Age = p.TryGetProperty("Age", out var age) && age.ValueKind == System.Text.Json.JsonValueKind.Number ? age.GetInt32() : 0;
                _playerCards[i].RemoteNumber = p.TryGetProperty("RemoteNumber", out var rn) && rn.ValueKind == System.Text.Json.JsonValueKind.Number ? rn.GetInt32() : 0;
            }

            _rosterConfirmed = false;
            RefreshSetupState();
            AppendLog($"Состав загружен из {Path.GetFileName(dialog.FileName)} ({Math.Min(players.Length, _playerCards.Count)} игроков).");
        }
        catch (Exception ex)
        {
            ShowFooterWarning($"Ошибка чтения файла: {ex.Message}", "СОСТАВ");
        }
    }

    private void BtnConfirmRoster_Click(object sender, RoutedEventArgs e)
    {
        _isAwaitingNewTeamCreation = false;
        _rosterConfirmed = HasFullRoster();
        if (!_rosterConfirmed)
        {
            ShowFooterWarning($"Нужно заполнить все {RequiredRosterSlots} мест перед утверждением состава.", "СОСТАВ");
            return;
        }

        RefreshSetupState();
        AppendLog(string.IsNullOrWhiteSpace(_completedSessionWinnerName)
            ? "Состав утвержден."
            : "Новая команда утверждена.");
    }

    private void BtnStartSession_Click(object sender, RoutedEventArgs e)
    {
        var hasCompletedWinner = !string.IsNullOrWhiteSpace(_completedSessionWinnerName);

        if (!HasFullRoster())
        {
            ShowFooterWarning(
                hasCompletedWinner
                    ? $"Нельзя запускать новую сессию, пока не заполнены все {RequiredRosterSlots} мест."
                    : $"Нельзя запускать сессию, пока не заполнены все {RequiredRosterSlots} мест.",
                "СТАРТ");
            return;
        }

        if (!_rosterConfirmed)
        {
            ShowFooterWarning(hasCompletedWinner ? "Сначала утвердите новую команду." : "Сначала утвердите состав.", "СТАРТ");
            return;
        }

        var players = _playerCards
            .Where(card => !card.IsEmpty)
            .Select(card => card.Name)
            .ToList();

        _engine.InitializeSession(players);
        _isAwaitingNewTeamCreation = false;
        _sessionStarted = true;
        _completedSessionWinnerName = null;
        _completedSessionWinnings = 0;
        _completedSessionReportExported = false;
        _isFinalWinnerSummaryActive = false;
        ClearDisplayedQuestionCache();
        _questionNumber = 0;
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _selectedFinalStarter = null;
        RefreshSetupState();
        RefreshChrome();
        RefreshPlayState();
        AppendLog(hasCompletedWinner ? "Новая сессия запущена." : "Сессия запущена.");
    }

    private void BtnDebugRoundSeven_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted)
        {
            return;
        }

        BtnResetSession_Click(sender, e);
        _audioManager.StopAll();
        ApplyDebugRoundSevenRoster();
        _questionProvider.ResetSession();

        _engine.SeedDebugSession(
            GetDebugLateStagePlayers(),
            PrefinalRoundNumber - 1,
            186_000,
            BuildDebugRoundSevenStats(),
            "Дарья");

        _rosterConfirmed = true;
        _sessionStarted = true;
        _completedSessionWinnerName = null;
        _completedSessionWinnings = 0;
        _completedSessionReportExported = false;
        _isFinalWinnerSummaryActive = false;
        ClearDisplayedQuestionCache();
        _questionNumber = 0;
        _currentQuestion = null;
        _analyticsSnapshot = null;
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _selectedFinalStarter = null;

        RefreshSetupState();
        RefreshAnalyticsState();
        PrepareRound();
        AppendLog("DEBUG: открыт поздний старт — 7-й раунд, 2 игрока, общий банк 186 000.");
    }

    private void BtnDebugFinalDuel_Click(object sender, RoutedEventArgs e)
    {
        if (_sessionStarted)
        {
            return;
        }

        BtnResetSession_Click(sender, e);
        _audioManager.StopAll();
        ApplyDebugFinalDuelRoster();
        _questionProvider.ResetSession();

        _engine.SeedDebugSession(
            GetDebugLateStagePlayers(),
            PrefinalRoundNumber,
            400_000,
            BuildDebugFinalDuelStats(),
            "Дарья");

        _rosterConfirmed = true;
        _sessionStarted = true;
        _completedSessionWinnerName = null;
        _completedSessionWinnings = 0;
        _completedSessionReportExported = false;
        _isFinalWinnerSummaryActive = false;
        ClearDisplayedQuestionCache();
        _questionNumber = 0;
        _currentQuestion = null;
        _analyticsSnapshot = null;
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _selectedFinalStarter = null;

        RefreshSetupState();
        RefreshAnalyticsState();
        StartFinalDuelFlow("Дарья");
        AppendLog("DEBUG: открыт быстрый вход — финальная дуэль, 2 финалиста, общий банк 400 000.");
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
        ServiceActionsPopup.IsOpen = false;
        AddSidePanelPopup.PlacementTarget = sender as UIElement;
        AddSidePanelPopup.IsOpen = !AddSidePanelPopup.IsOpen;
    }

    private void BtnOpenSidePanelTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string initialTab })
        {
            return;
        }

        OpenNewSidePanel(initialTab);
    }

    private void BtnOpenStudioMirror_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string mirrorType })
        {
            return;
        }

        OpenAdditionalStudioWindow(mirrorType);
    }

    internal void OpenNewSidePanel(string initialTab = "Overview")
    {
        AddSidePanelPopup.IsOpen = false;

        var panel = new SidePanel();
        panel.SettingChanged += HandleSidePanelSettingChanged;
        panel.Closed += HandleSidePanelClosed;

        var openedOnSecondMonitor = PositionSidePanel(panel);
        _sidePanels.Add(panel);
        UpdateSidePanelScreenLabels();
        panel.NavigateToTab(initialTab);
        panel.Show();

        SyncSidePanel();
        PushSettingsToSidePanel();
        PushPresetsToSidePanels();
        UpdateMonitor2ButtonState();
        RefreshSettingsState();
        AppendLog(openedOnSecondMonitor
            ? $"Monitor 2 открыт: {ResolveSidePanelTabTitle(initialTab)}."
            : $"Свободный монитор не найден. Preview открыт: {ResolveSidePanelTabTitle(initialTab)}.");
    }

    internal void ShowMonitor2Tab(string tabName)
    {
        AddSidePanelPopup.IsOpen = false;

        if (_sidePanels.Count == 0)
        {
            OpenNewSidePanel(tabName);
            return;
        }

        var panel = _sidePanels[0];
        panel.NavigateToTab(tabName);

        if (!panel.IsVisible)
        {
            panel.Show();
        }

        if (panel.WindowState == WindowState.Minimized)
        {
            panel.WindowState = WindowState.Normal;
        }

        SyncSidePanel();
        UpdateMonitor2ButtonState();
        RefreshSettingsState();
        AppendLog($"Monitor 2 переключён: {ResolveSidePanelTabTitle(tabName)}.");
    }

    private void OpenAdditionalStudioWindow(string mirrorType)
    {
        AddSidePanelPopup.IsOpen = false;

        switch (mirrorType)
        {
            case "Broadcast":
                OpenAdditionalBroadcastWindow();
                break;
            case "Audience":
                OpenAdditionalAudienceScreen();
                break;
            case "Host":
                OpenAdditionalHostScreen();
                break;
        }
    }

    private void TryAutoOpenSidePanelOnLoad()
    {
        if (_sidePanelAutoOpenAttempted || _sidePanels.Count > 0)
        {
            return;
        }

        _sidePanelAutoOpenAttempted = true;

        if (TryGetSecondaryMonitorWorkArea() is null)
        {
            AppendLog("Monitor 2 не открыт автоматически: второй монитор не найден. Для preview используйте кнопку «+ M2».");
            return;
        }

        OpenNewSidePanel();
    }

    private void HandleSidePanelClosed(object? sender, EventArgs e)
    {
        if (sender is not SidePanel panel)
        {
            return;
        }

        panel.SettingChanged -= HandleSidePanelSettingChanged;
        _sidePanels.Remove(panel);
        UpdateSidePanelScreenLabels();

        if (_isShuttingDown)
        {
            return;
        }

        UpdateMonitor2ButtonState();
        RefreshSettingsState();
        AppendLog(_sidePanels.Count == 0
            ? "Все окна Monitor 2 закрыты."
            : $"Monitor 2 закрыт. Осталось окон: {_sidePanels.Count}.");
    }

    private static string ResolveSidePanelTabTitle(string tabName)
    {
        return tabName switch
        {
            "Live" => "вкладка «Эфир»",
            "Broadcast" => "вкладка «Экраны»",
            "Analytics" => "вкладка «Голосование»",
            "StudioStats" => "вкладка «Студийная статистика»",
            "Players" => "вкладка «Игроки»",
            "PreGame" => "вкладка «Подготовка»",
            "Host" => "вкладка «Ведущий»",
            "Settings" => "вкладка «Настройки»",
            _ => "вкладка «Обзор»"
        };
    }

    private bool EnsureSessionStarted()
    {
        if (_sessionStarted)
        {
            return true;
        }

        ShowFooterWarning("Сначала запустите сессию.", "ПУЛЬТ");
        return false;
    }

    private void BtnResetSession_Click(object sender, RoutedEventArgs e)
    {
        CancelPendingRoundStart();
        _roundTimer.Stop();
        _votingTimer.Stop();
        _sessionStarted = false;
        _rosterConfirmed = false;
        _isAwaitingNewTeamCreation = false;
        _completedSessionWinnerName = null;
        _completedSessionWinnings = 0;
        _completedSessionReportExported = false;
        _isFinalWinnerSummaryActive = false;
        ClearDisplayedQuestionCache();
        _questionNumber = 0;
        _currentQuestion = null;
        _analyticsSnapshot = null;
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _selectedFinalStarter = null;
        _latestVoteCounts.Clear();
        ResetFilmVotingFlow();
        RefreshSetupState();
        RefreshAnalyticsState();
        RefreshPlayState();
        RefreshChrome();
        OpenView("Setup");
        Broadcast($"{GameCommands.ResetGame}|1");
        AppendLog("Сессия сброшена в UI.");
    }

    private void ApplyDebugRoundSevenRoster()
    {
        var debugRoster = new (string Name, string City, string Occupation)[]
        {
            ("Дарья", "Санкт-Петербург", "учитель"),
            ("Михаил", "Тюмень", "менеджер"),
            ("Ксения", "Владивосток", "юрист"),
            ("Елена", "Ростов-на-Дону", "программист"),
            ("Татьяна", "Казань", "артист"),
            ("Екатерина", "Нижний Новгород", "врач"),
            ("Евгений", "Краснодар", "инженер"),
            ("Максим", "Воронеж", "студент")
        };

        for (var index = 0; index < _playerCards.Count; index++)
        {
            if (index < debugRoster.Length)
            {
                var (name, city, occupation) = debugRoster[index];
                _playerCards[index].Name = name;
                _playerCards[index].City = city;
                _playerCards[index].Occupation = occupation;
                continue;
            }

            _playerCards[index].Name = string.Empty;
            _playerCards[index].City = string.Empty;
            _playerCards[index].Occupation = string.Empty;
        }
    }

    private static IReadOnlyList<string> GetDebugLateStagePlayers() =>
        ["Дарья", "Михаил"];

    private void ApplyDebugFinalDuelRoster() => ApplyDebugRoundSevenRoster();

    private static Dictionary<string, PlayerStats> BuildDebugRoundSevenStats() =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Дарья"] = new PlayerStats
            {
                CorrectAnswers = 6,
                IncorrectAnswers = 1,
                BankedMoney = 24_000,
                BankPressCount = 2,
                BurnedByWrongAnswers = 5_000,
                ExactDroppedMoney = 5_000
            },
            ["Михаил"] = new PlayerStats
            {
                CorrectAnswers = 4,
                IncorrectAnswers = 2,
                BankedMoney = 12_000,
                BankPressCount = 1,
                BurnedByWrongAnswers = 10_000,
                ExactDroppedMoney = 10_000
            }
        };

    private static Dictionary<string, PlayerStats> BuildDebugFinalDuelStats() =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Дарья"] = new PlayerStats
            {
                CorrectAnswers = 7,
                IncorrectAnswers = 1,
                BankedMoney = 36_000,
                BankPressCount = 3,
                BurnedByWrongAnswers = 5_000,
                ExactDroppedMoney = 5_000
            },
            ["Михаил"] = new PlayerStats
            {
                CorrectAnswers = 5,
                IncorrectAnswers = 2,
                BankedMoney = 24_000,
                BankPressCount = 2,
                BurnedByWrongAnswers = 10_000,
                ExactDroppedMoney = 10_000
            }
        };
}
