using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    private static readonly Duration MacroPadFeedbackDuration = TimeSpan.FromMilliseconds(90);
    private readonly ObservableCollection<PlayerCardModel> _playerCards = [];
    private readonly ObservableCollection<AnalyticsRowViewModel> _analyticsRows = [];
    private readonly ObservableCollection<QuestionEditorRowViewModel> _filteredQuestionRows = [];
    private readonly ObservableCollection<string> _logEntries = [];
    private readonly ObservableCollection<string> _visibleLogEntries = [];
    private readonly GameEngine _engine;
    private readonly QuestionProvider _questionProvider;
    private readonly GamePresetService _presetService;
    private readonly OperatorPanelSettingsStore _operatorSettingsStore;
    private readonly StatsAnalyzer _statsAnalyzer;
    private readonly GameServer _gameServer;
    private readonly IAudioManager _audioManager;
    private readonly DispatcherTimer _roundTimer;
    private readonly DispatcherTimer _votingTimer;
    private readonly List<BankStepModel> _bankSteps = [];
    private readonly List<QuestionEditorRowViewModel> _questionRows = [];
    private readonly Dictionary<string, int> _latestVoteCounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _latestVoteSelections = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _eliminationCandidates = [];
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
    private readonly List<GamePreset> _gamePresets = [];
    private readonly DispatcherTimer _footerNoticeTimer;
    private HostScreenPremium? _hostScreen;
    private BroadcastWindow? _broadcastWindow;
    private BroadcastWindow? _broadcastRenderSource;
    private AudienceScreen? _audienceScreen;
    private readonly List<SidePanel> _sidePanels = [];
    private readonly List<HostScreenPremium> _hostScreenMirrors = [];
    private readonly List<BroadcastWindow> _broadcastMirrors = [];
    private readonly List<AudienceScreen> _audienceMirrors = [];
    private GamePreset? _activePreset;
    private RoundAnalyticsSnapshot? _analyticsSnapshot;
    private QuestionData? _currentQuestion;
    private bool _rosterConfirmed;
    private bool _sessionStarted;
    private int _roundTotalSeconds;
    private int _roundSecondsRemaining;
    private int _voteSecondsRemaining;
    private int _questionNumber;
    private BroadcastVisualStyle _broadcastVisualStyle = BroadcastVisualStyle.Premium;
    private BroadcastElementMode _broadcastElementMode = BroadcastElementMode.Both;
    private bool _broadcastShowBankOverlay;
    private bool _broadcastForceRoundGraphics;
    private bool _broadcastForceDuelOverlay;
    private string _audioStatus = "idle";
    private string _currentView = "Setup";
    private string _lastNonSettingsView = "Setup";
    private string _currentDirectorPanelView = DirectorPanelViewAuto;
    private bool _directorPanelViewPinned;
    private bool _isApplyingOperatorSettings;
    private bool _isOperatorSettingsReady;
    private string _remoteUrl = string.Empty;
    private bool _isLogPanelOpen;
    private Rect _restoreBounds;
    private bool _isPseudoMaximized;
    private bool _windowBoundsInitialized;
    private bool _isShuttingDown;
    private bool _sidePanelAutoOpenAttempted;
    private bool _sidePanelSyncQueued;
    private FooterNoticeState? _footerNoticeOverride;
    private string _editorFilter = "All";
    private QuestionEditorRowViewModel? _selectedQuestionRow;
    private int _filmVotingStage;
    private bool _filmVotesAccepted;
    private bool _filmVotingCueStarted;
    // _isVotePopupOpen and _useInlineVotingCollectionVariant removed — votes collected via matrix
    private string _filmVoteResultsText = "Итоги появятся после принятия голосов.";
    private string _filmTieMessage = string.Empty;
    private string? _selectedEliminationPlayer;
    private string? _lastEliminatedPlayer;
    private string? _completedSessionWinnerName;
    private int _completedSessionWinnings;
    private bool _completedSessionReportExported;
    private string? _lastRegularQuestionText;
    private string? _lastRegularAnswerText;
    private string? _lastFinalQuestionText;
    private string? _lastFinalAnswerText;
    private bool _isEliminationPickerInteractive;
    private CancellationTokenSource? _roundStartDelayCts;
    private bool _awaitingFinalTransition;
    private bool _isFinalPreparationActive;
    private bool _isUpcomingRoundPrepOverlayDismissed;
    private bool _isFinalWinnerSummaryActive;
    private string? _selectedFinalStarter;
    private bool _isAwaitingNewTeamCreation;
    private const int PrefinalRoundNumber = 7;
    private const double WindowInset = 0;
    private const double AnalyticsGridHeaderHeight = 42;
    private const double AnalyticsGridRowHeight = 40;
    private const int AnalyticsGridMinVisibleRows = 4;
    private const int AnalyticsGridMaxVisibleRows = 8;
    private const int LogPanelVisibleEntryCount = 7;
    private const int RequiredRosterSlots = 8;
    private const string DirectorPanelViewAuto = "Auto";
    private const string DirectorPanelViewRound = "Round";
    private const string DirectorPanelViewScreens = "Screens";
    private const string DirectorPanelViewGraphics = "Graphics";
    private const string DirectorPanelViewShow = "Show";
    private const string DirectorPanelViewVoting = "Voting";

    private enum OperatorUiContext
    {
        Setup,
        Play,
        Voting,
        Service,
        Archive
    }

    private enum OperatorActionDeckMode
    {
        SetupChecklist,
        RoundControl,
        VotingControl,
        ServiceSummary,
        ArchiveSummary
    }

    private readonly record struct FooterNoticeState(
        string Label,
        Color Fill,
        Color Border,
        Color Text,
        Color Status);

    public OperatorPanel()
    {
        InitializeComponent();

        // Set taskbar icon — BitmapImage lets WPF pick the right frame per context
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Images", "New_Weakest_Link.ico");
            if (File.Exists(iconPath))
                Icon = new BitmapImage(new Uri(iconPath, UriKind.Absolute));
        }
        catch { }

        QrPopup.Opened += (_, _) => RefreshTopShellVisualChrome();
        QrPopup.Closed += (_, _) => RefreshTopShellVisualChrome();
        TxtPinCode.TextChanged += (_, _) =>
        {
            if (_isApplyingOperatorSettings)
            {
                return;
            }

            ApplyOperatorPanelPin(pushToSidePanel: true);

            if (_isOperatorSettingsReady)
            {
                SaveOperatorSettings();
            }
        };

        _engine = new GameEngine();
        _questionProvider = new QuestionProvider(AppContext.BaseDirectory);
        _presetService = new GamePresetService(AppContext.BaseDirectory);
        _operatorSettingsStore = new OperatorPanelSettingsStore(AppContext.BaseDirectory);
        _statsAnalyzer = new StatsAnalyzer(_engine);
        _gameServer = new GameServer();
        _audioManager = new AudioManager(AppContext.BaseDirectory);
        _webRemote = new WebRemoteController();
        ApplyOperatorSettings(_operatorSettingsStore.Load());
        _isOperatorSettingsReady = true;
        _webRemote.StateProvider = BuildWebRemoteStateSnapshot;
        _webRemote.VoteStateProvider = BuildWebRemoteVoteStateSnapshot;
        _roundTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _votingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _footerNoticeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(4200) };
        _footerNoticeTimer.Tick += (_, _) => ClearFooterNotice();

        SourceInitialized += OperatorPanel_SourceInitialized;
        Loaded += OperatorPanel_Loaded;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.D
                && System.Windows.Input.Keyboard.Modifiers == (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift))
            {
                RunLayoutDiagnostics();
                e.Handled = true;
            }
        };
        InitializeCollections();
        LoadGamePresets();
        HookEvents();

        string? startupWarning = null;

        try
        {
            _gameServer.Start();
        }
        catch (InvalidOperationException exception)
        {
            startupWarning = exception.Message;
            ObsidianMessageBox.Warn(this, $"{exception.Message}\nВнешние TCP-клиенты будут недоступны, пока порт не освободится.", "Weakest Link");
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

        // Автоматически открыть окно трансляции вместо Монитора 2
        BtnOpenBroadcast_Click(this, new RoutedEventArgs());
        _broadcastWindow?.SetFullscreen(true);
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

        RosterCardsItemsControl.ItemsSource = _playerCards;
        AnalyticsDataGrid.ItemsSource = _analyticsRows;
        QuestionsEditorDataGrid.ItemsSource = _filteredQuestionRows;
        LogEntriesItemsControl.ItemsSource = _visibleLogEntries;
        InitializeSessionArchiveView();
        EnsureBankStepsMatchEngineChain();
        RefreshBankChainVisuals();
        RefreshVoteEntriesVisuals();
        RebuildEliminationPicker();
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

    private void TriggerMacroPadFeedback(params Button?[] buttons)
    {
        foreach (var button in buttons)
        {
            if (button is null || button.Visibility != Visibility.Visible)
            {
                continue;
            }

            button.RenderTransformOrigin = new Point(0.5, 0.5);
            var transformGroup = button.RenderTransform as TransformGroup;
            if (transformGroup is null ||
                transformGroup.Children.Count != 2 ||
                transformGroup.Children[0] is not ScaleTransform ||
                transformGroup.Children[1] is not TranslateTransform)
            {
                transformGroup = new TransformGroup();
                transformGroup.Children.Add(new ScaleTransform(1.0, 1.0));
                transformGroup.Children.Add(new TranslateTransform(0, 0));
                button.RenderTransform = transformGroup;
            }

            var scaleTransform = (ScaleTransform)transformGroup.Children[0];
            var translateTransform = (TranslateTransform)transformGroup.Children[1];

            var scaleAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.952,
                Duration = MacroPadFeedbackDuration,
                AutoReverse = true,
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            var translateAnimation = new DoubleAnimation
            {
                From = 0.0,
                To = 2.4,
                Duration = MacroPadFeedbackDuration,
                AutoReverse = true,
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            var opacityAnimation = new DoubleAnimation
            {
                From = 1.0,
                To = 0.82,
                Duration = MacroPadFeedbackDuration,
                AutoReverse = true,
                EasingFunction = new CubicEase
                {
                    EasingMode = EasingMode.EaseOut
                }
            };

            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnimation, HandoffBehavior.SnapshotAndReplace);
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnimation, HandoffBehavior.SnapshotAndReplace);
            translateTransform.BeginAnimation(TranslateTransform.YProperty, translateAnimation, HandoffBehavior.SnapshotAndReplace);
            button.BeginAnimation(OpacityProperty, opacityAnimation, HandoffBehavior.SnapshotAndReplace);
        }
    }

    private void HandleWebRemoteCommand(string command)
    {
        if (HandlePayloadWebRemoteCommand(command))
        {
            return;
        }

        switch (command)
        {
            case "correct":
                TriggerMacroPadFeedback(BtnCorrect);
                BtnCorrect_Click(this, new RoutedEventArgs());
                break;
            case "wrong":
            case "pass":
                TriggerMacroPadFeedback(BtnWrong);
                BtnWrong_Click(this, new RoutedEventArgs());
                break;
            case "bank":
                TriggerMacroPadFeedback(BtnBank);
                BtnBank_Click(this, new RoutedEventArgs());
                break;
            case "start":
                BtnStartClock_Click(this, new RoutedEventArgs());
                break;
            case "ready":
                BtnReadyRound_Click(this, new RoutedEventArgs());
                break;
            case "endround":
                if (_engine.CurrentState == GameState.Playing)
                {
                    CompleteRoundAndShowSummary();
                }
                else
                {
                    BtnEndRound_Click(this, new RoutedEventArgs());
                }
                break;
            case "votestart":
                BtnStartVote_Click(this, new RoutedEventArgs());
                break;
            case "voteend":
                BtnAcceptVotes_Click(this, new RoutedEventArgs());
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
                if (!TryCloseRoundBlock())
                {
                    BtnReadyRound_Click(this, new RoutedEventArgs());
                }
                break;
            case "panic":
                BtnPanic_Click(this, new RoutedEventArgs());
                break;
            case "next":
            case "startduel":
                ExecuteWebRemoteNextQuestion();
                break;
            case "stopaudio":
                BtnStopAudio_Click(this, new RoutedEventArgs());
                break;
            default:
                AppendLog($"Web Remote: неизвестная команда '{command}'");
                break;
        }
    }

    private bool HandlePayloadWebRemoteCommand(string command)
    {
        if (command.StartsWith("eliminateplayer:", StringComparison.OrdinalIgnoreCase))
        {
            return SelectRemoteEliminationCandidate(command["eliminateplayer:".Length..]);
        }

        if (command.StartsWith("playervote:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = command.Split(':', 3, StringSplitOptions.None);
            if (parts.Length == 3)
            {
                ApplyRemoteVote(parts[1], parts[2]);
                return true;
            }
        }

        return false;
    }

    private void OperatorPanel_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isShuttingDown)
        {
            var message = _sessionStarted
                ? "Закрыть программу? Текущая сессия, эфирные окна и служебные панели будут закрыты."
                : "Закрыть программу? Все открытые окна и панели будут закрыты.";
            if (!ObsidianMessageBox.Confirm(this, message, "Выход из программы"))
            {
                e.Cancel = true;
                return;
            }
        }

        try
        {
            _isShuttingDown = true;
            SaveOperatorSettings();
            CancelPendingRoundStart();
            _roundTimer.Stop();
            _votingTimer.Stop();
            _webRemote.Dispose();
            _gameServer.Dispose();
            _audioManager.Dispose();
            _hostScreen?.Close();
            _broadcastWindow?.Close();
            _broadcastRenderSource?.Close();
            _audienceScreen?.Close();
            foreach (var screen in _hostScreenMirrors.ToArray())
            {
                screen.Close();
            }

            foreach (var screen in _broadcastMirrors.ToArray())
            {
                screen.Close();
            }

            foreach (var screen in _audienceMirrors.ToArray())
            {
                screen.Close();
            }

            foreach (var panel in _sidePanels.ToArray())
            {
                panel.Close();
            }
        }
        catch
        {
        }
    }

    private void RunLayoutDiagnostics()
    {
        var issues = LayoutDiagnostics.RunDiagnostics(this);
        var report = LayoutDiagnostics.FormatReport(issues);

        // Write to file
        var reportPath = Path.Combine(AppContext.BaseDirectory, $"layout_diag_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        File.WriteAllText(reportPath, report);
        AppendLog($"Layout diagnostics: {issues.Count} issue(s) → {Path.GetFileName(reportPath)}");

        // Also run on SidePanels if open
        foreach (var sp in _sidePanels.Where(s => s.IsVisible))
        {
            var spIssues = LayoutDiagnostics.RunDiagnostics(sp);
            if (spIssues.Count > 0)
            {
                File.AppendAllText(reportPath, "\n\n═══ MONITOR 2 ═══\n" + LayoutDiagnostics.FormatReport(spIssues));
                AppendLog($"Monitor 2 diagnostics: {spIssues.Count} issue(s)");
            }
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

        RefreshVisibleLogEntries();
    }

    private void ShowFooterInfo(string message, string label = "INFO", int durationMs = 4200)
    {
        ShowFooterNotice(
            message,
            label,
            new FooterNoticeState(
                label,
                Color.FromRgb(31, 45, 67),
                Color.FromRgb(76, 104, 156),
                Color.FromRgb(221, 229, 242),
                Color.FromRgb(167, 188, 219)),
            durationMs);
    }

    private void ShowFooterWarning(string message, string label = "СТОП", int durationMs = 4600)
    {
        ShowFooterNotice(
            message,
            label,
            new FooterNoticeState(
                label,
                Color.FromRgb(62, 46, 23),
                Color.FromRgb(156, 120, 61),
                Color.FromRgb(235, 216, 172),
                Color.FromRgb(218, 195, 149)),
            durationMs);
    }

    private void ShowFooterSuccess(string message, string label = "OK", int durationMs = 4200)
    {
        ShowFooterNotice(
            message,
            label,
            new FooterNoticeState(
                label,
                Color.FromRgb(25, 52, 43),
                Color.FromRgb(61, 124, 97),
                Color.FromRgb(181, 224, 206),
                Color.FromRgb(158, 205, 188)),
            durationMs);
    }

    private void ShowFooterNotice(string message, string label, FooterNoticeState notice, int durationMs)
    {
        AppendLog(message);
        _footerNoticeOverride = notice with { Label = label };
        _footerNoticeTimer.Stop();
        _footerNoticeTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1200, durationMs));
        RefreshFooterChrome();
        _footerNoticeTimer.Start();
    }

    private void ClearFooterNotice()
    {
        _footerNoticeTimer.Stop();
        if (_footerNoticeOverride is null)
        {
            return;
        }

        _footerNoticeOverride = null;
        RefreshFooterChrome();
    }

    private void ExecuteWebRemoteNextQuestion()
    {
        if (_engine.CurrentState == GameState.Playing)
        {
            LoadNextQuestion(false);
            AppendLog("Web Remote: переход к следующему вопросу.");
            return;
        }

        if (_engine.CurrentState == GameState.FinalDuel)
        {
            LoadNextQuestion(true);
            Broadcast($"{GameCommands.CurrentPlayer}|{_engine.FinalDuelCurrentPlayer}");
            AppendLog("Web Remote: следующий вопрос финальной дуэли.");
        }
    }

    private WebRemoteStateSnapshot BuildWebRemoteStateSnapshot()
    {
        var state = _engine.CurrentState;
        var currentPlayer = state == GameState.FinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _isFinalPreparationActive
                ? ResolvePreferredFinalStarter()
                : _awaitingFinalTransition
                    ? ResolveStrongestLinkForFinalSelection() ?? _engine.CurrentPlayer
            : _engine.CurrentPlayer;
        var finalists = GetFinalTransitionPlayers().ToArray();
        var votingPayload = state is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination
            ? CreateVotingBroadcastPayload()
            : null;
        var activePlayers = _sessionStarted
            ? _engine.ActivePlayers.ToArray()
            : _playerCards.Where(card => !card.IsEmpty).Select(card => card.Name).ToArray();

        return new WebRemoteStateSnapshot
        {
            GameState = state.ToString(),
            Question = _currentQuestion?.Text ?? string.Empty,
            Answer = _currentQuestion?.Answer ?? string.Empty,
            Timer = _awaitingFinalTransition || _isFinalPreparationActive
                ? "ФИНАЛ"
                : state switch
            {
                GameState.FinalDuel => "ДУЭЛЬ",
                GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination
                    => string.Empty,
                _ => $"{Math.Max(_roundSecondsRemaining, 0) / 60}:{Math.Max(_roundSecondsRemaining, 0) % 60:00}"
            },
            Bank = _engine.RoundBank.ToString("N0").Replace(",", " "),
            TotalBank = _engine.TotalBank.ToString("N0").Replace(",", " "),
            Round = _engine.CurrentRound,
            CurrentPlayer = currentPlayer ?? string.Empty,
            ActivePlayers = activePlayers,
            ChainIndex = _engine.CurrentChainIndex,
            IsActive = state is GameState.Playing or GameState.FinalDuel,
            IsPlaying = state == GameState.Playing,
            IsFinalDuel = state == GameState.FinalDuel,
            IsVoting = state is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.RoundSummary or GameState.Elimination,
            IsRoundReady = state == GameState.RoundReady,
            IsIdle = state == GameState.Idle && !_awaitingFinalTransition && !_isFinalPreparationActive,
            IsPreGame = state is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation,
            Finalist1 = finalists.ElementAtOrDefault(0) ?? string.Empty,
            Finalist2 = finalists.ElementAtOrDefault(1) ?? string.Empty,
            QuestionCount = _questionNumber,
            VotingStage = votingPayload?.State switch
            {
                nameof(GameState.Reveal) => "ВСКРЫТИЕ",
                nameof(GameState.Discussion) => "ВЕРДИКТ",
                nameof(GameState.Elimination) => "ВЫБЫВАНИЕ",
                _ when votingPayload is not null => $"ШАГ {Math.Clamp(votingPayload.Stage, 1, 4)}/4",
                _ => string.Empty
            },
            VotingTally = votingPayload?.TallyText ?? string.Empty,
            VotingTie = votingPayload?.TieMessage ?? string.Empty,
            SelectedEliminationPlayer = votingPayload?.SelectedPlayer ?? string.Empty,
            VotesAccepted = votingPayload?.VotesAccepted == true
        };
    }

    private void BtnToggleLogPanel_Click(object sender, RoutedEventArgs e)
    {
        _isLogPanelOpen = !_isLogPanelOpen;
        RefreshLogPanelState();
    }

    private void RefreshLogPanelState()
    {
        LogPanelBorder.Visibility = _isLogPanelOpen ? Visibility.Visible : Visibility.Collapsed;
        BtnToggleLogPanel.Style = (Style)FindResource(_isLogPanelOpen
            ? "FooterToggleButtonActiveStyle"
            : "FooterToggleButtonStyle");
        BtnToggleLogPanel.Opacity = _isLogPanelOpen ? 1 : 0.92;
        TxtLogHint.Foreground = BtnToggleLogPanel.Foreground;
        TxtLogHint.Text = _isLogPanelOpen ? "[>_] Скрыть" : "[>_] Логи";
        RefreshVisibleLogEntries();
        RefreshFooterChrome();
    }

    private void RefreshVisibleLogEntries()
    {
        _visibleLogEntries.Clear();
        foreach (var entry in _logEntries.Take(LogPanelVisibleEntryCount))
        {
            _visibleLogEntries.Add(entry);
        }
    }

    private void Broadcast(string message)
    {
        _gameServer.Broadcast(message);
        foreach (var screen in EnumerateHostScreens())
        {
            screen.HandleCommand(message);
        }

        foreach (var screen in EnumerateBroadcastWindows())
        {
            screen.HandleCommand(message);
        }

        foreach (var screen in EnumerateAudienceScreens())
        {
            screen.HandleCommand(message);
        }
    }

    private void ForEachPanel(Action<SidePanel> action)
    {
        foreach (var panel in _sidePanels.ToArray())
        {
            try
            {
                action(panel);
            }
            catch
            {
            }
        }
    }

    private void RequestSidePanelSync()
    {
        if (_sidePanels.Count == 0 || _isShuttingDown || _sidePanelSyncQueued)
        {
            return;
        }

        _sidePanelSyncQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            _sidePanelSyncQueued = false;

            if (_sidePanels.Count == 0 || _isShuttingDown)
            {
                return;
            }

            SyncSidePanel();
        }));
    }

    private void RefreshChrome()
    {
        var phaseText = _awaitingFinalTransition
            ? "Переход к финалу"
            : _isFinalPreparationActive
                ? "Подготовка к финалу"
                : _engine.StatusDescription;
        TxtSessionIndicator.Text = _sessionStarted ? "Сессия активна" : "Сессия неактивна";
        TxtSessionIndicator.Foreground = (Brush)FindResource("SecondaryTextBrush");
        SessionLedDot.Foreground = _sessionStarted
            ? new SolidColorBrush(Color.FromRgb(0x00, 0xCC, 0x66))
            : new SolidColorBrush(Color.FromRgb(0x99, 0x33, 0x33));
        TxtModeIndicator.Text = "Репетиция";
        ModeIndicatorBadge.Visibility = _sessionStarted ? Visibility.Collapsed : Visibility.Visible;
        BroadcastIndicatorBadge.Visibility = _sessionStarted ? Visibility.Visible : Visibility.Collapsed;
        TxtPhaseIndicator.Text = phaseText;
        TxtTopPhaseIndicator.Text = phaseText;
        var phaseBrush = ResolvePhaseIndicatorBrush();
        TxtPhaseIndicator.Foreground = phaseBrush;
        TxtTopPhaseIndicator.Foreground = phaseBrush;
        RefreshQuestionCounter();
        RefreshDirectorRoundStats();
        TxtTopRoundBank.Text = _engine.RoundBank.ToString("N0").Replace(",", " ");
        TxtTopTotalBank.Text = _engine.TotalBank.ToString("N0").Replace(",", " ");
        RefreshSettingsState();
        RefreshTopShellVisualChrome();
        RefreshNavButtons();
        RefreshFooterChrome();
        SyncBroadcastWindow();
        RequestSidePanelSync();
    }

    private Brush ResolvePhaseIndicatorBrush()
    {
        if (!_sessionStarted)
        {
            return (Brush)FindResource("SecondaryTextBrush");
        }

        if (_awaitingFinalTransition || _isFinalPreparationActive)
        {
            return (Brush)FindResource("AccentGoldBrush");
        }

        return _engine.CurrentState switch
        {
            GameState.FinalDuel => (Brush)FindResource("AccentGoldBrush"),
            GameState.Voting or GameState.Reveal or GameState.Discussion => (Brush)FindResource("AccentBlueBrush"),
            GameState.RoundReady or GameState.Playing => (Brush)FindResource("AccentTealBrush"),
            _ => (Brush)FindResource("PrimaryTextBrush")
        };
    }

    private void RefreshQuestionCounter()
    {
        var current = _sessionStarted ? _questionNumber : 0;
        var total = ResolveQuestionCounterTotal();
        var labelBrush = _sessionStarted
            ? new SolidColorBrush(Color.FromRgb(223, 231, 247))
            : new SolidColorBrush(Color.FromRgb(145, 154, 175));
        var accentBrush = _sessionStarted
            ? _engine.CurrentState == GameState.FinalDuel
                ? (Brush)FindResource("AccentGoldBrush")
                : (Brush)FindResource("AccentBlueBrush")
            : new SolidColorBrush(Color.FromRgb(124, 136, 164));
        var slashBrush = _sessionStarted
            ? new SolidColorBrush(Color.FromRgb(189, 197, 217))
            : new SolidColorBrush(Color.FromRgb(110, 120, 143));

        TxtQuestionCounterLabelRun.Foreground = labelBrush;
        TxtQuestionCounterCurrentRun.Foreground = accentBrush;
        TxtQuestionCounterSlashRun.Foreground = slashBrush;
        TxtQuestionCounterTotalRun.Foreground = accentBrush;
        TxtQuestionCounterCurrentRun.Text = current.ToString();
        TxtQuestionCounterTotalRun.Text = total.ToString();
    }

    private string GetQuestionCounterDisplayText()
    {
        var current = _sessionStarted ? _questionNumber : 0;
        var total = ResolveQuestionCounterTotal();
        return $"Вопрос {current}/{total}";
    }

    private int ResolveQuestionCounterTotal()
    {
        if (!_sessionStarted)
        {
            return 0;
        }

        return _engine.CurrentState == GameState.FinalDuel
            ? _questionProvider.FinalQuestions.Count
            : _questionProvider.Questions.Count;
    }

    private void RefreshSettingsState()
    {
        _remoteUrl = _webRemote.GetDisplayUrl();
        ApplyOperatorPanelPin(pushToSidePanel: false);
        RefreshLanguageButtons();
        // ChkInlineVotingCollectionVariant toggle removed — matrix-based collection is now default
        var hostScreenCount = GetHostScreenCount();
        var auxiliaryScreenCount = GetAdditionalStudioScreenCount();
        TxtServerStatus.Text = $"TCP сервер: {_gameServer.StatusMessage}";
        TxtHostStatus.Text = hostScreenCount == 0
            ? "Host screen: не открыт"
            : $"Host screen: активных окон — {hostScreenCount}";
        TxtWebRemoteStatus.Text = $"Web Remote: {_webRemote.StatusMessage}";
        TxtSidePanelStatus.Text = auxiliaryScreenCount == 0
            ? "Monitor 2 / Studio: окна не открыты"
            : $"Monitor 2 / Studio: активных окон — {auxiliaryScreenCount}";
        TxtAudioStatus.Text = $"Audio: {_audioStatus}";
        PushSettingsToSidePanel();
        RefreshDirectorPanelState();
    }

    private (string QuestionText, string AnswerText) ResolvePlayQuestionPayload(bool isFinalDuel)
    {
        var questionText = _currentQuestion?.Text?.Trim();
        var answerText = _currentQuestion?.Answer?.Trim();

        if (isFinalDuel)
        {
            if (!string.IsNullOrWhiteSpace(questionText))
            {
                _lastFinalQuestionText = questionText;
            }

            if (!string.IsNullOrWhiteSpace(answerText))
            {
                _lastFinalAnswerText = answerText;
            }

            return (
                string.IsNullOrWhiteSpace(questionText)
                    ? _lastFinalQuestionText ?? "Финальный вопрос загружается..."
                    : questionText,
                string.IsNullOrWhiteSpace(answerText)
                    ? _lastFinalAnswerText ?? "—"
                    : answerText);
        }

        if (!string.IsNullOrWhiteSpace(questionText))
        {
            _lastRegularQuestionText = questionText;
        }

        if (!string.IsNullOrWhiteSpace(answerText))
        {
            _lastRegularAnswerText = answerText;
        }

        return (
            string.IsNullOrWhiteSpace(questionText)
                ? _lastRegularQuestionText ?? "Вопрос появится здесь"
                : questionText,
            string.IsNullOrWhiteSpace(answerText)
                ? _lastRegularAnswerText ?? "—"
                : answerText);
    }

    private void ClearDisplayedQuestionCache(bool includeFinalDuel = true)
    {
        _lastRegularQuestionText = null;
        _lastRegularAnswerText = null;

        if (!includeFinalDuel)
        {
            return;
        }

        _lastFinalQuestionText = null;
        _lastFinalAnswerText = null;
    }

    private void RefreshSetupState()
    {
        var filled = GetFilledRosterCount();
        var hasFullRoster = HasFullRoster();
        var rosterLocked = _rosterConfirmed || _sessionStarted;
        var showDemoButton = !_sessionStarted;
        var hasCompletedWinner = !_sessionStarted && !string.IsNullOrWhiteSpace(_completedSessionWinnerName);
        var isFreshNextSessionSetup = hasCompletedWinner && _isAwaitingNewTeamCreation;
        var isDraftingNextSessionRoster = hasCompletedWinner && !_rosterConfirmed && !isFreshNextSessionSetup;
        var isReadyForNextSession = hasCompletedWinner && _rosterConfirmed;
        var isNewTeamStartBlocked = hasCompletedWinner && !_rosterConfirmed;

        TxtSetupRosterTitle.Text = hasCompletedWinner ? "Новая команда" : "Состав команды";
        TxtRosterCountBadge.Text = $"{filled} / {RequiredRosterSlots} игроков";
        RosterConfirmedBadge.Visibility = _rosterConfirmed ? Visibility.Visible : Visibility.Collapsed;
        SetupSessionWinnerBackdrop.Visibility = hasCompletedWinner ? Visibility.Visible : Visibility.Collapsed;
        SetupSessionWinnerBorder.Visibility = hasCompletedWinner ? Visibility.Visible : Visibility.Collapsed;
        SetupWinnerActionBar.Visibility = hasCompletedWinner ? Visibility.Visible : Visibility.Collapsed;
        SetupHeaderActionBar.Visibility = hasCompletedWinner ? Visibility.Collapsed : Visibility.Visible;
        TxtSetupSessionWinnerBadge.Text = hasCompletedWinner ? "СЕССИЯ ЗАВЕРШЕНА" : "ПОБЕДИТЕЛЬ СЕССИИ";
        TxtSetupSessionWinnerName.Text = hasCompletedWinner
            ? isReadyForNextSession
                ? "Новая команда готова"
                : isDraftingNextSessionRoster
                    ? "Идёт набор новой команды"
                    : "Соберите новую команду"
            : "—";
        TxtSetupSessionWinnerWinnings.Text = hasCompletedWinner ? FormatCurrency(_completedSessionWinnings) : "0 ₽";
        TxtSetupSessionWinnerHint.Text = hasCompletedWinner
            ? isFreshNextSessionSetup
                ? "Прошлая игра завершена. Предыдущий состав закрыт: соберите новую команду с нуля или загрузите готовый список."
                : isDraftingNextSessionRoster
                    ? "Сессия завершена. Сейчас идёт набор новой команды для следующей игры."
                    : "Новая команда собрана. Проверьте её и запускайте следующую сессию."
            : string.Empty;
        BtnSaveRoster.Content = isFreshNextSessionSetup
            ? "+ Создать новую команду"
            : hasCompletedWinner
                ? "Сохранить новую команду..."
                : "Сохранить состав...";
        BtnLoadRoster.Content = hasCompletedWinner ? "Загрузить новую команду..." : "Загрузить состав...";
        BtnFillDemoRoster.Content = hasCompletedWinner ? "Создать демо-команду" : "Демо-состав";
        BtnConfirmRoster.Content = _rosterConfirmed
            ? hasCompletedWinner
                ? "Команда утверждена"
                : "Утверждено"
            : hasCompletedWinner
                ? "Утвердить новую команду"
                : "Утвердить состав";
        BtnStartSession.Content = _sessionStarted
            ? "Сессия запущена"
            : isReadyForNextSession
                ? "Начать новую сессию"
                : isFreshNextSessionSetup
                    ? "Сначала соберите новую команду"
                    : isDraftingNextSessionRoster && hasFullRoster
                        ? "Сначала утвердите новую команду"
                        : isDraftingNextSessionRoster
                            ? "Дособерите новую команду"
                : "Начать сессию";
        BtnConfirmRoster.Style = (Style)FindResource("GhostButton");
        BtnStartSession.Style = (Style)FindResource("GhostButton");
        BtnConfirmRoster.IsEnabled = true;
        BtnConfirmRoster.IsHitTestVisible = !_sessionStarted && !_rosterConfirmed && hasFullRoster;
        BtnConfirmRoster.Opacity = _rosterConfirmed ? 0.96 : hasFullRoster ? 1 : 0.9;
        BtnStartSession.IsEnabled = true;
        BtnStartSession.IsHitTestVisible = !_sessionStarted && _rosterConfirmed && hasFullRoster;
        BtnStartSession.Opacity = _sessionStarted
            ? 0.98
            : isNewTeamStartBlocked
                ? 0.54
                : (_rosterConfirmed && hasFullRoster ? 1 : 0.9);
        BtnFillDemoRoster.Visibility = showDemoButton ? Visibility.Visible : Visibility.Collapsed;
        BtnFillDemoRoster.IsEnabled = !rosterLocked;
        BtnFillDemoRoster.Opacity = showDemoButton ? 1 : 0;
        BtnDebugRoundSeven.IsEnabled = true;
        BtnDebugRoundSeven.IsHitTestVisible = !_sessionStarted;
        BtnDebugRoundSeven.Opacity = _sessionStarted ? 0.86 : 1;
        BtnDebugFinalDuel.IsEnabled = true;
        BtnDebugFinalDuel.IsHitTestVisible = !_sessionStarted;
        BtnDebugFinalDuel.Opacity = _sessionStarted ? 0.86 : 1;
        SetupNewTeamPlaceholder.Visibility = isFreshNextSessionSetup ? Visibility.Visible : Visibility.Collapsed;
        RosterCardsItemsControl.Visibility = isFreshNextSessionSetup ? Visibility.Collapsed : Visibility.Visible;
        RosterCardsItemsControl.IsEnabled = !rosterLocked;
        RosterCardsItemsControl.Opacity = 1;

        foreach (var card in _playerCards)
        {
            card.IsConfirmed = _rosterConfirmed;
        }

        SyncMirroredSetupButton(BtnSaveRoster, BtnWinnerCreateTeam);
        SyncMirroredSetupButton(BtnLoadRoster, BtnWinnerLoadTeam);
        SyncMirroredSetupButton(BtnConfirmRoster, BtnWinnerConfirmRoster);
        SyncMirroredSetupButton(BtnStartSession, BtnWinnerStartSession);

        RequestSidePanelSync();
        RefreshContextualUi();
    }

    private static void SyncMirroredSetupButton(Button source, Button target)
    {
        target.Content = source.Content;
        target.Style = source.Style;
        target.IsEnabled = source.IsEnabled;
        target.IsHitTestVisible = source.IsHitTestVisible;
        target.Opacity = source.Opacity;
    }

    private int GetFilledRosterCount() => _playerCards.Count(card => !card.IsEmpty);

    private bool HasFullRoster() => GetFilledRosterCount() >= RequiredRosterSlots;

    private void RefreshPlayState()
    {
        var state = _engine.CurrentState;
        var isPlaying = state == GameState.Playing;
        var isReady = state == GameState.RoundReady;
        var isFinalDuel = state == GameState.FinalDuel;
        var isFinalTransition = _awaitingFinalTransition || _isFinalPreparationActive;
        var isUpcomingRoundPrep = _sessionStarted &&
                                  state == GameState.Idle &&
                                  !_awaitingFinalTransition &&
                                  !_isFinalPreparationActive;
        var displayPlayer = isFinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _isFinalPreparationActive
                ? ResolvePreferredFinalStarter() ?? "—"
                : _awaitingFinalTransition
                    ? ResolveStrongestLinkForFinalSelection() ?? _engine.CurrentPlayer
                    : isUpcomingRoundPrep
                        ? _engine.GetStartingPlayerForRound(Math.Max(1, _engine.CurrentRound + 1))
                    : _engine.CurrentPlayer;

        TxtPlayCurrentPlayer.Text = displayPlayer ?? "—";

        // Update inline player stats
        if (!string.IsNullOrWhiteSpace(displayPlayer) && _engine.CurrentState is GameState.Playing or GameState.FinalDuel)
        {
            var pStats = _engine.GetStatsForRound(displayPlayer, _engine.CurrentRound);
            TxtPlayPlayerCorrect.Text = pStats.CorrectAnswers.ToString();
            TxtPlayPlayerWrong.Text = pStats.IncorrectAnswers.ToString();
            PlayerStatsInline.Visibility = Visibility.Visible;
        }
        else
        {
            PlayerStatsInline.Visibility = Visibility.Collapsed;
        }

        TxtLastAction.Text = _engine.LastActionText;
        TxtTimer.Text = isFinalDuel
            ? "ДУЭЛЬ"
            : isFinalTransition
                ? "ФИНАЛ"
            : $"{Math.Max(_roundSecondsRemaining, 0) / 60}:{Math.Max(_roundSecondsRemaining, 0) % 60:00}";
        var (questionText, answerText) = ResolvePlayQuestionPayload(isFinalDuel);
        TxtQuestion.Text = questionText;
        TxtAnswer.Text = answerText;

        BtnStartClock.IsEnabled = true;
        BtnStartClock.IsHitTestVisible = isReady;
        BtnStartClock.Opacity = isReady ? 1 : 0.82;
        BtnStartClockMain.IsEnabled = true;
        BtnStartClockMain.IsHitTestVisible = isReady;
        BtnStartClockMain.Style = (Style)FindResource(
            isFinalDuel ? "PlayScenarioDuelButton"
            : isPlaying ? "PlayStartClockActiveButton"
            : isReady ? "PlayStartClockButton"
            : "PlayScenarioIdleButton");
        BtnStartClockMain.Opacity = isReady || isPlaying ? 1 : (_sessionStarted ? 0.9 : 0.86);
        var canPrepareRound = CanPrepareRoundNow();
        var canCloseRoundBlock = _sessionStarted && OperatorRoundFlowRules.CanCloseRoundBlock(state);

        BtnReadyRound.IsEnabled = true;
        BtnReadyRound.IsHitTestVisible = canPrepareRound;
        BtnReadyRound.Opacity = BtnReadyRound.IsHitTestVisible ? 1 : (_sessionStarted ? 0.84 : 0.8);
        BtnEndRound.IsEnabled = true;
        BtnEndRound.IsHitTestVisible = canCloseRoundBlock;
        BtnEndRound.Opacity = canCloseRoundBlock ? 1 : 0.82;
        BtnCorrect.IsEnabled = true;
        BtnWrong.IsEnabled = true;
        BtnBank.IsEnabled = true;
        BtnCorrect.IsHitTestVisible = isPlaying || isFinalDuel;
        BtnWrong.IsHitTestVisible = isPlaying || isFinalDuel;
        BtnBank.IsHitTestVisible = isPlaying;
        BtnCorrect.Opacity = isPlaying || isFinalDuel ? 1 : 0.84;
        BtnWrong.Opacity = isPlaying || isFinalDuel ? 1 : 0.84;
        BtnBank.Opacity = isPlaying ? 1 : 0.84;
        RefreshGameplayVisualChrome(state, isReady, isPlaying, isFinalDuel);
        RefreshBankChainVisuals();
        RefreshPlayOverlays();
        RequestSidePanelSync();
    }

    private void RefreshAnalyticsState()
    {
        var showVotingPanel = _engine.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination;
        FilmVotingPanel.Visibility = showVotingPanel ? Visibility.Visible : Visibility.Collapsed;
        RefreshAnalyticsGridLayout();
        UpdateRoundChipStyles(Math.Max(1, _engine.CurrentRound));
        RefreshFilmVotingPanelState();

        if (_analyticsSnapshot is null)
        {
            TxtKpiRound.Text = "R0";
            TxtKpiAverageBank.Text = "0";
            TxtKpiStrongest.Text = "—";
            TxtKpiDuration.Text = "0:00";
            TxtPrediction.Text = "ПРОГНОЗ ВЫБЫВАНИЯ";
            TxtPredictionValue.Text = "—";
            if (!showVotingPanel)
            {
                TxtPredictionReason.Text = "Причина прогноза появится здесь.";
            }

            RefreshAnalyticsVisualChrome(showVotingPanel);
            RequestSidePanelSync();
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
        if (!showVotingPanel)
        {
            TxtPredictionReason.Text = _analyticsSnapshot.EliminationReason;
        }

        RefreshAnalyticsVisualChrome(showVotingPanel);
        if (showVotingPanel)
        {
            BuildVotingMatrix();
            RefreshDirectorVotingSection();
        }
        RequestSidePanelSync();
    }

    private void RefreshAnalyticsGridLayout()
    {
        var rowCount = Math.Max(
            _analyticsRows.Count,
            Math.Max(
                _engine.ActivePlayers.Count,
                _playerCards.Count(card => !card.IsEmpty)));
        var visibleRows = Math.Clamp(rowCount, AnalyticsGridMinVisibleRows, AnalyticsGridMaxVisibleRows);

        var showVoting = FilmVotingPanel.Visibility == Visibility.Visible;
        if (showVoting)
        {
            // During voting: hide analytics table, KPI, export — matrix takes full space
            AnalyticsDataGrid.Visibility = Visibility.Collapsed;
            AnalyticsKpiRow.Visibility = Visibility.Collapsed;
            AnalyticsExportRow.Visibility = Visibility.Collapsed;
            AnalyticsDataGridRow.Height = new GridLength(0);
            AnalyticsFilmPanelRow.Height = new GridLength(1, GridUnitType.Star);
        }
        else
        {
            AnalyticsDataGrid.Visibility = Visibility.Visible;
            AnalyticsKpiRow.Visibility = Visibility.Visible;
            AnalyticsExportRow.Visibility = Visibility.Visible;
            AnalyticsDataGrid.Height = AnalyticsGridHeaderHeight + (visibleRows * AnalyticsGridRowHeight);
            AnalyticsDataGridRow.Height = new GridLength(1, GridUnitType.Star);
            AnalyticsFilmPanelRow.Height = new GridLength(0);
        }
    }

    private void RefreshNavButtons()
    {
        var activeStyle = (Style)FindResource("NavButtonStyleActive");
        var defaultStyle = (Style)FindResource("NavButtonStyle");

        BtnNavSetup.Style = _currentView == "Setup" ? activeStyle : defaultStyle;
        BtnNavPlay.Style = _currentView == "Play" ? activeStyle : defaultStyle;
        BtnNavAnalytics.Style = _currentView == "Analytics" ? activeStyle : defaultStyle;
        BtnNavSessions.Style = _currentView == "Sessions" ? activeStyle : defaultStyle;
        BtnNavEditor.Style = _currentView == "Editor" ? activeStyle : defaultStyle;
        BtnNavSettings.Style = _currentView == "Settings" ? activeStyle : defaultStyle;
    }

    private OperatorUiContext ResolveUiContext()
    {
        if (_currentView == "Sessions")
        {
            return OperatorUiContext.Archive;
        }

        if (_currentView == "Settings")
        {
            return OperatorUiContext.Service;
        }

        if (!_sessionStarted)
        {
            return _currentView switch
            {
                "Play" => OperatorUiContext.Play,
                "Setup" => OperatorUiContext.Setup,
                _ => OperatorUiContext.Setup
            };
        }

        return _engine.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination
            ? OperatorUiContext.Voting
            : OperatorUiContext.Play;
    }

    private void RefreshContextualUi()
    {
        var context = ResolveUiContext();
        RefreshTopChromeForContext(context);
        RefreshSideRailForContext(context);
        RefreshRightPanelForContext(context);
    }

    private void RefreshTopChromeForContext(OperatorUiContext context)
    {
        TopChromeModeDivider.Visibility = Visibility.Collapsed;
        TopChromeModeHost.Visibility = Visibility.Collapsed;
        TopChromePhaseDivider.Visibility = Visibility.Collapsed;
        TxtTopPhaseIndicator.Visibility = Visibility.Collapsed;
        TopQuestionCounterHost.Visibility = Visibility.Collapsed;
        TopChromeBankMetricsHost.Visibility = Visibility.Collapsed;
        TopChromePhaseHost.Visibility = Visibility.Collapsed;
        TopChromeSecondaryRow.Visibility = Visibility.Collapsed;

        BtnTakeScreenshot.Visibility = Visibility.Visible;
        BtnTopPanic.Visibility = Visibility.Visible;
        BtnTopStopAudio.Visibility = Visibility.Visible;
        BtnTopRestartRound.Visibility = Visibility.Visible;
        BtnTopCloseSession.Visibility = Visibility.Visible;
    }

    private void RefreshSideRailForContext(OperatorUiContext context)
    {
        switch (context)
        {
            case OperatorUiContext.Setup:
                ApplySideRailEmphasis(BtnNavSetup, "Setup", 1);
                ApplySideRailEmphasis(BtnNavPlay, "Play", 0.56);
                ApplySideRailEmphasis(BtnNavAnalytics, "Analytics", 0.56);
                ApplySideRailEmphasis(BtnNavSessions, "Sessions", 0.56);
                ApplySideRailEmphasis(BtnNavEditor, "Editor", 0.56);
                ApplySideRailEmphasis(BtnNavSettings, "Settings", 0.92);
                break;
            case OperatorUiContext.Archive:
                ApplySideRailEmphasis(BtnNavSetup, "Setup", 0.72);
                ApplySideRailEmphasis(BtnNavPlay, "Play", 0.58);
                ApplySideRailEmphasis(BtnNavAnalytics, "Analytics", 0.58);
                ApplySideRailEmphasis(BtnNavSessions, "Sessions", 1);
                ApplySideRailEmphasis(BtnNavEditor, "Editor", 0.58);
                ApplySideRailEmphasis(BtnNavSettings, "Settings", 0.74);
                break;
            case OperatorUiContext.Service:
                ApplySideRailEmphasis(BtnNavSetup, "Setup", 0.74);
                ApplySideRailEmphasis(BtnNavPlay, "Play", 0.58);
                ApplySideRailEmphasis(BtnNavAnalytics, "Analytics", 0.58);
                ApplySideRailEmphasis(BtnNavSessions, "Sessions", 0.58);
                ApplySideRailEmphasis(BtnNavEditor, "Editor", 0.92);
                ApplySideRailEmphasis(BtnNavSettings, "Settings", 1);
                break;
            case OperatorUiContext.Voting:
                ApplySideRailEmphasis(BtnNavSetup, "Setup", 0.62);
                ApplySideRailEmphasis(BtnNavPlay, "Play", 0.88);
                ApplySideRailEmphasis(BtnNavAnalytics, "Analytics", 0.96);
                ApplySideRailEmphasis(BtnNavSessions, "Sessions", 0.58);
                ApplySideRailEmphasis(BtnNavEditor, "Editor", 0.58);
                ApplySideRailEmphasis(BtnNavSettings, "Settings", 0.68);
                break;
            default:
                ApplySideRailEmphasis(BtnNavSetup, "Setup", 0.72);
                ApplySideRailEmphasis(BtnNavPlay, "Play", 1);
                ApplySideRailEmphasis(BtnNavAnalytics, "Analytics", 0.82);
                ApplySideRailEmphasis(BtnNavSessions, "Sessions", 0.58);
                ApplySideRailEmphasis(BtnNavEditor, "Editor", 0.64);
                ApplySideRailEmphasis(BtnNavSettings, "Settings", 0.72);
                break;
        }
    }

    private void ApplySideRailEmphasis(Button button, string viewKey, double passiveOpacity)
    {
        button.Opacity = string.Equals(_currentView, viewKey, StringComparison.Ordinal)
            ? 1
            : Math.Max(passiveOpacity, 0.78);
    }

    private OperatorActionDeckMode ResolveActionDeckMode(OperatorUiContext context)
    {
        return context switch
        {
            OperatorUiContext.Setup => OperatorActionDeckMode.SetupChecklist,
            OperatorUiContext.Voting => OperatorActionDeckMode.VotingControl,
            OperatorUiContext.Service => OperatorActionDeckMode.ServiceSummary,
            OperatorUiContext.Archive => OperatorActionDeckMode.ArchiveSummary,
            _ => OperatorActionDeckMode.RoundControl
        };
    }

    private void RefreshRightPanelForContext(OperatorUiContext context)
    {
        var rightPanelContext = _currentView == "Settings"
            ? OperatorUiContext.Setup
            : context;
        var deckMode = ResolveActionDeckMode(rightPanelContext);
        var isSettingsView = _currentView == "Settings";

        _directorPanelViewPinned = false;

        TxtDirectorSidebarEyebrow.Visibility = Visibility.Visible;
        TxtDirectorSidebarTitle.Visibility = Visibility.Visible;
        TxtDirectorSidebarSubtitle.Visibility = Visibility.Visible;
        DirectorSidebarTabsHost.Visibility = Visibility.Collapsed;
        DirectorCurrentPlayerCard.Visibility = Visibility.Collapsed;
        DirectorScreensSectionBorder.Visibility = Visibility.Collapsed;
        DirectorShowSectionHost.Visibility = Visibility.Collapsed;
        var showGraphicsInline = deckMode is OperatorActionDeckMode.RoundControl;
        DirectorGraphicsSectionBorder.Visibility = showGraphicsInline ? Visibility.Visible : Visibility.Collapsed;
        DirectorRoundSectionBorder.Visibility = deckMode == OperatorActionDeckMode.RoundControl ? Visibility.Visible : Visibility.Collapsed;
        DirectorRoundStatsBorder.Visibility = deckMode == OperatorActionDeckMode.RoundControl && _sessionStarted ? Visibility.Visible : Visibility.Collapsed;
        DirectorVotingSectionBorder.Visibility = deckMode == OperatorActionDeckMode.VotingControl ? Visibility.Visible : Visibility.Collapsed;
        DirectorSetupChecklistBorder.Visibility = deckMode == OperatorActionDeckMode.SetupChecklist ? Visibility.Visible : Visibility.Collapsed;
        DirectorArchiveSummaryBorder.Visibility = deckMode == OperatorActionDeckMode.ArchiveSummary ? Visibility.Visible : Visibility.Collapsed;
        DirectorServiceSummaryBorder.Visibility = !isSettingsView && deckMode == OperatorActionDeckMode.ServiceSummary
            ? Visibility.Visible
            : Visibility.Collapsed;

        RefreshActionUtilityStrip(rightPanelContext);

        switch (deckMode)
        {
            case OperatorActionDeckMode.SetupChecklist:
                TxtDirectorSidebarEyebrow.Text = "ПОДГОТОВКА";
                TxtDirectorSidebarTitle.Text = !_sessionStarted && !string.IsNullOrWhiteSpace(_completedSessionWinnerName)
                    ? "Новая сессия"
                    : "Чек-лист запуска";
                TxtDirectorSidebarSubtitle.Text = !_sessionStarted && !string.IsNullOrWhiteSpace(_completedSessionWinnerName)
                    ? "Прошлая игра завершена. Соберите новую команду перед следующим запуском."
                    : "Спокойный режим для набора состава и стартовой подготовки без лишней режиссуры.";
                RefreshSetupChecklist();
                break;
            case OperatorActionDeckMode.ServiceSummary:
                TxtDirectorSidebarEyebrow.Text = "СИСТЕМА";
                TxtDirectorSidebarTitle.Text = "Служебная сводка";
                TxtDirectorSidebarSubtitle.Text = "Сервисные статусы и действия остаются под рукой, но не засоряют live-управление.";
                RefreshServiceSummary();
                break;
            case OperatorActionDeckMode.ArchiveSummary:
                TxtDirectorSidebarEyebrow.Text = "АРХИВ";
                TxtDirectorSidebarTitle.Text = "Сессии и рапорты";
                TxtDirectorSidebarSubtitle.Text = "Каталог завершённых игр и быстрый просмотр состава прямо внутри панели.";
                RefreshSessionArchiveSidebar();
                break;
            case OperatorActionDeckMode.VotingControl:
                TxtDirectorSidebarEyebrow.Text = "ГОЛОСОВАНИЕ";
                TxtDirectorSidebarTitle.Text = "Сценарий голосования";
                TxtDirectorSidebarSubtitle.Text = "Только шаги голосования и быстрые экраны или сервис.";
                _currentDirectorPanelView = DirectorPanelViewVoting;
                break;
            default:
                TxtDirectorSidebarEyebrow.Text = "LIVE";
                TxtDirectorSidebarTitle.Text = "Сценарий раунда";
                TxtDirectorSidebarSubtitle.Text = "Основной экран остаётся пультом действий: только управление раундом и мгновенный доступ к утилитам.";
                _currentDirectorPanelView = DirectorPanelViewRound;
                break;
        }
    }

    private void RefreshActionUtilityStrip(OperatorUiContext context)
    {
        var showUtilityStrip = context is OperatorUiContext.Play or OperatorUiContext.Voting or OperatorUiContext.Service;

        DirectorUtilityStripBorder.Visibility = showUtilityStrip
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (!showUtilityStrip)
        {
            AddSidePanelPopup.IsOpen = false;
            ServiceActionsPopup.IsOpen = false;
            return;
        }

        var showScreensButton = context is OperatorUiContext.Play or OperatorUiContext.Voting;
        BtnUtilityScreens.Visibility = showScreensButton ? Visibility.Visible : Visibility.Collapsed;
        BtnUtilityScreens.IsEnabled = showScreensButton;
        BtnUtilityScreens.IsHitTestVisible = showScreensButton;
        BtnUtilityScreens.Opacity = showScreensButton ? 1 : 0;
        BtnUtilityScreens.Content = "Экраны";
        BtnUtilityScreens.ToolTip = "Открыть студийные экраны и Monitor 2.";

        BtnUtilityService.Visibility = Visibility.Visible;
        BtnUtilityService.Content = context == OperatorUiContext.Service ? "Действия" : "Сервис";
        BtnUtilityService.ToolTip = "Открыть сервисные действия.";

        SyncPopupActionState(BtnPopupStopAudio, BtnStopAudio);
        SyncPopupActionState(BtnPopupRestartRound, BtnRestartRound);
        SyncPopupActionState(BtnPopupCloseSession, BtnCloseSession);
        SyncPopupActionState(BtnPopupPanic, BtnPanic);

        var hasServiceAction = BtnPopupStopAudio.IsHitTestVisible ||
            BtnPopupRestartRound.IsHitTestVisible ||
            BtnPopupCloseSession.IsHitTestVisible ||
            BtnPopupPanic.IsHitTestVisible;

        BtnUtilityService.IsEnabled = true;
        BtnUtilityService.IsHitTestVisible = hasServiceAction;
        BtnUtilityService.Opacity = hasServiceAction ? 1 : 0.82;

        if (!showScreensButton)
        {
            AddSidePanelPopup.IsOpen = false;
        }

        if (!hasServiceAction)
        {
            ServiceActionsPopup.IsOpen = false;
        }
    }

    private void RefreshDirectorRoundStats()
    {
        if (!_sessionStarted)
        {
            TxtDirectorStatRound.Text = "—";
            TxtDirectorStatQuestion.Text = "—";
            TxtDirectorStatRoundBank.Text = "0 ₽";
            TxtDirectorStatTotalBank.Text = "0 ₽";
            return;
        }

        TxtDirectorStatRound.Text = _engine.CurrentState == GameState.FinalDuel
            ? "ДУЭЛЬ"
            : $"R{Math.Max(_engine.CurrentRound, 1)}";
        TxtDirectorStatQuestion.Text = Math.Max(_questionNumber, 0).ToString();
        TxtDirectorStatRoundBank.Text = $"{_engine.RoundBank.ToString("N0").Replace(",", " ")} ₽";
        TxtDirectorStatTotalBank.Text = $"{_engine.TotalBank.ToString("N0").Replace(",", " ")} ₽";
    }

    private static void SyncPopupActionState(Button popupButton, Button sourceButton)
    {
        var isAvailable = sourceButton.IsHitTestVisible;
        popupButton.IsEnabled = true;
        popupButton.IsHitTestVisible = isAvailable;
        popupButton.Opacity = isAvailable ? 1 : 0.8;
    }

    private void RefreshSetupChecklist()
    {
        var filled = GetFilledRosterCount();
        var totalSlots = RequiredRosterSlots;
        var hasFullRoster = HasFullRoster();
        var launchedScreens = GetBroadcastScreenCount() + GetAudienceScreenCount() + GetHostScreenCount() + _sidePanels.Count;
        var hasCompletedWinner = !_sessionStarted && !string.IsNullOrWhiteSpace(_completedSessionWinnerName);
        var isFreshNextSessionSetup = hasCompletedWinner && _isAwaitingNewTeamCreation;
        var isDraftingNextSessionRoster = hasCompletedWinner && !_rosterConfirmed && !isFreshNextSessionSetup;
        var isReadyForNextSession = hasCompletedWinner && _rosterConfirmed && hasFullRoster;

        TxtSetupChecklistSummary.Text = isFreshNextSessionSetup
            ? "Прошлая сессия завершена. Предыдущий состав очищен: соберите новую команду с нуля или загрузите готовый список."
            : isDraftingNextSessionRoster
                ? "Идёт набор новой команды. Заполните слоты и утвердите состав перед следующим запуском."
                : isReadyForNextSession
                    ? "Новая команда собрана. Осталось запустить следующую сессию и при необходимости проверить студийные экраны."
                    : _rosterConfirmed
                        ? "Состав собран. Осталось запустить сессию и при необходимости проверить студийные экраны."
                        : "Держим фокус только на составе: заполните слоты, утвердите список и затем запускайте сессию.";

        RefreshSetupChecklistStep(
            SetupChecklistStep1Border,
            TxtSetupChecklistStep1,
            TxtSetupChecklistBadge1, "1",
            hasFullRoster,
            isFreshNextSessionSetup
                ? "Прошлый состав закрыт. Добавьте первого игрока в новую команду."
                : filled switch
                {
                    0 => "Пока не добавлено ни одного игрока.",
                    _ when hasFullRoster => $"Все {totalSlots} мест заполнены.",
                    _ => $"Заполнено {filled} из {totalSlots} мест."
                });

        RefreshSetupChecklistStep(
            SetupChecklistStep2Border,
            TxtSetupChecklistStep2,
            TxtSetupChecklistBadge2, "2",
            _rosterConfirmed && hasFullRoster,
            isFreshNextSessionSetup
                ? "После нового набора подтвердите новую команду."
                : _rosterConfirmed
                    ? "Состав утверждён."
                    : !hasFullRoster
                        ? $"Сначала заполните все {totalSlots} мест."
                        : hasCompletedWinner
                            ? "После проверки нажмите «Утвердить новую команду»."
                            : "После проверки нажмите «Утвердить состав».");

        RefreshSetupChecklistStep(
            SetupChecklistStep3Border,
            TxtSetupChecklistStep3,
            TxtSetupChecklistBadge3, "3",
            _sessionStarted,
            isFreshNextSessionSetup
                ? $"Новая сессия откроется после набора {totalSlots} игроков и утверждения состава."
                : _sessionStarted
                    ? "Сессия уже запущена."
                    : _rosterConfirmed && hasFullRoster
                        ? hasCompletedWinner
                            ? "Можно переходить к запуску новой сессии."
                            : "Можно переходить к запуску сессии."
                        : hasCompletedWinner
                            ? $"Новая сессия станет доступна после полного состава {totalSlots}/{totalSlots} и утверждения."
                            : $"Сессия станет доступна после полного состава {totalSlots}/{totalSlots} и утверждения.");

        RefreshSetupChecklistStep(
            SetupChecklistStep4Border,
            TxtSetupChecklistStep4,
            TxtSetupChecklistBadge4, "4",
            launchedScreens > 0,
            launchedScreens > 0
                ? BuildStudioScreensSummary()
                : "Опционально: откройте нужные студийные экраны заранее.");
    }

    private void RefreshSetupChecklistStep(Border border, TextBlock statusBlock, TextBlock badgeBlock, string stepNumber, bool isComplete, string statusText)
    {
        statusBlock.Text = statusText;
        var inactiveTextBrush = (Brush)FindResource("SetupChecklistCaptionBrush");
        var inactiveBorderBrush = (Brush)FindResource("SetupChecklistBorderBrush");
        var inactiveBackgroundBrush = (Brush)FindResource("SetupChecklistSurfaceBrush");
        var completeTextBrush = (Brush)FindResource("SetupChecklistCompleteTextBrush");
        var completeBorderBrush = (Brush)FindResource("SetupChecklistCompleteBorderBrush");
        var completeBackgroundBrush = (Brush)FindResource("SetupChecklistCompleteSurfaceBrush");

        statusBlock.Foreground = isComplete
            ? completeTextBrush
            : inactiveTextBrush;
        border.BorderBrush = isComplete
            ? completeBorderBrush
            : inactiveBorderBrush;
        border.Background = isComplete
            ? completeBackgroundBrush
            : inactiveBackgroundBrush;

        if (isComplete)
        {
            badgeBlock.Text = "\uE73E"; // checkmark
            badgeBlock.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
            badgeBlock.FontSize = 13;
            badgeBlock.Foreground = completeTextBrush;
        }
        else
        {
            badgeBlock.Text = stepNumber;
            badgeBlock.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            badgeBlock.FontSize = 11;
            badgeBlock.Foreground = (Brush)FindResource("SetupChecklistBadgeTextBrush");
        }
    }

    private void RefreshServiceSummary()
    {
        TxtServiceSummaryLead.Text = _currentView == "Settings"
            ? "Основные статусы собраны рядом, пока детальные параметры открыты в центре."
            : "Сервисный режим оставляет под рукой только короткую техническую сводку.";
        TxtServiceTcpValue.Text = _gameServer.StatusMessage;
        TxtServiceRemoteValue.Text = _webRemote.StatusMessage;
        TxtServiceAudioValue.Text = _audioStatus;
        TxtServiceScreensValue.Text = BuildStudioScreensSummary();
        TxtServiceSummaryNote.Text = _currentView == "Settings"
            ? "Полные настройки доступны в основной панели."
            : "Для детальной настройки переключитесь в «Настройки» на левой рейке.";
    }

    private string BuildStudioScreensSummary()
    {
        var activeScreens = new List<string>();
        var totalScreens = 0;
        AppendStudioScreenLabel(activeScreens, "трансляция", GetBroadcastScreenCount(), ref totalScreens);
        AppendStudioScreenLabel(activeScreens, "студ. статистика", GetAudienceScreenCount(), ref totalScreens);
        AppendStudioScreenLabel(activeScreens, "ведущий", GetHostScreenCount(), ref totalScreens);
        AppendStudioScreenLabel(activeScreens, "M2", _sidePanels.Count, ref totalScreens);

        return totalScreens switch
        {
            0 => "экраны не открыты",
            1 => $"активно: {activeScreens[0]}",
            _ => $"активно {totalScreens}: {string.Join(", ", activeScreens)}"
        };
    }

    private static void AppendStudioScreenLabel(ICollection<string> target, string label, int count, ref int totalScreens)
    {
        if (count <= 0)
        {
            return;
        }

        totalScreens += count;
        target.Add(count == 1 ? label : $"{label}×{count}");
    }

    private void UpdateMonitor2ButtonState()
    {
        var hasSecondMonitor = TryGetSecondaryMonitorWorkArea() is not null;
        var hasAvailableMonitor = TryGetAvailableSidePanelWorkArea() is not null;
        var panelCount = GetAdditionalStudioScreenCount();

        BtnAddSidePanel.Content = hasSecondMonitor
            ? $"+ Экраны [{panelCount}]"
            : $"Preview [{panelCount}]";

        BtnAddSidePanel.ToolTip = hasSecondMonitor
            ? hasAvailableMonitor
                ? "Открыть ещё один студийный экран на свободном мониторе: Monitor 2, трансляцию, ведущего или статистику."
                : "Свободный монитор не найден: следующее окно откроется в preview на основном экране."
            : "Второй монитор не найден: следующее окно откроется в preview на основном экране.";
    }

    private void RefreshDirectorPanelState()
    {
        var directorCommandStyle = (Style)FindResource("DirectorActionButton");
        var directorIconStyle = (Style)FindResource("DirectorIconCommandButton");
        var directorIconActiveStyle = (Style)FindResource("DirectorIconCommandButtonActive");
        var directorReadyStyle = (Style)FindResource("DirectorReadyButton");
        var directorStartStyle = (Style)FindResource("DirectorStartButton");
        var directorTransitionStyle = (Style)FindResource("DirectorTransitionButton");
        var mutedBrush = new SolidColorBrush(Color.FromRgb(117, 128, 155));
        var currentState = _engine.CurrentState;
        var finalFlowLocked = _awaitingFinalTransition || _isFinalPreparationActive;
        var canPrepareRound = CanPrepareRoundNow();
        var canStartRound = _sessionStarted && currentState == GameState.RoundReady;
        var canCloseRoundBlock = _sessionStarted && OperatorRoundFlowRules.CanCloseRoundBlock(currentState);
        var sidePanelCount = _sidePanels.Count;
        var broadcastCount = GetBroadcastScreenCount();
        var audienceCount = GetAudienceScreenCount();
        var hostScreenCount = GetHostScreenCount();
        var additionalStudioCount = GetAdditionalStudioScreenCount();

        BtnScreenBroadcast.Style = broadcastCount == 0 ? directorIconStyle : directorIconActiveStyle;
        BtnScreenAudience.Style = audienceCount == 0 ? directorIconStyle : directorIconActiveStyle;
        BtnLaunchHostScreen.Style = hostScreenCount == 0 ? directorIconStyle : directorIconActiveStyle;
        BtnAddSidePanel.Style = additionalStudioCount == 0 ? directorIconStyle : directorIconActiveStyle;
        BtnReadyRound.Style = canPrepareRound ? directorReadyStyle : directorCommandStyle;
        BtnStartClock.Style = canStartRound ? directorStartStyle : directorCommandStyle;
        BtnEndRound.Style = canCloseRoundBlock ? directorTransitionStyle : directorCommandStyle;
        BtnEndRound.Content = "Завершить блок";
        ConfigureDirectorRoundActionsLayout(canPrepareRound, canStartRound, canCloseRoundBlock);

        BtnScreenBroadcast.Content = broadcastCount > 1 ? $"Трансляция [{broadcastCount}]" : "Трансляция";
        BtnScreenAudience.Content = audienceCount > 1 ? $"Студийная статистика [{audienceCount}]" : "Студийная статистика";
        BtnLaunchHostScreen.Content = hostScreenCount > 1 ? $"Ведущий [{hostScreenCount}]" : "Ведущий";

        var launchedScreens = 0;
        var activeScreens = new List<string>();
        if (broadcastCount > 0)
        {
            launchedScreens += broadcastCount;
            activeScreens.Add(broadcastCount == 1 ? "Трансляция" : $"Трансляция×{broadcastCount}");
        }

        if (audienceCount > 0)
        {
            launchedScreens += audienceCount;
            activeScreens.Add(audienceCount == 1 ? "Студийная статистика" : $"Студийная статистика×{audienceCount}");
        }

        if (hostScreenCount > 0)
        {
            launchedScreens += hostScreenCount;
            activeScreens.Add(hostScreenCount == 1 ? "Ведущий" : $"Ведущий×{hostScreenCount}");
        }

        if (sidePanelCount > 0)
        {
            launchedScreens += sidePanelCount;
            activeScreens.Add(sidePanelCount == 1 ? "M2" : $"M2×{sidePanelCount}");
        }

        TxtScreenLaunchStatus.Text = launchedScreens switch
        {
            0 => "Экраны пока не запущены.",
            1 => $"Активен экран: {activeScreens[0]}.",
            _ => $"Активны экраны: {string.Join(", ", activeScreens)}."
        };
        TxtScreenLaunchStatus.Foreground = launchedScreens > 0
            ? (Brush)FindResource("AccentTealBrush")
            : mutedBrush;

        BtnScreenBroadcast.IsEnabled = true;
        BtnScreenBroadcast.IsHitTestVisible = true;
        BtnScreenBroadcast.Opacity = 1;
        BtnScreenAudience.IsEnabled = true;
        BtnScreenAudience.IsHitTestVisible = true;
        BtnScreenAudience.Opacity = 1;
        BtnLaunchHostScreen.IsEnabled = true;
        BtnLaunchHostScreen.IsHitTestVisible = true;
        BtnLaunchHostScreen.Opacity = 1;
        BtnAddSidePanel.IsEnabled = true;
        BtnAddSidePanel.IsHitTestVisible = true;
        BtnAddSidePanel.Opacity = 1;
        UpdateMonitor2ButtonState();

        TxtRoundControlStatus.Text = !_sessionStarted
            ? "Сначала запустите сессию."
            : finalFlowLocked
                ? _isFinalPreparationActive
                    ? "Идёт подготовка финальной дуэли. Выберите первого отвечающего и подтвердите запуск."
                    : "Префинальный раунд завершён. Переведите игру к финальной дуэли."
            : currentState switch
            {
                GameState.Idle => "Раунд можно подготовить кнопкой Ready.",
                GameState.RoundReady when IsPrefinalRound => "Готов префинальный 7-й раунд: голосование отключено, заработанный банк будет удвоен.",
                GameState.RoundReady => "Раунд подготовлен. Можно запускать таймер.",
                GameState.Playing when IsPrefinalRound => "Идёт префинальный 7-й раунд. Голосования больше не будет: заработанный банк удвоится.",
                GameState.Playing => "Раунд в эфире. Переход к итогам идёт по таймеру или удалённой команде.",
                GameState.RoundSummary => "Раунд завершён. Переход к голосованию доступен на итоговом экране.",
                GameState.Voting => "Идёт голосование. Управление раундом временно заблокировано.",
                GameState.Reveal => "Идёт вскрытие табличек. Переходы управляются в блоке голосования.",
                GameState.Discussion => "Идёт обсуждение. Вердикт выносится в блоке голосования.",
                GameState.Elimination => "Игрок исключён. Сначала закройте блок, после этого снова станет доступен Ready.",
                GameState.FinalDuel => "Идёт финальная дуэль.",
                _ => "Раунд можно подготовить кнопкой Ready."
            };
        TxtRoundControlStatus.Foreground = !_sessionStarted
            ? mutedBrush
            : finalFlowLocked
                ? (Brush)FindResource("AccentGoldBrush")
            : currentState == GameState.RoundReady
                ? (Brush)FindResource("AccentBlueBrush")
                : currentState == GameState.RoundSummary
                    ? (Brush)FindResource("AccentGoldBrush")
                    : currentState is GameState.Voting or GameState.Reveal or GameState.Discussion
                        ? (Brush)FindResource("AccentBlueBrush")
                : currentState == GameState.FinalDuel
                    ? (Brush)FindResource("AccentGoldBrush")
                    : (Brush)FindResource("AccentTealBrush");

        var introAvailable = _sessionStarted;
        BtnOpening.Style = introAvailable ? directorStartStyle : directorCommandStyle;
        TxtIntroStatus.Text = introAvailable
            ? "Открытие и интро готовы к запуску."
            : "Открытие и интро доступны после запуска сессии.";
        TxtIntroStatus.Foreground = introAvailable
            ? (Brush)FindResource("AccentTealBrush")
            : mutedBrush;
        RefreshBroadcastGraphicsControls();

        BtnOpening.IsEnabled = true;
        BtnIntro1.IsEnabled = true;
        BtnIntro2.IsEnabled = true;
        BtnRules.IsEnabled = true;
        BtnOpening.IsHitTestVisible = introAvailable;
        BtnIntro1.IsHitTestVisible = introAvailable;
        BtnIntro2.IsHitTestVisible = introAvailable;
        BtnRules.IsHitTestVisible = introAvailable;
        BtnOpening.Opacity = introAvailable ? 1 : 0.82;
        BtnIntro1.Opacity = introAvailable ? 1 : 0.82;
        BtnIntro2.Opacity = introAvailable ? 1 : 0.82;
        BtnRules.Opacity = introAvailable ? 1 : 0.82;

        var canRestartRound = _sessionStarted && currentState is not GameState.FinalDuel && !finalFlowLocked;
        var canCloseSession = _sessionStarted;
        var audioActive = _roundTimer.IsEnabled ||
            _votingTimer.IsEnabled ||
            !string.Equals(_audioStatus, "idle", StringComparison.OrdinalIgnoreCase);
        var showGraphicsSection = launchedScreens > 0;
        var showIntroSection = !_sessionStarted ||
            currentState is GameState.Idle or GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation;
        var showServiceSection = _sessionStarted || audioActive;
        var showShowSection = showIntroSection || showServiceSection;

        BtnStopAudio.IsEnabled = true;
        BtnStopAudio.IsHitTestVisible = audioActive;
        BtnStopAudio.Opacity = audioActive ? 1 : 0.82;
        BtnRestartRound.IsEnabled = true;
        BtnRestartRound.IsHitTestVisible = canRestartRound;
        BtnRestartRound.Opacity = canRestartRound ? 1 : 0.82;
        BtnCloseSession.IsEnabled = true;
        BtnCloseSession.IsHitTestVisible = canCloseSession;
        BtnCloseSession.Opacity = canCloseSession ? 1 : 0.82;
        BtnPanic.IsEnabled = true;
        BtnPanic.IsHitTestVisible = _sessionStarted || audioActive;
        BtnPanic.Opacity = BtnPanic.IsHitTestVisible ? 1 : 0.84;
        RefreshTopChromeQuickActions();
        ConfigureDirectorServiceActionsLayout(audioActive, canRestartRound, canCloseSession, _sessionStarted || audioActive);
        RefreshDirectorPanelNavigation(showGraphicsSection, showIntroSection, showServiceSection, showShowSection);
        DirectorRoundStatusBorder.Visibility = _sessionStarted &&
            (finalFlowLocked ||
             currentState is GameState.RoundSummary or GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination or GameState.FinalDuel)
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorScreensStatusBorder.Visibility = launchedScreens > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorIntroStatusBorder.Visibility = currentState is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation
            ? Visibility.Visible
            : Visibility.Collapsed;

        RefreshDirectorSectionChrome(currentState, launchedScreens, introAvailable);
        RefreshDirectorCurrentPlayerCard();
        RefreshContextualUi();
    }

    private void RefreshDirectorCurrentPlayerCard()
    {
        // Player stats now shown inline in the main play area, not on director panel
        DirectorCurrentPlayerCard.Visibility = Visibility.Collapsed;
    }

    private void RefreshDirectorPanelNavigation(bool showGraphicsSection, bool showIntroSection, bool showServiceSection, bool showShowSection)
    {
        var showVotingSection = _engine.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination;
        var selectedView = ResolveDirectorPanelView(showGraphicsSection, showShowSection, showVotingSection);
        var activeStyle = (Style)FindResource("DirectorActionButtonActive");
        var defaultStyle = (Style)FindResource("DirectorActionButton");

        _currentDirectorPanelView = selectedView;

        BtnDirectorViewRound.Style = selectedView == DirectorPanelViewRound ? activeStyle : defaultStyle;
        BtnDirectorViewScreens.Style = selectedView == DirectorPanelViewScreens ? activeStyle : defaultStyle;
        BtnDirectorViewGraphics.Style = selectedView == DirectorPanelViewGraphics ? activeStyle : defaultStyle;
        BtnDirectorViewShow.Style = selectedView == DirectorPanelViewShow ? activeStyle : defaultStyle;
        BtnDirectorViewVoting.Style = selectedView == DirectorPanelViewVoting ? activeStyle : defaultStyle;

        BtnDirectorViewRound.IsEnabled = true;
        BtnDirectorViewRound.IsHitTestVisible = true;
        BtnDirectorViewRound.Opacity = 1;
        BtnDirectorViewScreens.IsEnabled = true;
        BtnDirectorViewScreens.IsHitTestVisible = true;
        BtnDirectorViewScreens.Opacity = 1;
        BtnDirectorViewGraphics.IsEnabled = true;
        BtnDirectorViewGraphics.IsHitTestVisible = showGraphicsSection;
        BtnDirectorViewGraphics.Opacity = showGraphicsSection ? 1 : 0.82;
        BtnDirectorViewShow.IsEnabled = true;
        BtnDirectorViewShow.IsHitTestVisible = showShowSection;
        BtnDirectorViewShow.Opacity = showShowSection ? 1 : 0.82;
        BtnDirectorViewVoting.IsEnabled = true;
        BtnDirectorViewVoting.IsHitTestVisible = showVotingSection;
        BtnDirectorViewVoting.Opacity = showVotingSection ? 1 : 0.82;

        DirectorRoundSectionBorder.Visibility = selectedView == DirectorPanelViewRound
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorRoundStatsBorder.Visibility = selectedView == DirectorPanelViewRound && _sessionStarted
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorScreensSectionBorder.Visibility = selectedView == DirectorPanelViewScreens
            ? Visibility.Visible
            : Visibility.Collapsed;
        // Graphics section visibility is now managed inline by RefreshRightPanelForContext
        DirectorShowSectionHost.Visibility = selectedView == DirectorPanelViewShow && showShowSection
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorVotingSectionBorder.Visibility = selectedView == DirectorPanelViewVoting && showVotingSection
            ? Visibility.Visible
            : Visibility.Collapsed;
        DirectorIntroSectionBorder.Visibility = showIntroSection ? Visibility.Visible : Visibility.Collapsed;
        DirectorServiceSectionBorder.Visibility = showServiceSection ? Visibility.Visible : Visibility.Collapsed;
    }

    private string ResolveDirectorPanelView(bool showGraphicsSection, bool showShowSection, bool showVotingSection)
    {
        if (_directorPanelViewPinned &&
            IsDirectorPanelViewAvailable(_currentDirectorPanelView, showGraphicsSection, showShowSection, showVotingSection))
        {
            return _currentDirectorPanelView;
        }

        if (_directorPanelViewPinned)
        {
            _directorPanelViewPinned = false;
        }

        return ResolveDefaultDirectorPanelView(showGraphicsSection, showShowSection, showVotingSection);
    }

    private string ResolveDefaultDirectorPanelView(bool showGraphicsSection, bool showShowSection, bool showVotingSection)
    {
        var currentState = _engine.CurrentState;

        if (showVotingSection &&
            currentState is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination)
        {
            return DirectorPanelViewVoting;
        }

        if (showShowSection &&
            (!_sessionStarted ||
             currentState is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation))
        {
            return DirectorPanelViewShow;
        }

        if (_sessionStarted)
        {
            return DirectorPanelViewRound;
        }

        if (showGraphicsSection)
        {
            return DirectorPanelViewGraphics;
        }

        return DirectorPanelViewScreens;
    }

    private static bool IsDirectorPanelViewAvailable(string view, bool showGraphicsSection, bool showShowSection, bool showVotingSection)
    {
        return view switch
        {
            DirectorPanelViewGraphics => showGraphicsSection,
            DirectorPanelViewShow => showShowSection,
            DirectorPanelViewVoting => showVotingSection,
            DirectorPanelViewRound or DirectorPanelViewScreens => true,
            _ => false
        };
    }

    private void SelectDirectorPanelView(string view)
    {
        _currentDirectorPanelView = view;
        _directorPanelViewPinned = true;
        RefreshDirectorPanelState();
    }

    private void BtnDirectorViewRound_Click(object sender, RoutedEventArgs e) => SelectDirectorPanelView(DirectorPanelViewRound);

    private void BtnDirectorViewScreens_Click(object sender, RoutedEventArgs e) => SelectDirectorPanelView(DirectorPanelViewScreens);

    private void BtnDirectorViewGraphics_Click(object sender, RoutedEventArgs e) => SelectDirectorPanelView(DirectorPanelViewGraphics);

    private void BtnDirectorViewShow_Click(object sender, RoutedEventArgs e) => SelectDirectorPanelView(DirectorPanelViewShow);

    private void BtnDirectorViewVoting_Click(object sender, RoutedEventArgs e) => SelectDirectorPanelView(DirectorPanelViewVoting);

    private void ConfigureDirectorRoundActionsLayout(bool showReadyAction, bool showStartAction, bool showEndAction)
    {
        DirectorRoundActionsGrid.Visibility = showReadyAction || showStartAction || showEndAction
            ? Visibility.Visible
            : Visibility.Collapsed;

        BtnReadyRound.Visibility = showReadyAction ? Visibility.Visible : Visibility.Collapsed;
        BtnStartClock.Visibility = showStartAction ? Visibility.Visible : Visibility.Collapsed;
        BtnEndRound.Visibility = showEndAction ? Visibility.Visible : Visibility.Collapsed;

        if (showReadyAction && !showStartAction && !showEndAction)
        {
            Grid.SetRow(BtnReadyRound, 0);
            Grid.SetColumn(BtnReadyRound, 0);
            Grid.SetColumnSpan(BtnReadyRound, 2);
            BtnReadyRound.Margin = new Thickness(0);
            return;
        }

        if (!showReadyAction && showStartAction && !showEndAction)
        {
            Grid.SetRow(BtnStartClock, 0);
            Grid.SetColumn(BtnStartClock, 0);
            Grid.SetColumnSpan(BtnStartClock, 2);
            BtnStartClock.Margin = new Thickness(0);
            return;
        }

        if (!showReadyAction && !showStartAction && showEndAction)
        {
            Grid.SetRow(BtnEndRound, 0);
            Grid.SetColumn(BtnEndRound, 0);
            Grid.SetColumnSpan(BtnEndRound, 2);
            BtnEndRound.Margin = new Thickness(0);
            return;
        }

        Grid.SetRow(BtnReadyRound, 0);
        Grid.SetColumn(BtnReadyRound, 0);
        Grid.SetColumnSpan(BtnReadyRound, 1);
        BtnReadyRound.Margin = new Thickness(0, 0, 8, 0);

        Grid.SetRow(BtnStartClock, 0);
        Grid.SetColumn(BtnStartClock, 1);
        Grid.SetColumnSpan(BtnStartClock, 1);
        BtnStartClock.Margin = new Thickness(0);

        Grid.SetRow(BtnEndRound, 1);
        Grid.SetColumn(BtnEndRound, 0);
        Grid.SetColumnSpan(BtnEndRound, 2);
        BtnEndRound.Margin = new Thickness(0, 8, 0, 0);
    }

    private void ConfigureDirectorServiceActionsLayout(bool showStopAudioAction, bool showRestartRoundAction, bool showCloseSessionAction, bool showPanicAction)
    {
        DirectorServiceActionsGrid.Visibility = showRestartRoundAction
            ? Visibility.Visible
            : Visibility.Collapsed;

        BtnStopAudio.Visibility = Visibility.Collapsed;
        BtnRestartRound.Visibility = showRestartRoundAction ? Visibility.Visible : Visibility.Collapsed;
        BtnCloseSession.Visibility = showCloseSessionAction ? Visibility.Visible : Visibility.Collapsed;
        BtnPanic.Visibility = Visibility.Collapsed;

        BtnCloseSession.Margin = DirectorServiceActionsGrid.Visibility == Visibility.Visible
            ? new Thickness(0, 8, 0, 0)
            : new Thickness(0);

        if (showRestartRoundAction)
        {
            Grid.SetColumn(BtnRestartRound, 0);
            Grid.SetColumnSpan(BtnRestartRound, 2);
            BtnRestartRound.Margin = new Thickness(0);
            return;
        }
    }

    private void RefreshTopChromeQuickActions()
    {
        BtnTopStopAudio.IsEnabled = true;
        BtnTopStopAudio.IsHitTestVisible = true;
        BtnTopStopAudio.Opacity = 1;
        BtnTopRestartRound.IsEnabled = true;
        BtnTopRestartRound.IsHitTestVisible = true;
        BtnTopRestartRound.Opacity = 1;
        BtnTopCloseSession.IsEnabled = true;
        BtnTopCloseSession.IsHitTestVisible = true;
        BtnTopCloseSession.Opacity = 1;
        BtnTopPanic.IsEnabled = true;
        BtnTopPanic.IsHitTestVisible = true;
        BtnTopPanic.Opacity = 1;
    }

    private void SyncSidePanel()
    {
        if (_sidePanels.Count == 0)
        {
            return;
        }

        var requiresBroadcastCapture = _sidePanels.Any(panel => panel.RequiresBroadcastCapture);
        if (!requiresBroadcastCapture && _broadcastRenderSource is not null)
        {
            _broadcastRenderSource.Close();
        }

        var currentPlayer = _engine.CurrentState == GameState.FinalDuel
            ? _engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer
            : _isFinalPreparationActive
                ? ResolvePreferredFinalStarter()
                : _awaitingFinalTransition
                    ? ResolveStrongestLinkForFinalSelection() ?? _engine.CurrentPlayer
                    : _engine.CurrentPlayer;

        var roster = BuildSidePanelRoster(currentPlayer, preferActivePlayers: false);
        var liveRoster = BuildSidePanelRoster(currentPlayer, preferActivePlayers: true);

        var activePlayers = _engine.ActivePlayers
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var currentRound = Math.Max(_engine.CurrentRound, 0);
        var roundStats = liveRoster
            .Select(name => (Name: name, Stats: _engine.GetStatsForRound(name, currentRound)))
            .ToArray();
        var liveStrongestLink = ResolveLiveStrongestLink(roundStats);
        var liveWeakestLink = ResolveLiveWeakestLink(roundStats, liveStrongestLink);
        var useCompletedAnalytics = _analyticsSnapshot is not null &&
            _engine.CurrentState is GameState.RoundSummary or GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination;
        var analyticsSnapshot = useCompletedAnalytics ? _analyticsSnapshot : null;
        var strongestLink = string.IsNullOrWhiteSpace(analyticsSnapshot?.StrongestLink)
            ? liveStrongestLink
            : analyticsSnapshot.StrongestLink;
        var weakestLink = string.IsNullOrWhiteSpace(analyticsSnapshot?.WeakestLink)
            ? liveWeakestLink
            : analyticsSnapshot.WeakestLink;
        var predictionName = analyticsSnapshot?.EliminationPrediction ?? string.Empty;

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
                    IsStrongest = !string.IsNullOrWhiteSpace(strongestLink) &&
                                 name.Equals(strongestLink, StringComparison.OrdinalIgnoreCase),
                    IsWeakest = !string.IsNullOrWhiteSpace(weakestLink) &&
                                name.Equals(weakestLink, StringComparison.OrdinalIgnoreCase),
                    IsPredicted = !string.IsNullOrWhiteSpace(predictionName) &&
                                  name.Equals(predictionName, StringComparison.OrdinalIgnoreCase)
                };
            })
            .ToArray();

        var liveRows = liveRoster
            .Select(name =>
            {
                var stats = roundStats.First(row => row.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Stats;
                return new SidePanelPlayerViewModel
                {
                    Name = name,
                    CorrectCount = stats.CorrectAnswers,
                    WrongCount = stats.EffectiveWrongAnswers,
                    BankTotal = stats.BankedMoney,
                    SuccessRate = stats.SuccessPercentage,
                    IsCurrent = !string.IsNullOrWhiteSpace(currentPlayer) &&
                                name.Equals(currentPlayer, StringComparison.OrdinalIgnoreCase),
                    IsActive = !_sessionStarted || activePlayers.Contains(name),
                    IsEliminated = _sessionStarted && !activePlayers.Contains(name),
                    IsStrongest = !string.IsNullOrWhiteSpace(strongestLink) &&
                                 name.Equals(strongestLink, StringComparison.OrdinalIgnoreCase),
                    IsWeakest = !string.IsNullOrWhiteSpace(weakestLink) &&
                                name.Equals(weakestLink, StringComparison.OrdinalIgnoreCase),
                    IsPredicted = !string.IsNullOrWhiteSpace(predictionName) &&
                                  name.Equals(predictionName, StringComparison.OrdinalIgnoreCase)
                };
            })
            .ToArray();

        var analyticsRows = analyticsSnapshot is not null
            ? analyticsSnapshot.PlayerRows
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
                .ToArray()
            : liveRows;

        var currentPotentialBank = BankChainProgress.GetNextTargetAmount(_engine.BankChain, _engine.CurrentChainIndex);
        var votingPayload = _engine.CurrentState is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination
            ? CreateVotingBroadcastPayload()
            : null;
        var finalists = _engine.Finalists
            .Take(2)
            .ToArray();
        var finalistOneResults = finalists.Length > 0
            ? _engine.GetFinalDuelResults(finalists[0])
            : Array.Empty<bool?>();
        var finalistTwoResults = finalists.Length > 1
            ? _engine.GetFinalDuelResults(finalists[1])
            : Array.Empty<bool?>();
        var broadcastCapture = requiresBroadcastCapture
            ? CaptureWindowContent(GetBroadcastCaptureSourceWindow())
            : null;
        var (displayQuestionText, displayAnswerText) = ResolvePlayQuestionPayload(_engine.CurrentState == GameState.FinalDuel);

        var snapshot = new SidePanelSnapshot
        {
            SessionStatus = TxtSessionIndicator.Text,
            Phase = _engine.StatusDescription,
            CurrentState = _engine.CurrentState,
            RoundNumber = _engine.CurrentRound,
            TimerText = _awaitingFinalTransition || _isFinalPreparationActive
                ? "ФИНАЛ"
                : $"{Math.Max(_roundSecondsRemaining, 0) / 60}:{Math.Max(_roundSecondsRemaining, 0) % 60:00}",
            QuestionCounter = GetQuestionCounterDisplayText(),
            RoundBank = _engine.RoundBank,
            SavedRoundBank = _engine.SavedRoundBank,
            RoundBurned = _engine.RoundBurned,
            TotalBank = _engine.TotalBank,
            RoundTargetBank = _engine.MaxRoundBank,
            CurrentChainIndex = _engine.CurrentChainIndex,
            CurrentPotentialBank = currentPotentialBank,
            BankChain = _engine.BankChain.ToArray(),
            ActivePlayerCount = _sessionStarted ? _engine.ActivePlayers.Count : playerRows.Length,
            EliminatedPlayerCount = _sessionStarted ? Math.Max(0, playerRows.Length - _engine.ActivePlayers.Count) : 0,
            CurrentPlayer = currentPlayer,
            LastAction = _engine.LastActionText,
            QuestionText = displayQuestionText,
            AnswerText = displayAnswerText,
            StrongestLink = strongestLink,
            WeakestLink = weakestLink,
            PredictionName = predictionName,
            PredictionReason = analyticsSnapshot?.EliminationReason ?? string.Empty,
            PlayerRows = playerRows,
            LiveRows = liveRows,
            AnalyticsRows = analyticsRows,
            Finalists = finalists,
            FinalDuelCurrentPlayer = _engine.FinalDuelCurrentPlayer,
            FinalistOneScore = finalistOneResults.Count(result => result == true),
            FinalistTwoScore = finalistTwoResults.Count(result => result == true),
            FinalistOneAnswered = finalistOneResults.Count(result => result.HasValue),
            FinalistTwoAnswered = finalistTwoResults.Count(result => result.HasValue),
            IsSuddenDeath = _engine.IsSuddenDeath,
            RemoteUrl = _remoteUrl,
            RemoteStatus = _webRemote.StatusMessage,
            PresetName = _activePreset?.Name,
            PresetSummary = BuildActivePresetSummary(),
            BroadcastCapture = broadcastCapture,
            VotingPayload = votingPayload,
            IsSessionStarted = _sessionStarted,
            IsLocalhostOnly = _webRemote.IsLocalhostOnly
        };

        ForEachPanel(panel => panel.UpdateSnapshot(snapshot));
    }

    private BroadcastWindow? GetBroadcastCaptureSourceWindow()
    {
        return EnumerateBroadcastWindows().FirstOrDefault(screen => screen.IsVisible) ?? EnsureBroadcastRenderSource();
    }

    private BroadcastWindow EnsureBroadcastRenderSource()
    {
        if (_broadcastRenderSource is not null)
        {
            return _broadcastRenderSource;
        }

        var screen = new BroadcastWindow(_engine)
        {
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000,
            Top = -32000,
            Width = 1600,
            Height = 900
        };

        screen.Closed += (_, _) =>
        {
            if (ReferenceEquals(_broadcastRenderSource, screen))
            {
                _broadcastRenderSource = null;
            }
        };

        _broadcastRenderSource = screen;
        screen.Show();
        screen.UpdateLayout();
        ApplyBroadcastGraphicsSettings(screen);
        SyncBroadcastWindowState(screen);
        return screen;
    }

    private static BitmapSource? CaptureWindowContent(Window? window)
    {
        if (window?.Content is not FrameworkElement content)
        {
            return null;
        }

        var targetWidth = Math.Max(
            window.ActualWidth,
            double.IsNaN(window.Width) ? 0 : window.Width);
        var targetHeight = Math.Max(
            window.ActualHeight,
            double.IsNaN(window.Height) ? 0 : window.Height);

        if (targetWidth <= 0 || targetHeight <= 0)
        {
            targetWidth = 1600;
            targetHeight = 900;
        }

        content.Measure(new Size(targetWidth, targetHeight));
        content.Arrange(new Rect(0, 0, targetWidth, targetHeight));
        content.UpdateLayout();

        var width = (int)Math.Ceiling(content.ActualWidth > 0 ? content.ActualWidth : targetWidth);
        var height = (int)Math.Ceiling(content.ActualHeight > 0 ? content.ActualHeight : targetHeight);
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);
        bitmap.Freeze();
        return bitmap;
    }

    private string[] BuildSidePanelRoster(string? currentPlayer, bool preferActivePlayers)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (preferActivePlayers)
        {
            AppendDistinctNames(names, seen, _engine.ActivePlayers);
        }

        AppendDistinctNames(
            names,
            seen,
            _playerCards
                .Where(card => !card.IsEmpty)
                .Select(card => card.Name));
        AppendDistinctNames(
            names,
            seen,
            _analyticsSnapshot?.PlayerRows.Select(row => row.PlayerName));

        if (!preferActivePlayers)
        {
            AppendDistinctNames(names, seen, _engine.ActivePlayers);
        }

        AppendDistinctNames(names, seen, [currentPlayer, _analyticsSnapshot?.StrongestLink, _analyticsSnapshot?.WeakestLink, _engine.LastStrongestLinkName]);
        return names.ToArray();
    }

    private static void AppendDistinctNames(List<string> names, HashSet<string> seen, IEnumerable<string?>? source)
    {
        if (source is null)
        {
            return;
        }

        foreach (var rawName in source)
        {
            var name = rawName?.Trim();
            if (string.IsNullOrWhiteSpace(name) || !seen.Add(name))
            {
                continue;
            }

            names.Add(name);
        }
    }

    private static string ResolveLiveStrongestLink(IEnumerable<(string Name, PlayerStats Stats)> rows)
    {
        var strongest = rows
            .Where(row => row.Stats.CorrectAnswers > 0 || row.Stats.BankedMoney > 0)
            .OrderByDescending(row => row.Stats.CorrectAnswers)
            .ThenByDescending(row => row.Stats.BankedMoney)
            .ThenByDescending(row => row.Stats.SuccessPercentage)
            .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        return strongest.Name ?? string.Empty;
    }

    private static string ResolveLiveWeakestLink(IEnumerable<(string Name, PlayerStats Stats)> rows, string strongestLink)
    {
        var weakest = rows
            .Where(row => row.Stats.TotalMistakes > 0)
            .OrderByDescending(row => row.Stats.TotalMistakes)
            .ThenBy(row => row.Stats.BankedMoney)
            .ThenBy(row => row.Stats.CorrectAnswers)
            .ThenBy(row => row.Stats.SuccessPercentage)
            .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(weakest.Name))
        {
            return string.Empty;
        }

        return weakest.Name.Equals(strongestLink, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : weakest.Name;
    }

    private bool PositionSidePanel(SidePanel panel)
    {
        var secondaryMonitorBounds = TryGetAvailableSidePanelBounds();
        if (secondaryMonitorBounds is Rect target)
        {
            panel.MinWidth = 0;
            panel.MinHeight = 0;
            panel.MaxWidth = target.Width;
            panel.MaxHeight = target.Height;
            panel.Topmost = true;
            panel.Left = target.Left;
            panel.Top = target.Top;
            panel.Width = target.Width;
            panel.Height = target.Height;
            panel.SetPreviewMode(false);
            return true;
        }

        var operatorBounds = new Rect(Left, Top, Math.Max(ActualWidth, Width), Math.Max(ActualHeight, Height));
        var previewBounds = MonitorLayoutHelper.CreatePreviewBounds(operatorBounds);
        var previewOffset = Math.Min(GetAdditionalStudioScreenCount() * 28, 112);
        panel.MinWidth = 0;
        panel.MinHeight = 0;
        panel.MaxWidth = previewBounds.Width;
        panel.MaxHeight = previewBounds.Height;
        panel.Topmost = false;
        panel.Left = Math.Max(operatorBounds.Left + 24, previewBounds.Left - (previewOffset / 2.0));
        panel.Top = previewBounds.Top + previewOffset;
        panel.Width = previewBounds.Width;
        panel.Height = previewBounds.Height;
        panel.SetPreviewMode(true);
        return false;
    }

    private bool PositionStudioWindow(Window window, double previewWidth = 960, double previewHeight = 540)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;

        var secondaryMonitorBounds = TryGetAvailableSidePanelBounds();
        if (secondaryMonitorBounds is Rect target)
        {
            ApplyStudioWindowMode(window, fullscreenDisplay: true);
            window.MinWidth = 0;
            window.MinHeight = 0;
            window.MaxWidth = target.Width;
            window.MaxHeight = target.Height;
            window.Topmost = true;
            window.Left = target.Left;
            window.Top = target.Top;
            window.Width = target.Width;
            window.Height = target.Height;
            return true;
        }

        var operatorBounds = new Rect(Left, Top, Math.Max(ActualWidth, Width), Math.Max(ActualHeight, Height));
        var previewBounds = MonitorLayoutHelper.CreatePreviewBounds(operatorBounds, previewWidth, previewHeight);
        var previewOffset = Math.Min(GetAdditionalStudioScreenCount() * 24, 120);
        ApplyStudioWindowMode(window, fullscreenDisplay: false);
        window.MinWidth = 0;
        window.MinHeight = 0;
        window.MaxWidth = double.PositiveInfinity;
        window.MaxHeight = double.PositiveInfinity;
        window.Topmost = false;
        window.Left = Math.Max(operatorBounds.Left + 24, previewBounds.Left - (previewOffset / 2.0));
        window.Top = previewBounds.Top + previewOffset;
        window.Width = previewBounds.Width;
        window.Height = previewBounds.Height;
        return false;
    }

    private static void ApplyStudioWindowMode(Window window, bool fullscreenDisplay)
    {
        if (window is AudienceScreen audienceScreen)
        {
            audienceScreen.StartFullscreen = fullscreenDisplay;
        }

        if (window is BroadcastWindow or AudienceScreen)
        {
            window.WindowState = WindowState.Normal;
            window.WindowStyle = fullscreenDisplay ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            window.ResizeMode = fullscreenDisplay ? ResizeMode.NoResize : ResizeMode.CanResize;
        }
    }

    private Rect? TryGetAvailableSidePanelBounds()
    {
        var operatorMonitorCenter = GetRectCenter(GetCurrentMonitorBounds());
        var occupiedMonitorCenters = EnumerateOccupiedStudioWindows()
            .Select(GetWindowBounds)
            .Where(bounds => bounds.Width > 0 && bounds.Height > 0)
            .Select(GetRectCenter)
            .ToArray();

        foreach (var monitorBounds in GetAllMonitorBounds())
        {
            if (monitorBounds.Width <= 0 || monitorBounds.Height <= 0)
            {
                continue;
            }

            if (ContainsPoint(monitorBounds, operatorMonitorCenter))
            {
                continue;
            }

            if (occupiedMonitorCenters.Any(center => ContainsPoint(monitorBounds, center)))
            {
                continue;
            }

            return monitorBounds;
        }

        return null;
    }

    private Rect? TryGetSecondaryMonitorWorkArea()
    {
        return MonitorLayoutHelper.FindSecondaryWorkArea(
            GetCurrentMonitorWorkArea(),
            GetAllMonitorWorkAreas());
    }

    private Rect? TryGetAvailableSidePanelWorkArea()
    {
        var operatorMonitorCenter = GetRectCenter(GetCurrentMonitorWorkArea());
        var occupiedMonitorCenters = EnumerateOccupiedStudioWindows()
            .Select(GetWindowBounds)
            .Where(bounds => bounds.Width > 0 && bounds.Height > 0)
            .Select(GetRectCenter)
            .ToArray();

        foreach (var workArea in GetAllMonitorWorkAreas())
        {
            if (workArea.Width <= 0 || workArea.Height <= 0)
            {
                continue;
            }

            if (ContainsPoint(workArea, operatorMonitorCenter))
            {
                continue;
            }

            if (occupiedMonitorCenters.Any(center => ContainsPoint(workArea, center)))
            {
                continue;
            }

            return workArea;
        }

        return null;
    }

    private void UpdateSidePanelScreenLabels()
    {
        for (var index = 0; index < _sidePanels.Count; index++)
        {
            _sidePanels[index].SetScreenIndex(index + 2);
        }
    }

    private IEnumerable<HostScreenPremium> EnumerateHostScreens()
    {
        if (_hostScreen is not null)
        {
            yield return _hostScreen;
        }

        foreach (var screen in _hostScreenMirrors.ToArray())
        {
            yield return screen;
        }
    }

    private IEnumerable<BroadcastWindow> EnumerateBroadcastWindows()
    {
        if (_broadcastWindow is not null)
        {
            yield return _broadcastWindow;
        }

        foreach (var screen in _broadcastMirrors.ToArray())
        {
            yield return screen;
        }
    }

    private IEnumerable<BroadcastWindow> EnumerateBroadcastSyncTargets()
    {
        foreach (var screen in EnumerateBroadcastWindows())
        {
            yield return screen;
        }

        if (_broadcastRenderSource is not null)
        {
            yield return _broadcastRenderSource;
        }
    }

    private IEnumerable<AudienceScreen> EnumerateAudienceScreens()
    {
        if (_audienceScreen is not null)
        {
            yield return _audienceScreen;
        }

        foreach (var screen in _audienceMirrors.ToArray())
        {
            yield return screen;
        }
    }

    private IEnumerable<Window> EnumerateOccupiedStudioWindows()
    {
        foreach (var panel in _sidePanels.ToArray())
        {
            yield return panel;
        }

        foreach (var screen in EnumerateBroadcastWindows())
        {
            yield return screen;
        }

        foreach (var screen in EnumerateAudienceScreens())
        {
            yield return screen;
        }

        foreach (var screen in EnumerateHostScreens())
        {
            yield return screen;
        }
    }

    private int GetBroadcastScreenCount()
    {
        return (_broadcastWindow is null ? 0 : 1) + _broadcastMirrors.Count;
    }

    private int GetAudienceScreenCount()
    {
        return (_audienceScreen is null ? 0 : 1) + _audienceMirrors.Count;
    }

    private int GetHostScreenCount()
    {
        return (_hostScreen is null ? 0 : 1) + _hostScreenMirrors.Count;
    }

    private int GetAdditionalStudioScreenCount()
    {
        return _sidePanels.Count + _broadcastMirrors.Count + _audienceMirrors.Count + _hostScreenMirrors.Count;
    }

    private static Rect GetWindowBounds(Window window)
    {
        if (double.IsNaN(window.Left) || double.IsNaN(window.Top))
        {
            return Rect.Empty;
        }

        if (window.WindowState == WindowState.Minimized && !window.RestoreBounds.IsEmpty)
        {
            return window.RestoreBounds;
        }

        return new Rect(
            window.Left,
            window.Top,
            Math.Max(window.ActualWidth, window.Width),
            Math.Max(window.ActualHeight, window.Height));
    }

    private static Point GetRectCenter(Rect rect)
    {
        return new Point(rect.Left + (rect.Width / 2), rect.Top + (rect.Height / 2));
    }

    private static bool ContainsPoint(Rect rect, Point point)
    {
        return point.X >= rect.Left &&
               point.X < rect.Right &&
               point.Y >= rect.Top &&
               point.Y < rect.Bottom;
    }

    private void OpenView(string view)
    {
        _currentView = view;
        if (!string.Equals(view, "Settings", StringComparison.Ordinal))
        {
            _lastNonSettingsView = view;
        }

        SetupContext.Visibility = view == "Setup" ? Visibility.Visible : Visibility.Collapsed;
        PlayContext.Visibility = view == "Play" ? Visibility.Visible : Visibility.Collapsed;
        AnalyticsContext.Visibility = view == "Analytics" ? Visibility.Visible : Visibility.Collapsed;
        SessionsContext.Visibility = view == "Sessions" ? Visibility.Visible : Visibility.Collapsed;
        EditorContext.Visibility = view == "Editor" ? Visibility.Visible : Visibility.Collapsed;
        SettingsContext.Visibility = view == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        RefreshNavButtons();
        RefreshTransitionOverlay();
        RefreshContextualUi();
    }

    private string ResolveSettingsReturnView()
    {
        return _lastNonSettingsView switch
        {
            "Setup" or "Play" or "Analytics" or "Sessions" or "Editor" => _lastNonSettingsView,
            _ => _sessionStarted ? "Play" : "Setup"
        };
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

    private IReadOnlyList<Rect> GetAllMonitorBounds()
    {
        var monitorBounds = new List<Rect>();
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

                var topLeft = fromDevice.Transform(new Point(info.rcMonitor.Left, info.rcMonitor.Top));
                var bottomRight = fromDevice.Transform(new Point(info.rcMonitor.Right, info.rcMonitor.Bottom));
                monitorBounds.Add(new Rect(topLeft, bottomRight));
                return true;
            },
            IntPtr.Zero);

        if (monitorBounds.Count == 0)
        {
            monitorBounds.Add(GetCurrentMonitorBounds());
        }

        return monitorBounds;
    }

    private void RefreshBankChainVisuals()
    {
        EnsureBankStepsMatchEngineChain();
        BankChainItemsControl.Items.Clear();

        var activeIndex = BankChainProgress.GetActiveStepIndex(_bankSteps.Count, _engine.CurrentChainIndex);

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
            button.IsEnabled = true;
            button.IsHitTestVisible = chipRound == activeRound;
            button.Opacity = chipRound <= activeRound ? 1 : 0.8;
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
        // Vote entries popup removed — votes are now collected via VotingMatrixGrid
        RefreshFilmVotingPanelState();
    }

    private FrameworkElement CreateVoteTargetPicker(string player, IReadOnlyList<string> options, double width = 164)
    {
        _latestVoteSelections.TryGetValue(player, out var selectedTarget);
        if (!options.Contains(selectedTarget ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            selectedTarget = null;
        }

        return CreateCustomPickerHost(
            width: width,
            placeholder: "выбрать игрока",
            options,
            selectedTarget,
            !_filmVotesAccepted,
            target =>
            {
                if (string.IsNullOrWhiteSpace(target))
                {
                    _latestVoteSelections.Remove(player);
                    RefreshFilmVotingPanelState();
                    BroadcastVotingState();
                    return;
                }

                _latestVoteSelections[player] = target;
                RefreshFilmVotingPanelState();
                BroadcastVotingState();
            });
    }

    private void UpdateVoteTargetPickerVisual(ContentControl toggle, string? selectedTarget)
    {
        UpdateCustomPickerVisual(toggle, selectedTarget, "выбрать игрока");
    }

    private FrameworkElement CreateCustomPickerHost(
        double width,
        string placeholder,
        IReadOnlyList<string> options,
        string? selectedValue,
        bool isInteractive,
        Action<string?> onSelectionChanged)
    {
        var toggle = new ToggleButton
        {
            Width = width,
            Height = 36,
            MinHeight = 36,
            Style = (Style)FindResource("VotePickerToggleButton"),
            IsEnabled = isInteractive,
            IsHitTestVisible = isInteractive,
            Focusable = isInteractive,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center
        };

        var optionsPanel = new StackPanel
        {
            Orientation = Orientation.Vertical
        };

        var popupBorder = new Border
        {
            Width = width,
            Margin = new Thickness(0, 8, 0, 0),
            Background = (Brush)new BrushConverter().ConvertFromString("#122030")!,
            BorderBrush = (Brush)new BrushConverter().ConvertFromString("#4C6E93")!,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(4)
        };

        if (options.Count <= 8)
        {
            popupBorder.Child = optionsPanel;
        }
        else
        {
            popupBorder.MaxHeight = 340;
            var popupScrollViewer = new ScrollViewer
            {
                Background = popupBorder.Background,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                Content = optionsPanel
            };
            popupBorder.Child = popupScrollViewer;
        }

        var popup = new Popup
        {
            AllowsTransparency = true,
            Focusable = false,
            Placement = PlacementMode.Bottom,
            PlacementTarget = toggle,
            PopupAnimation = PopupAnimation.Fade,
            StaysOpen = false,
            Child = popupBorder
        };

        void ClosePopup()
        {
            popup.IsOpen = false;
            toggle.IsChecked = false;
        }

        void ApplySelection(string? target, bool notify)
        {
            selectedValue = target;
            UpdateCustomPickerVisual(toggle, target, placeholder);

            foreach (var child in optionsPanel.Children.OfType<Button>())
            {
                var isSelected = string.Equals(child.Tag as string, target, StringComparison.OrdinalIgnoreCase);
                ApplyVotePickerOptionState(child, isSelected);
            }

            if (notify)
            {
                onSelectionChanged(target);
            }
        }

        foreach (var option in options)
        {
            var optionButton = new Button
            {
                Tag = option,
                Content = option,
                Style = (Style)FindResource("VotePickerOptionButton"),
                HorizontalContentAlignment = HorizontalAlignment.Left
            };

            optionButton.Click += (_, _) =>
            {
                ApplySelection(option, notify: true);
                ClosePopup();
            };

            optionsPanel.Children.Add(optionButton);
        }

        toggle.Checked += (_, _) => popup.IsOpen = true;
        toggle.Unchecked += (_, _) => popup.IsOpen = false;
        popup.Closed += (_, _) =>
        {
            if (toggle.IsChecked == true)
            {
                toggle.IsChecked = false;
            }
        };

        ApplySelection(selectedValue, notify: false);

        var host = new Grid
        {
            Width = width,
            Opacity = isInteractive ? 1 : 0.82,
            IsHitTestVisible = isInteractive
        };
        host.Children.Add(toggle);
        host.Children.Add(popup);
        return host;
    }

    private void UpdateCustomPickerVisual(ContentControl toggle, string? selectedValue, string placeholder)
    {
        var hasSelection = !string.IsNullOrWhiteSpace(selectedValue);
        toggle.Content = hasSelection ? selectedValue : placeholder;
        toggle.Foreground = (Brush)FindResource(hasSelection ? "PrimaryTextBrush" : "SecondaryTextBrush");
    }

    private static void ApplyVotePickerOptionState(Control optionButton, bool isSelected)
    {
        var background = isSelected ? "#244463" : "#142030";
        var border = isSelected ? "#6EA6C6" : "#2F4964";
        var foreground = isSelected ? "#F8FDFF" : "#EDF4FF";

        optionButton.Background = (Brush)new BrushConverter().ConvertFromString(background)!;
        optionButton.BorderBrush = (Brush)new BrushConverter().ConvertFromString(border)!;
        optionButton.Foreground = (Brush)new BrushConverter().ConvertFromString(foreground)!;
    }

    private void SetEliminationCandidates(IEnumerable<string> candidates, bool autoSelectFirst = false)
    {
        _eliminationCandidates.Clear();
        foreach (var candidate in candidates
                     .Where(value => !string.IsNullOrWhiteSpace(value))
                     .Select(value => value.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            _eliminationCandidates.Add(candidate);
        }

        if (!_eliminationCandidates.Contains(_selectedEliminationPlayer ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            _selectedEliminationPlayer = null;
        }

        if (autoSelectFirst && string.IsNullOrWhiteSpace(_selectedEliminationPlayer) && _eliminationCandidates.Count > 0)
        {
            _selectedEliminationPlayer = _eliminationCandidates[0];
        }

        RebuildEliminationPicker();
    }

    private void ClearEliminationCandidates()
    {
        _eliminationCandidates.Clear();
        _selectedEliminationPlayer = null;
        RebuildEliminationPicker();
    }

    private string? GetSelectedEliminationPlayer()
    {
        if (!string.IsNullOrWhiteSpace(_selectedEliminationPlayer))
        {
            return _selectedEliminationPlayer;
        }

        if (_eliminationCandidates.Count == 1)
        {
            return _eliminationCandidates[0];
        }

        if (_latestVoteCounts.Count == 0)
        {
            return null;
        }

        var maxVotes = _latestVoteCounts.Values.Max();
        var topPlayers = _latestVoteCounts
            .Where(pair => pair.Value == maxVotes)
            .Select(pair => pair.Key)
            .ToArray();
        if (topPlayers.Length == 1)
        {
            return topPlayers[0];
        }

        var strongest = _analyticsSnapshot?.StrongestLink;
        if (string.IsNullOrWhiteSpace(strongest))
        {
            return null;
        }

        var eligibleWithoutStrongest = topPlayers
            .Where(player => !player.Equals(strongest, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return eligibleWithoutStrongest.Length == 1
            ? eligibleWithoutStrongest[0]
            : null;
    }

    private string ResolveFilmEliminationDisplayName()
    {
        if (_engine.CurrentState == GameState.Elimination && !string.IsNullOrWhiteSpace(_lastEliminatedPlayer))
        {
            return _lastEliminatedPlayer;
        }

        if (GetSelectedEliminationPlayer() is string selectedPlayer)
        {
            return selectedPlayer;
        }

        return "—";
    }

    private bool SelectEliminationCandidate(string? targetName)
    {
        if (string.IsNullOrWhiteSpace(targetName))
        {
            return false;
        }

        var match = _eliminationCandidates.FirstOrDefault(candidate =>
            candidate.Equals(targetName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(match))
        {
            return false;
        }

        _selectedEliminationPlayer = match;
        RebuildEliminationPicker();
        SyncEliminationSelectionUi();
        return true;
    }

    private void SetEliminationPickerInteractive(bool isInteractive)
    {
        if (_isEliminationPickerInteractive == isInteractive && EliminationPickerHost.Content is not null)
        {
            return;
        }

        _isEliminationPickerInteractive = isInteractive;
        RebuildEliminationPicker();
    }

    private void RebuildEliminationPicker()
    {
        if (EliminationPickerHost is null)
        {
            return;
        }

        EliminationPickerHost.Visibility = _eliminationCandidates.Count > 1
            ? Visibility.Visible
            : Visibility.Collapsed;

        EliminationPickerHost.Content = CreateCustomPickerHost(
            width: 170,
            placeholder: "выбрать игрока",
            _eliminationCandidates.ToArray(),
            _selectedEliminationPlayer,
            _isEliminationPickerInteractive,
            target =>
            {
                _selectedEliminationPlayer = target;
                SyncEliminationSelectionUi();
                RefreshDirectorVotingSection();
            });

        // Mirror picker to director panel
        DirEliminationPickerHost.Visibility = _eliminationCandidates.Count > 1
            ? Visibility.Visible
            : Visibility.Collapsed;

        DirEliminationPickerHost.Content = _eliminationCandidates.Count > 1
            ? CreateCustomPickerHost(
                width: 240,
                placeholder: "выбрать игрока",
                _eliminationCandidates.ToArray(),
                _selectedEliminationPlayer,
                _isEliminationPickerInteractive,
                target =>
                {
                    _selectedEliminationPlayer = target;
                    SyncEliminationSelectionUi();
                    RefreshDirectorVotingSection();
                })
            : null;
    }

    private void SyncEliminationSelectionUi()
    {
        var activeStage = GetFilmVotingDisplayStage();
        var selectedPlayer = GetSelectedEliminationPlayer();
        if (_latestVoteCounts.Count > 0)
        {
            _filmVoteResultsText = FormatFilmVoteResultsText(
                _latestVoteCounts
                    .OrderByDescending(pair => pair.Value)
                    .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                selectedPlayer);
        }

        RefreshVoteDistributionPanel();
        TxtFilmVoteTally.Text = ResolveFilmVoteTallyText(activeStage);
        TxtFilmEliminationName.Text = ResolveFilmEliminationDisplayName();
        if (_filmVotesAccepted && string.IsNullOrWhiteSpace(_filmTieMessage))
        {
            TxtPredictionReason.Text = !string.IsNullOrWhiteSpace(selectedPlayer)
                ? $"Максимум голосов получил {selectedPlayer}."
                : "Решение по выбыванию ещё не определено.";
        }

        var canEliminate = _engine.CurrentState == GameState.Discussion &&
                           _filmVotesAccepted &&
                           activeStage >= 5 &&
                           !string.IsNullOrWhiteSpace(selectedPlayer);
        BtnFilmEliminate.IsEnabled = canEliminate;
        BtnFilmEliminate.IsHitTestVisible = canEliminate;
        BtnFilmEliminate.Opacity = canEliminate ? 1 : 0.82;
        BroadcastVotingState();
    }

    private void SyncHostScreen()
    {
        var hostScreens = EnumerateHostScreens().ToArray();
        if (hostScreens.Length == 0)
        {
            return;
        }

        foreach (var screen in hostScreens)
        {
            screen.UpdateBankChain(_engine.BankChain);
            screen.HandleCommand($"{GameCommands.State}|{_engine.CurrentState}");
            screen.HandleCommand($"{GameCommands.UpdateBank}|{_engine.CurrentChainIndex}|{_engine.RoundBank}");
            screen.HandleCommand($"{GameCommands.UpdateTimer}|{_roundSecondsRemaining}");
            screen.HandleCommand($"{GameCommands.CurrentPlayer}|{_engine.CurrentPlayer}");

            if (_currentQuestion is not null)
            {
                screen.HandleCommand($"{GameCommands.Question}|{_currentQuestion.Text}|{_currentQuestion.Answer}|{_questionNumber}");
            }

            screen.HandleCommand(BuildVotingBroadcastMessage());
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

        if (_isPseudoMaximized)
        {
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
        var captureMode = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
            ? ScreenshotCaptureMode.Region
            : ScreenshotCaptureMode.FullScreen;
        OpenScreenshotCapture(captureMode);
    }

    private void OpenScreenshotCapture(ScreenshotCaptureMode captureMode)
    {
        try
        {
            ScreenCaptureWorkflow.TryOpenAnnotator(
                this,
                captureMode,
                ResolveScreenshotFolder(),
                "WeakestLink",
                AppendLog);
        }
        catch (Exception ex)
        {
            ObsidianMessageBox.Warn(this, $"Не удалось открыть редактор скриншота.\n{ex.Message}", "Скриншот");
        }
    }

    private void BtnShowQr_Click(object sender, RoutedEventArgs e)
    {
        if (QrPopup.IsOpen)
        {
            QrPopup.IsOpen = false;
            RefreshTopShellVisualChrome();
            return;
        }

        _remoteUrl = _webRemote.GetDisplayUrl();

        if (string.IsNullOrWhiteSpace(_remoteUrl))
        {
            QrCodeImage.Source = null;
            TxtQrUrl.Text = "Веб-пульт не запущен";
            TxtQrPin.Text = $"PIN: {_webRemote.Pin}";
            TxtQrHint.Visibility = Visibility.Collapsed;
        }
        else
        {
            QrCodeImage.Source = GenerateQrCode(_remoteUrl);
            TxtQrUrl.Text = _remoteUrl;
            TxtQrPin.Text = $"PIN: {_webRemote.Pin}";
            TxtQrHint.Text = "С планшета: запустите от администратора.";
            TxtQrHint.Visibility = _webRemote.IsLocalhostOnly
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        QrPopup.IsOpen = true;
        RefreshTopShellVisualChrome();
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
            Topmost = false;
            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = _restoreBounds.Width;
            Height = _restoreBounds.Height;
            _isPseudoMaximized = false;
            return;
        }

        _restoreBounds = new Rect(Left, Top, ActualWidth, ActualHeight);

        var monitorBounds = GetCurrentMonitorBounds();
        MaxWidth = monitorBounds.Width;
        MaxHeight = monitorBounds.Height;
        Left = monitorBounds.Left;
        Top = monitorBounds.Top;
        Width = monitorBounds.Width;
        Height = monitorBounds.Height;
        Topmost = true;
        _isPseudoMaximized = true;
    }

    private void ConstrainToWorkArea()
    {
        var monitorBounds = GetCurrentMonitorBounds();

        if (!_windowBoundsInitialized)
        {
            var restoreWidth = Math.Min(Width, monitorBounds.Width);
            var restoreHeight = Math.Min(Height, monitorBounds.Height);
            _restoreBounds = new Rect(
                monitorBounds.Left + Math.Max(0, (monitorBounds.Width - restoreWidth) / 2),
                monitorBounds.Top + Math.Max(0, (monitorBounds.Height - restoreHeight) / 2),
                restoreWidth,
                restoreHeight);
            _windowBoundsInitialized = true;
        }

        MaxWidth = monitorBounds.Width;
        MaxHeight = monitorBounds.Height;
        Left = monitorBounds.Left;
        Top = monitorBounds.Top;
        Width = monitorBounds.Width;
        Height = monitorBounds.Height;
        Topmost = true;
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

    private Rect GetCurrentMonitorBounds()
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
                        var topLeft = fromDevice.Transform(new Point(monitorInfo.rcMonitor.Left, monitorInfo.rcMonitor.Top));
                        var bottomRight = fromDevice.Transform(new Point(monitorInfo.rcMonitor.Right, monitorInfo.rcMonitor.Bottom));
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

        var fallback = new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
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
