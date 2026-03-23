using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QRCoder;
using WeakestLink.Audio;
using WeakestLink.Core;
using WeakestLink.Core.Analytics;
using WeakestLink.Core.Models;
using WeakestLink.Core.Services;
using WeakestLink.Network;

namespace WeakestLink.Views;

[SupportedOSPlatform("windows")]
public partial class OperatorPanel : Window
{
    private readonly ObservableCollection<PlayerCardModel> _playerCards = [];
    private readonly ObservableCollection<AnalyticsRowViewModel> _analyticsRows = [];
    private readonly ObservableCollection<QuestionEditorRowViewModel> _filteredQuestionRows = [];
    private readonly ObservableCollection<string> _logEntries = [];
    private readonly GameEngine _engine;
    private readonly QuestionProvider _questionProvider;
    private readonly StatsAnalyzer _statsAnalyzer;
    private readonly GameServer _gameServer;
    private readonly IAudioManager _audioManager;
    private readonly DispatcherTimer _roundTimer;
    private readonly DispatcherTimer _votingTimer;
    private readonly List<BankStepModel> _bankSteps = [];
    private readonly List<QuestionEditorRowViewModel> _questionRows = [];
    private readonly Dictionary<string, int> _latestVoteCounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Name, string City, string Occupation)> _demoRoster =
    [
        ("Максим", "Воронеж", "студент"),
        ("Михаил", "Тюмень", "менеджер"),
        ("Ксения", "Владивосток", "юрист"),
        ("Елена", "Ростов-на-Дону", "программист"),
        ("Татьяна", "Казань", "артист"),
        ("Екатерина", "Нижний Новгород", "врач"),
        ("Евгений", "Краснодар", "инженер"),
        ("Дарья", "Санкт-Петербург", "учитель")
    ];

    private readonly WebRemoteController _webRemote;
    private HostScreenPremium? _hostScreen;
    private AudienceScreen? _audienceScreen;
    private SidePanel? _sidePanel;
    private RoundAnalyticsSnapshot? _analyticsSnapshot;
    private QuestionData? _currentQuestion;
    private bool _rosterConfirmed;
    private bool _sessionStarted;
    private int _roundTotalSeconds;
    private int _roundSecondsRemaining;
    private int _voteSecondsRemaining;
    private int _questionNumber;
    private string _audioStatus = "idle";
    private string _currentView = "Setup";
    private string _remoteUrl = string.Empty;
    private bool _isLogPanelOpen;
    private Rect _restoreBounds;
    private bool _isPseudoMaximized;
    private bool _windowBoundsInitialized;
    private string _editorFilter = "All";
    private QuestionEditorRowViewModel? _selectedQuestionRow;
    private const double WindowInset = 0;

    public OperatorPanel()
    {
        InitializeComponent();

        _engine = new GameEngine();
        _questionProvider = new QuestionProvider(AppContext.BaseDirectory);
        _statsAnalyzer = new StatsAnalyzer(_engine);
        _gameServer = new GameServer();
        _audioManager = new AudioManager(AppContext.BaseDirectory);
        _webRemote = new WebRemoteController();
        _roundTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _votingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        SourceInitialized += OperatorPanel_SourceInitialized;
        Loaded += OperatorPanel_Loaded;
        InitializeCollections();
        HookEvents();

        string? startupWarning = null;

        try
        {
            _gameServer.Start();
        }
        catch (InvalidOperationException exception)
        {
            startupWarning = exception.Message;
            MessageBox.Show(
                $"{exception.Message}\nВнешние TCP-клиенты будут недоступны, пока порт не освободится.",
                "Weakest Link",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        _webRemote.Start();
        _remoteUrl = _webRemote.GetDisplayUrl();
        RefreshChrome();
        RefreshSetupState();
        RefreshSettingsState();
        RefreshPlayState();
        RefreshAnalyticsState();
        OpenView("Setup");

        if (!string.IsNullOrWhiteSpace(startupWarning))
        {
            AppendLog(startupWarning);
        }
    }

    private void OperatorPanel_SourceInitialized(object? sender, EventArgs e)
    {
        ConstrainToWorkArea();
    }

    private void OperatorPanel_Loaded(object sender, RoutedEventArgs e)
    {
        ConstrainToWorkArea();
        UpdateMonitor2ButtonState();
    }

    private void InitializeCollections()
    {
        for (var slot = 1; slot <= 8; slot++)
        {
            _playerCards.Add(new PlayerCardModel
            {
                SlotNumber = slot
            });
        }

        foreach (var amount in new[] { 50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000 })
        {
            _bankSteps.Add(new BankStepModel { Amount = amount });
        }

        RosterCardsItemsControl.ItemsSource = _playerCards;
        AnalyticsDataGrid.ItemsSource = _analyticsRows;
        QuestionsEditorDataGrid.ItemsSource = _filteredQuestionRows;
        LogEntriesItemsControl.ItemsSource = _logEntries;
        RefreshBankChainVisuals();
        RefreshVoteEntriesVisuals();
        LoadEditorRows();
        RefreshLogPanelState();
    }

    private void HookEvents()
    {
        Closing += OperatorPanel_Closing;
        _roundTimer.Tick += RoundTimer_Tick;
        _votingTimer.Tick += VotingTimer_Tick;

        _engine.StateChanged += OnEngineStateChanged;
        _engine.BankChanged += OnEngineBankChanged;
        _engine.FinalDuelEnded += OnFinalDuelEnded;
        _engine.MaxBankReached += OnMaxBankReached;

        _audioManager.LogEmitted += (_, args) =>
        {
            _audioStatus = args.Message;
            AppendLog(args.Message);
            RefreshSettingsState();
        };

        _gameServer.ClientsChanged += (_, _) => RefreshSettingsState();

        _webRemote.LogEmitted += (_, msg) => Dispatcher.Invoke(() => AppendLog(msg));
        _webRemote.CommandReceived += (_, cmd) => Dispatcher.Invoke(() => HandleWebRemoteCommand(cmd));
    }

    private void HandleWebRemoteCommand(string command)
    {
        switch (command)
        {
            case "correct":
                BtnCorrect_Click(this, new RoutedEventArgs());
                break;
            case "wrong":
            case "pass":
                BtnWrong_Click(this, new RoutedEventArgs());
                break;
            case "bank":
                BtnBank_Click(this, new RoutedEventArgs());
                break;
            case "start":
                BtnStartClock_Click(this, new RoutedEventArgs());
                break;
            case "ready":
                BtnReadyRound_Click(this, new RoutedEventArgs());
                break;
            case "endround":
                BtnEndRound_Click(this, new RoutedEventArgs());
                break;
            case "votestart":
                BtnStartVote_Click(this, new RoutedEventArgs());
                break;
            case "reveal":
                BtnRevealVotes_Click(this, new RoutedEventArgs());
                break;
            case "verdict":
                BtnVerdict_Click(this, new RoutedEventArgs());
                break;
            case "eliminate":
                BtnEliminate_Click(this, new RoutedEventArgs());
                break;
            case "nextround":
                BtnReadyRound_Click(this, new RoutedEventArgs());
                break;
            case "panic":
                BtnPanic_Click(this, new RoutedEventArgs());
                break;
            case "stopaudio":
                BtnStopAudio_Click(this, new RoutedEventArgs());
                break;
            default:
                AppendLog($"Web Remote: неизвестная команда '{command}'");
                break;
        }
    }

    private void OperatorPanel_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            _roundTimer.Stop();
            _votingTimer.Stop();
            _webRemote.Dispose();
            _gameServer.Dispose();
            _audioManager.Dispose();
            _hostScreen?.Close();
            _audienceScreen?.Close();
            _sidePanel?.Close();
        }
        catch
        {
        }
    }

    private void AppendLog(string message)
    {
        TxtFooterStatus.Text = message;
        _logEntries.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");

        const int maxLogEntries = 250;
        while (_logEntries.Count > maxLogEntries)
        {
            _logEntries.RemoveAt(_logEntries.Count - 1);
        }
    }

    private void BtnToggleLogPanel_Click(object sender, RoutedEventArgs e)
    {
        _isLogPanelOpen = !_isLogPanelOpen;
        RefreshLogPanelState();
    }

    private void RefreshLogPanelState()
    {
        LogPanelBorder.Visibility = _isLogPanelOpen ? Visibility.Visible : Visibility.Collapsed;
        var toggleBrush = _isLogPanelOpen
            ? Brushes.White
            : (Brush)FindResource("SecondaryTextBrush");

        BtnToggleLogPanel.Foreground = toggleBrush;
        TxtLogHint.Foreground = toggleBrush;
        TxtLogHint.Text = _isLogPanelOpen ? "[>_] Скрыть" : "[>_] Логи";
    }

    private void Broadcast(string message)
    {
        _gameServer.Broadcast(message);
        _hostScreen?.HandleCommand(message);
        _audienceScreen?.HandleCommand(message);
    }

    private void RefreshChrome()
    {
        TxtSessionIndicator.Text = _sessionStarted ? "Сессия активна" : "Сессия неактивна";
        TxtSessionIndicator.Foreground = _sessionStarted
            ? (Brush)FindResource("AccentTealBrush")
            : (Brush)FindResource("SecondaryTextBrush");
        TxtModeIndicator.Text = "Репетиция";
        ModeIndicatorBadge.Visibility = _sessionStarted ? Visibility.Collapsed : Visibility.Visible;
        BroadcastIndicatorBadge.Visibility = _sessionStarted ? Visibility.Visible : Visibility.Collapsed;
        TxtPhaseIndicator.Text = _engine.StatusDescription;
        TxtQuestionCounter.Text = _sessionStarted
            ? $"Вопрос {_questionNumber}/{_questionProvider.Questions.Count}"
            : "Вопрос 0/0";
        TxtTopRoundBank.Text = _engine.RoundBank.ToString("N0").Replace(",", " ");
        TxtTopTotalBank.Text = _engine.TotalBank.ToString("N0").Replace(",", " ");
        RefreshSettingsState();
        RefreshNavButtons();
        SyncSidePanel();
    }

    private void RefreshSettingsState()
    {
        _remoteUrl = _webRemote.GetDisplayUrl();
        TxtServerStatus.Text = $"TCP сервер: {_gameServer.StatusMessage}";
        TxtHostStatus.Text = $"Host screen: {(_hostScreen is null ? "не открыт" : "локальное окно активно")}";
        TxtWebRemoteStatus.Text = $"Web Remote: {_webRemote.StatusMessage}";
        TxtSidePanelStatus.Text = $"Monitor 2: {(_sidePanel is null ? "не открыт" : "окно активно")}";
        TxtAudioStatus.Text = $"Audio: {_audioStatus}";
        RefreshDirectorPanelState();
    }

    private void RefreshSetupState()
    {
        var filled = _playerCards.Count(card => !card.IsEmpty);
        var rosterLocked = _rosterConfirmed || _sessionStarted;
        var showDemoButton = filled == 0 && !_rosterConfirmed && !_sessionStarted;

        TxtRosterCountBadge.Text = $"{filled} / 8 игроков";
        RosterConfirmedBadge.Visibility = _rosterConfirmed ? Visibility.Visible : Visibility.Collapsed;
        BtnConfirmRoster.Content = _rosterConfirmed ? "Список утверждён" : "✓ Утвердить состав";
        BtnStartSession.Content = _sessionStarted ? "▶ Сессия запущена" : "▶ Начать сессию";
        BtnConfirmRoster.Style = (Style)FindResource(_rosterConfirmed ? "SetupConfirmedButton" : "SetupConfirmButton");
        BtnStartSession.Style = (Style)FindResource(_sessionStarted ? "SetupStartedButton" : "WarningButton");
        BtnConfirmRoster.IsEnabled = true;
        BtnConfirmRoster.IsHitTestVisible = !_sessionStarted && !_rosterConfirmed;
        BtnStartSession.IsEnabled = true;
        BtnStartSession.IsHitTestVisible = !_sessionStarted;
        BtnFillDemoRoster.Visibility = showDemoButton ? Visibility.Visible : Visibility.Collapsed;
        BtnFillDemoRoster.IsEnabled = !rosterLocked;
        RosterCardsItemsControl.IsEnabled = !rosterLocked;

        foreach (var card in _playerCards)
        {
            card.IsConfirmed = _rosterConfirmed;
        }

        SyncSidePanel();
    }

    private void RefreshPlayState()
    {
        var state = _engine.CurrentState;
        var isPlaying = state == GameState.Playing;
        var isReady = state == GameState.RoundReady;
        var isFinalDuel = state == GameState.FinalDuel;
        var displayPlayer = isFinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _engine.CurrentPlayer;

        TxtPlayCurrentPlayer.Text = displayPlayer ?? "—";
        TxtLastAction.Text = _engine.LastActionText;
        TxtTimer.Text = isFinalDuel
            ? "ДУЭЛЬ"
            : $"{Math.Max(_roundSecondsRemaining, 0) / 60}:{Math.Max(_roundSecondsRemaining, 0) % 60:00}";
        TxtQuestion.Text = _currentQuestion?.Text ?? "Вопрос появится здесь";
        TxtAnswer.Text = _currentQuestion?.Answer ?? "—";

        BtnStartClock.IsEnabled = isReady;
        BtnStartClockMain.IsEnabled = isReady;
        BtnReadyRound.IsEnabled = _sessionStarted && state is not GameState.Playing and not GameState.FinalDuel;
        BtnEndRound.IsEnabled = isPlaying;
        BtnCorrect.IsEnabled = isPlaying || isFinalDuel;
        BtnWrong.IsEnabled = isPlaying || isFinalDuel;
        BtnBank.IsEnabled = isPlaying;
        RefreshGameplayVisualChrome(state, isReady, isPlaying, isFinalDuel);
        RefreshBankChainVisuals();
        SyncSidePanel();
    }

    private void RefreshAnalyticsState()
    {
        var showVotingPanel = _engine.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion;
        AnalyticsVotePanel.Visibility = showVotingPanel ? Visibility.Visible : Visibility.Collapsed;
        UpdateRoundChipStyles(Math.Max(1, _engine.CurrentRound));

        if (_analyticsSnapshot is null)
        {
            TxtKpiRound.Text = "R0";
            TxtKpiAverageBank.Text = "0";
            TxtKpiStrongest.Text = "—";
            TxtKpiDuration.Text = "0:00";
            TxtPrediction.Text = "ПРОГНОЗ ВЫБЫВАНИЯ";
            TxtPredictionValue.Text = "—";
            TxtPredictionReason.Text = "Причина прогноза появится здесь.";
            SyncSidePanel();
            return;
        }

        TxtKpiRound.Text = $"R{_analyticsSnapshot.RoundNumber}";
        TxtKpiAverageBank.Text = _analyticsSnapshot.AverageBank.ToString("N0").Replace(",", " ");
        TxtKpiStrongest.Text = string.IsNullOrWhiteSpace(_analyticsSnapshot.StrongestLink)
            ? "—"
            : _analyticsSnapshot.StrongestLink;
        TxtKpiDuration.Text = $"{_analyticsSnapshot.RoundDurationSeconds / 60}:{_analyticsSnapshot.RoundDurationSeconds % 60:00}";
        TxtPrediction.Text = "ПРОГНОЗ ВЫБЫВАНИЯ";
        TxtPredictionValue.Text = string.IsNullOrWhiteSpace(_analyticsSnapshot.EliminationPrediction)
            ? "—"
            : _analyticsSnapshot.EliminationPrediction;
        TxtPredictionReason.Text = _analyticsSnapshot.EliminationReason;
        SyncSidePanel();
    }

    private void RefreshNavButtons()
    {
        var activeStyle = (Style)FindResource("NavButtonStyleActive");
        var defaultStyle = (Style)FindResource("NavButtonStyle");

        BtnNavSetup.Style = _currentView == "Setup" ? activeStyle : defaultStyle;
        BtnNavPlay.Style = _currentView == "Play" ? activeStyle : defaultStyle;
        BtnNavAnalytics.Style = _currentView == "Analytics" ? activeStyle : defaultStyle;
        BtnNavEditor.Style = _currentView == "Editor" ? activeStyle : defaultStyle;
        BtnNavSettings.Style = _currentView == "Settings" ? activeStyle : defaultStyle;
    }

    private void UpdateMonitor2ButtonState()
    {
        var hasSecondMonitor = TryGetSecondaryMonitorWorkArea() is not null;

        BtnAddSidePanel.Content = hasSecondMonitor ? "+ M2 [1]" : "M2 preview";

        BtnAddSidePanel.ToolTip = hasSecondMonitor
            ? (_sidePanel is null
                ? "Открыть дополнительный экран на втором мониторе."
                : "Monitor 2 уже открыт на дополнительном мониторе.")
            : (_sidePanel is null
                ? "Второй монитор не найден: откроется preview-окно на основном экране."
                : "Monitor 2 открыт в режиме preview на основном экране.");
    }

    private void RefreshDirectorPanelState()
    {
        var pillStyle = (Style)FindResource("SmallPillButton");
        var activePillStyle = (Style)FindResource("SmallPillButtonActive");
        var mutedBrush = new SolidColorBrush(Color.FromRgb(117, 128, 155));

        BtnScreenBroadcast.Style = pillStyle;
        BtnScreenAudience.Style = _audienceScreen is null ? pillStyle : activePillStyle;
        BtnLaunchHostScreen.Style = _hostScreen is null ? pillStyle : activePillStyle;
        BtnAddSidePanel.Style = _sidePanel is null ? pillStyle : activePillStyle;

        BtnScreenBroadcast.Content = "Трансляция";
        BtnScreenAudience.Content = "Зрители";
        BtnLaunchHostScreen.Content = "Ведущий";

        var launchedScreens = 0;
        var activeScreens = new List<string>();
        if (_audienceScreen is not null)
        {
            launchedScreens++;
            activeScreens.Add("Зрители");
        }

        if (_hostScreen is not null)
        {
            launchedScreens++;
            activeScreens.Add("Ведущий");
        }

        if (_sidePanel is not null)
        {
            launchedScreens++;
            activeScreens.Add("M2");
        }

        TxtScreenLaunchStatus.Text = launchedScreens switch
        {
            0 => "Экраны пока не запущены.",
            1 => $"Активен экран: {activeScreens[0]}.",
            _ => $"Активны экраны: {string.Join(", ", activeScreens)}."
        };

        TxtRoundControlStatus.Text = !_sessionStarted
            ? "Сначала запустите сессию."
            : _engine.CurrentState switch
            {
                GameState.RoundReady => "Раунд подготовлен. Можно запускать таймер.",
                GameState.Playing => "Раунд в эфире. Доступно завершение.",
                GameState.FinalDuel => "Идёт финальная дуэль.",
                _ => "Раунд можно подготовить кнопкой Ready."
            };
        TxtRoundControlStatus.Foreground = _sessionStarted
            ? (Brush)FindResource("AccentTealBrush")
            : mutedBrush;

        var introAvailable = _sessionStarted;
        TxtIntroStatus.Text = introAvailable
            ? "Открытие и интро готовы к запуску."
            : "Открытие и интро доступны после запуска сессии.";
        TxtIntroStatus.Foreground = introAvailable
            ? (Brush)FindResource("AccentTealBrush")
            : mutedBrush;

        BtnOpening.Opacity = introAvailable ? 1 : 0.9;
        BtnIntro1.Opacity = introAvailable ? 1 : 0.7;
        BtnIntro2.Opacity = introAvailable ? 1 : 0.7;
        BtnRules.Opacity = introAvailable ? 1 : 0.7;
    }

    private void SyncSidePanel()
    {
        if (_sidePanel is null)
        {
            return;
        }

        var roster = _playerCards
            .Where(card => !card.IsEmpty)
            .Select(card => card.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roster.Length == 0 && _sessionStarted)
        {
            roster = _engine.ActivePlayers
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        var currentPlayer = _engine.CurrentState == GameState.FinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _engine.CurrentPlayer;

        var activePlayers = _engine.ActivePlayers
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var playerRows = roster
            .Select(name =>
            {
                _engine.PlayerStatistics.TryGetValue(name, out var rounds);
                var allRounds = rounds?.Values ?? Enumerable.Empty<PlayerStats>();
                var correct = allRounds.Sum(stats => stats.CorrectAnswers);
                var wrong = allRounds.Sum(stats => stats.EffectiveWrongAnswers);

                return new SidePanelPlayerViewModel
                {
                    Name = name,
                    CorrectCount = correct,
                    WrongCount = wrong,
                    BankTotal = allRounds.Sum(stats => stats.BankedMoney),
                    SuccessRate = correct + wrong == 0
                        ? 0
                        : Math.Round((double)correct / (correct + wrong) * 100, 2),
                    IsCurrent = !string.IsNullOrWhiteSpace(currentPlayer) &&
                                name.Equals(currentPlayer, StringComparison.OrdinalIgnoreCase),
                    IsActive = !_sessionStarted || activePlayers.Contains(name),
                    IsEliminated = _sessionStarted && !activePlayers.Contains(name),
                    IsStrongest = !string.IsNullOrWhiteSpace(_analyticsSnapshot?.StrongestLink) &&
                                 name.Equals(_analyticsSnapshot.StrongestLink, StringComparison.OrdinalIgnoreCase),
                    IsWeakest = !string.IsNullOrWhiteSpace(_analyticsSnapshot?.WeakestLink) &&
                                name.Equals(_analyticsSnapshot.WeakestLink, StringComparison.OrdinalIgnoreCase),
                    IsPredicted = !string.IsNullOrWhiteSpace(_analyticsSnapshot?.EliminationPrediction) &&
                                  name.Equals(_analyticsSnapshot.EliminationPrediction, StringComparison.OrdinalIgnoreCase)
                };
            })
            .ToArray();

        var analyticsRows = (_analyticsSnapshot?.PlayerRows ?? Array.Empty<RoundPlayerAnalytics>())
            .Select(row => new SidePanelPlayerViewModel
            {
                Name = row.PlayerName,
                CorrectCount = row.Stats.CorrectAnswers,
                WrongCount = row.Stats.EffectiveWrongAnswers,
                BankTotal = row.Stats.BankedMoney,
                SuccessRate = row.Stats.SuccessPercentage,
                IsCurrent = !string.IsNullOrWhiteSpace(currentPlayer) &&
                            row.PlayerName.Equals(currentPlayer, StringComparison.OrdinalIgnoreCase),
                IsActive = !_sessionStarted || activePlayers.Contains(row.PlayerName),
                IsEliminated = _sessionStarted && !activePlayers.Contains(row.PlayerName),
                IsStrongest = row.IsStrongestLink,
                IsWeakest = row.IsWeakestLink,
                IsPredicted = row.IsEliminationPrediction
            })
            .ToArray();

        var currentPotentialBank = _engine.CurrentChainIndex <= 0
            ? 0
            : _engine.BankChain[Math.Min(_engine.CurrentChainIndex - 1, _engine.BankChain.Count - 1)];

        _sidePanel.UpdateSnapshot(new SidePanelSnapshot
        {
            SessionStatus = TxtSessionIndicator.Text,
            Phase = _engine.StatusDescription,
            CurrentState = _engine.CurrentState,
            RoundNumber = _engine.CurrentRound,
            TimerText = $"{Math.Max(_roundSecondsRemaining, 0) / 60}:{Math.Max(_roundSecondsRemaining, 0) % 60:00}",
            QuestionCounter = TxtQuestionCounter.Text,
            RoundBank = _engine.RoundBank,
            SavedRoundBank = _engine.SavedRoundBank,
            RoundBurned = _engine.RoundBurned,
            TotalBank = _engine.TotalBank,
            RoundTargetBank = _engine.MaxRoundBank,
            CurrentChainIndex = _engine.CurrentChainIndex,
            CurrentPotentialBank = currentPotentialBank,
            ActivePlayerCount = _sessionStarted ? _engine.ActivePlayers.Count : playerRows.Length,
            EliminatedPlayerCount = _sessionStarted ? Math.Max(0, playerRows.Length - _engine.ActivePlayers.Count) : 0,
            CurrentPlayer = currentPlayer,
            LastAction = _engine.LastActionText,
            QuestionText = _currentQuestion?.Text ?? "Вопрос появится здесь",
            AnswerText = _currentQuestion?.Answer ?? "—",
            StrongestLink = _analyticsSnapshot?.StrongestLink ?? _engine.LastStrongestLinkName,
            WeakestLink = _analyticsSnapshot?.WeakestLink ?? string.Empty,
            PredictionName = _analyticsSnapshot?.EliminationPrediction ?? string.Empty,
            PredictionReason = _analyticsSnapshot?.EliminationReason ?? string.Empty,
            PlayerRows = playerRows,
            AnalyticsRows = analyticsRows,
            RemoteUrl = _remoteUrl,
            RemoteStatus = _webRemote.StatusMessage,
            IsSessionStarted = _sessionStarted,
            IsLocalhostOnly = _webRemote.IsLocalhostOnly
        });
    }

    private bool PositionSidePanel(SidePanel panel)
    {
        var secondaryWorkArea = TryGetSecondaryMonitorWorkArea();
        if (secondaryWorkArea is Rect target)
        {
            panel.Left = target.Left;
            panel.Top = target.Top;
            panel.Width = target.Width;
            panel.Height = target.Height;
            panel.SetPreviewMode(false);
            return true;
        }

        var operatorBounds = new Rect(Left, Top, Math.Max(ActualWidth, Width), Math.Max(ActualHeight, Height));
        var previewBounds = MonitorLayoutHelper.CreatePreviewBounds(operatorBounds);
        panel.Left = previewBounds.Left;
        panel.Top = previewBounds.Top;
        panel.Width = previewBounds.Width;
        panel.Height = previewBounds.Height;
        panel.SetPreviewMode(true);
        return false;
    }

    private Rect? TryGetSecondaryMonitorWorkArea()
    {
        return MonitorLayoutHelper.FindSecondaryWorkArea(
            GetCurrentMonitorWorkArea(),
            GetAllMonitorWorkAreas());
    }

    private void OpenView(string view)
    {
        _currentView = view;
        SetupContext.Visibility = view == "Setup" ? Visibility.Visible : Visibility.Collapsed;
        PlayContext.Visibility = view == "Play" ? Visibility.Visible : Visibility.Collapsed;
        AnalyticsContext.Visibility = view == "Analytics" ? Visibility.Visible : Visibility.Collapsed;
        EditorContext.Visibility = view == "Editor" ? Visibility.Visible : Visibility.Collapsed;
        SettingsContext.Visibility = view == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        RefreshNavButtons();
    }

    private IReadOnlyList<Rect> GetAllMonitorWorkAreas()
    {
        var workAreas = new List<Rect>();
        var source = PresentationSource.FromVisual(this);
        var fromDevice = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;

        EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            (IntPtr monitorHandle, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData) =>
            {
                var info = new MONITORINFO
                {
                    cbSize = Marshal.SizeOf<MONITORINFO>()
                };

                if (!GetMonitorInfo(monitorHandle, ref info))
                {
                    return true;
                }

                var topLeft = fromDevice.Transform(new Point(info.rcWork.Left, info.rcWork.Top));
                var bottomRight = fromDevice.Transform(new Point(info.rcWork.Right, info.rcWork.Bottom));
                workAreas.Add(new Rect(topLeft, bottomRight));
                return true;
            },
            IntPtr.Zero);

        if (workAreas.Count == 0)
        {
            workAreas.Add(GetCurrentMonitorWorkArea());
        }

        return workAreas;
    }

    private void RefreshBankChainVisuals()
    {
        BankChainItemsControl.Items.Clear();

        var effectiveLevel = Math.Max(1, _engine.CurrentChainIndex);
        var activeIndex = _bankSteps.Count - effectiveLevel;

        for (var index = 0; index < _bankSteps.Count; index++)
        {
            var model = _bankSteps[index];
            model.IsActive = index == activeIndex;
            model.IsPassed = index > activeIndex && _engine.CurrentChainIndex > 0;

            var border = new Border
            {
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(14, 10, 14, 10),
                CornerRadius = new CornerRadius(18),
                BorderThickness = new Thickness(1),
                Background = model.IsActive
                    ? new LinearGradientBrush(
                        Color.FromRgb(142, 30, 30),
                        Color.FromRgb(198, 38, 38),
                        90)
                    : model.IsPassed
                        ? new SolidColorBrush(Color.FromRgb(36, 52, 82))
                        : new SolidColorBrush(Color.FromRgb(51, 59, 87)),
                BorderBrush = model.IsActive
                    ? new SolidColorBrush(Color.FromRgb(240, 75, 75))
                    : new SolidColorBrush(Color.FromRgb(51, 59, 87)),
                Child = new TextBlock
                {
                    Text = model.DisplayAmount,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            };

            BankChainItemsControl.Items.Add(border);
        }
    }

    private void UpdateRoundChipStyles(int activeRound)
    {
        foreach (var button in EnumerateVisualChildren<Button>(AnalyticsContext))
        {
            if (!int.TryParse(button.Tag?.ToString(), out var chipRound))
            {
                continue;
            }

            button.Style = (Style)FindResource(
                chipRound == activeRound
                    ? "RoundChipButtonStyleActive"
                    : "RoundChipButtonStyle");
        }
    }

    private static IEnumerable<T> EnumerateVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        if (parent is null)
        {
            yield break;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in EnumerateVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private void RefreshVoteEntriesVisuals()
    {
        VoteEntriesItemsControl.Items.Clear();

        foreach (var player in _engine.ActivePlayers)
        {
            var options = _engine.ActivePlayers
                .Where(candidate => !candidate.Equals(player, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var entry = new VoteEntryViewModel
            {
                PlayerName = player
            };

            foreach (var option in options)
            {
                entry.Options.Add(option);
            }

            var combo = new ComboBox
            {
                Width = 150,
                Background = (Brush)FindResource("PanelRaisedBrush"),
                Foreground = (Brush)FindResource("PrimaryTextBrush"),
                BorderBrush = (Brush)FindResource("BorderBrush"),
                ItemsSource = entry.Options
            };
            combo.SelectionChanged += (_, _) => entry.SelectedTarget = combo.SelectedItem as string;

            var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            grid.Children.Add(new TextBlock
            {
                Text = entry.PlayerName,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold
            });
            Grid.SetColumn(combo, 1);
            grid.Children.Add(combo);
            VoteEntriesItemsControl.Items.Add(grid);
        }
    }

    private void SyncHostScreen()
    {
        if (_hostScreen is null)
        {
            return;
        }

        _hostScreen.HandleCommand($"{GameCommands.State}|{_engine.CurrentState}");
        _hostScreen.HandleCommand($"{GameCommands.UpdateBank}|{_engine.CurrentChainIndex}|{_engine.RoundBank}");
        _hostScreen.HandleCommand($"{GameCommands.UpdateTimer}|{_roundSecondsRemaining}");
        _hostScreen.HandleCommand($"{GameCommands.CurrentPlayer}|{_engine.CurrentPlayer}");

        if (_currentQuestion is not null)
        {
            _hostScreen.HandleCommand($"{GameCommands.Question}|{_currentQuestion.Text}|{_currentQuestion.Answer}|{_questionNumber}");
        }
    }

    private void TopChrome_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleWindowState();
            return;
        }

        try
        {
            DragMove();
        }
        catch
        {
        }
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void BtnMaximize_Click(object sender, RoutedEventArgs e)
    {
        ToggleWindowState();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void BtnTakeScreenshot_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            UpdateLayout();
            Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            var bitmap = WindowScreenshotHelper.Capture(this);

            var screenshotFolder = ResolveScreenshotFolder();
            var screenshotPath = Path.Combine(
                screenshotFolder,
                $"WeakestLink_{DateTime.Now:yyyyMMdd_HHmmss}.png");

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (var fileStream = File.Create(screenshotPath))
            {
                encoder.Save(fileStream);
            }

            try
            {
                Clipboard.SetImage(bitmap);
                AppendLog($"Скриншот сохранён: {Path.GetFileName(screenshotPath)} и скопирован в буфер.");
            }
            catch
            {
                AppendLog($"Скриншот сохранён: {Path.GetFileName(screenshotPath)}.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Не удалось сохранить скриншот.\n{ex.Message}",
                "Скриншот",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void BtnShowQr_Click(object sender, RoutedEventArgs e)
    {
        if (QrPopup.IsOpen)
        {
            QrPopup.IsOpen = false;
            return;
        }

        _remoteUrl = _webRemote.GetDisplayUrl();

        if (string.IsNullOrWhiteSpace(_remoteUrl))
        {
            QrCodeImage.Source = null;
            TxtQrUrl.Text = "Веб-пульт не запущен";
            TxtQrHint.Visibility = Visibility.Collapsed;
        }
        else
        {
            QrCodeImage.Source = GenerateQrCode(_remoteUrl);
            TxtQrUrl.Text = _remoteUrl;
            TxtQrHint.Text = "С планшета: запустите от администратора.";
            TxtQrHint.Visibility = _webRemote.IsLocalhostOnly
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        QrPopup.IsOpen = true;
    }

    private BitmapImage? GenerateQrCode(string url)
    {
        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrData);
            var pngBytes = qrCode.GetGraphic(8);

            using var stream = new MemoryStream(pngBytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка QR: {ex.Message}");
            return null;
        }
    }

    private void ToggleWindowState()
    {
        if (_isPseudoMaximized)
        {
            MaxWidth = double.PositiveInfinity;
            MaxHeight = double.PositiveInfinity;
            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = _restoreBounds.Width;
            Height = _restoreBounds.Height;
            _isPseudoMaximized = false;
            return;
        }

        _restoreBounds = new Rect(Left, Top, ActualWidth, ActualHeight);

        var workArea = GetCurrentMonitorWorkArea();
        Left = workArea.Left;
        Top = workArea.Top;
        Width = workArea.Width;
        Height = workArea.Height;
        _isPseudoMaximized = true;
    }

    private void ConstrainToWorkArea()
    {
        var workArea = GetCurrentMonitorWorkArea();

        if (!_windowBoundsInitialized)
        {
            var restoreWidth = Math.Min(Width, workArea.Width);
            var restoreHeight = Math.Min(Height, workArea.Height);
            _restoreBounds = new Rect(
                workArea.Left + Math.Max(0, (workArea.Width - restoreWidth) / 2),
                workArea.Top + Math.Max(0, (workArea.Height - restoreHeight) / 2),
                restoreWidth,
                restoreHeight);
            _windowBoundsInitialized = true;
        }

        MaxWidth = workArea.Width;
        MaxHeight = workArea.Height;
        Left = workArea.Left;
        Top = workArea.Top;
        Width = workArea.Width;
        Height = workArea.Height;
        _isPseudoMaximized = true;
    }

    private Rect GetCurrentMonitorWorkArea()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero)
            {
                var monitor = MonitorFromWindow(handle, 2);
                if (monitor != IntPtr.Zero)
                {
                    var monitorInfo = new MONITORINFO();
                    monitorInfo.cbSize = Marshal.SizeOf<MONITORINFO>();

                    if (GetMonitorInfo(monitor, ref monitorInfo))
                    {
                        var source = PresentationSource.FromVisual(this);
                        var fromDevice = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
                        var topLeft = fromDevice.Transform(new Point(monitorInfo.rcWork.Left, monitorInfo.rcWork.Top));
                        var bottomRight = fromDevice.Transform(new Point(monitorInfo.rcWork.Right, monitorInfo.rcWork.Bottom));
                        var rect = new Rect(topLeft, bottomRight);

                        return new Rect(
                            rect.Left + WindowInset,
                            rect.Top + WindowInset,
                            Math.Max(0, rect.Width - (WindowInset * 2)),
                            Math.Max(0, rect.Height - (WindowInset * 2)));
                    }
                }
            }
        }
        catch
        {
        }

        var fallback = SystemParameters.WorkArea;
        return new Rect(
            fallback.Left + WindowInset,
            fallback.Top + WindowInset,
            Math.Max(0, fallback.Width - (WindowInset * 2)),
            Math.Max(0, fallback.Height - (WindowInset * 2)));
    }

    private static string ResolveScreenshotFolder()
    {
        return ResolveArtifactFolder("Screenshots");
    }

    private static string ResolveArtifactFolder(string folderName)
    {
        try
        {
            var appFolder = Path.Combine(AppContext.BaseDirectory, folderName);
            Directory.CreateDirectory(appFolder);
            return appFolder;
        }
        catch
        {
            var picturesFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                "WeakestLink",
                folderName);
            Directory.CreateDirectory(picturesFolder);
            return picturesFolder;
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr lprcClip,
        MonitorEnumProc lpfnEnum,
        IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    private delegate bool MonitorEnumProc(
        IntPtr hMonitor,
        IntPtr hdcMonitor,
        ref RECT lprcMonitor,
        IntPtr dwData);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}
