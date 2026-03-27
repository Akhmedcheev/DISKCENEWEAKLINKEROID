using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QRCoder;
using WeakestLink.Core;
using WeakestLink.Core.Models;
using WeakestLink.Network;

namespace WeakestLink.Views;

[SupportedOSPlatform("windows")]
public partial class SidePanel : Window
{
    private readonly ObservableCollection<SidePanelPlayerViewModel> _teamPlayers = [];
    private readonly ObservableCollection<SidePanelPlayerViewModel> _roundPlayers = [];
    private readonly ObservableCollection<SidePanelPlayerViewModel> _livePlayers = [];
    private readonly List<GamePreset> _presets = [];
    private string _currentTab = "Overview";
    private string _screenLayoutMode = "Double";
    private bool _isPreviewMode;
    private bool _isPresetSelectionInternal;
    private int _screenIndex = 2;
    private SidePanelSnapshot? _lastSnapshot;
    private string _lastRemoteUrl = string.Empty;
    private string _lastRemotePin = "0000";
    private bool? _lastRemoteLocalhostOnly;

    public event Action<string, object?>? SettingChanged;
    public bool RequiresBroadcastCapture => false;

    public SidePanel()
    {
        InitializeComponent();

        try
        {
            var iconPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Images", "New_Weakest_Link.ico");
            if (System.IO.File.Exists(iconPath))
                Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri(iconPath, UriKind.Absolute));
        }
        catch { }

        OverviewStatsItemsControl.ItemsSource = _roundPlayers;
        LiveStatsItemsControl.ItemsSource = _livePlayers;
        AnalyticsItemsControl.ItemsSource = _roundPlayers;
        PlayersItemsControl.ItemsSource = _teamPlayers;
        RefreshTabButtons();
        RefreshSectionHeader();
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
        ApplyMonitorChrome();
        PreviewKeyDown += SidePanel_PreviewKeyDown;
        Loaded += (_, _) =>
        {
            if (_isPreviewMode)
            {
                WindowBoundsHelper.FitToAvailableBounds(this, margin: 0, preservePosition: true);
                return;
            }

            WindowBoundsHelper.FitToMonitorBounds(this, margin: 0, preservePosition: true);
        };
    }

    public void NavigateToTab(string tabName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => NavigateToTab(tabName));
            return;
        }

        var resolvedTab = tabName switch
        {
            "Live" or "Analytics" or "Players" or "PreGame" or "Settings" or "Broadcast" or "StudioStats" or "Host" => tabName,
            _ => "Overview"
        };

        if (resolvedTab is "StudioStats" or "Host")
        {
            _screenLayoutMode = resolvedTab;
            _currentTab = "Broadcast";
        }
        else if (resolvedTab == "Broadcast")
        {
            _screenLayoutMode = "Double";
            _currentTab = "Broadcast";
        }
        else
        {
            _currentTab = resolvedTab;
            if (_currentTab == "Broadcast" && string.IsNullOrWhiteSpace(_screenLayoutMode))
            {
                _screenLayoutMode = "Double";
            }
        }

        OverviewView.Visibility = _currentTab == "Overview" ? Visibility.Visible : Visibility.Collapsed;
        LiveView.Visibility = _currentTab == "Live" ? Visibility.Visible : Visibility.Collapsed;
        BroadcastView.Visibility = _currentTab == "Broadcast" ? Visibility.Visible : Visibility.Collapsed;
        AnalyticsView.Visibility = _currentTab == "Analytics" ? Visibility.Visible : Visibility.Collapsed;
        StudioStatsView.Visibility = Visibility.Collapsed;
        PlayersView.Visibility = _currentTab == "Players" ? Visibility.Visible : Visibility.Collapsed;
        PreGameView.Visibility = _currentTab == "PreGame" ? Visibility.Visible : Visibility.Collapsed;
        HostView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = _currentTab == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        RefreshTabButtons();
        RefreshSectionHeader();
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
        RefreshVisibleMirrors();
    }

    public void SetPreviewMode(bool isPreviewMode)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetPreviewMode(isPreviewMode));
            return;
        }

        _isPreviewMode = isPreviewMode;
        ApplyMonitorChrome();
    }

    public void SetScreenIndex(int screenIndex)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetScreenIndex(screenIndex));
            return;
        }

        _screenIndex = Math.Max(2, screenIndex);
        ApplyMonitorChrome();
    }

    public void UpdateSnapshot(SidePanelSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateSnapshot(snapshot));
            return;
        }

        _lastSnapshot = snapshot;

        TxtSessionStatus.Text = snapshot.SessionStatus.ToUpperInvariant();
        TxtSessionStatus.Foreground = snapshot.IsSessionStarted
            ? (Brush)FindResource("AccentTealBrush")
            : (Brush)FindResource("SecondaryTextBrush");
        TxtPhaseStatus.Text = snapshot.Phase;
        TxtHeaderRound.Text = $"R{Math.Max(snapshot.RoundNumber, 0)}";
        TxtHeaderQuestionCounter.Text = snapshot.QuestionCounter.Replace("Вопрос ", string.Empty);
        TxtSidebarCurrentBank.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtOverviewTimer.Text = snapshot.TimerText;
        TxtOverviewRoundBankValue.Text = FormatNumber(snapshot.RoundBank);
        TxtOverviewCurrentPlayer.Text = string.IsNullOrWhiteSpace(snapshot.CurrentPlayer) ? "—" : snapshot.CurrentPlayer;
        TxtOverviewQuestion.Text = string.IsNullOrWhiteSpace(snapshot.QuestionText) ? "Вопрос появится здесь" : snapshot.QuestionText;
        TxtOverviewAnswer.Text = $"ОТВЕТ: {(string.IsNullOrWhiteSpace(snapshot.AnswerText) ? "—" : snapshot.AnswerText)}";
        TxtOverviewRoundIndicator.Text = $"R{Math.Max(snapshot.RoundNumber, 0)}";
        TxtOverviewQuestionProgress.Text = TxtHeaderQuestionCounter.Text;
        TxtOverviewStrongestValue.Text = string.IsNullOrWhiteSpace(snapshot.StrongestLink) ? "—" : snapshot.StrongestLink;
        TxtOverviewWeakestValue.Text = string.IsNullOrWhiteSpace(snapshot.WeakestLink) ? "—" : snapshot.WeakestLink;
        var analyticsRows = snapshot.AnalyticsRows.Count == 0 ? snapshot.LiveRows : snapshot.AnalyticsRows;
        var liveRows = snapshot.LiveRows.Count == 0 ? analyticsRows : snapshot.LiveRows;
        var correctTotal = analyticsRows.Sum(row => row.CorrectCount);
        var wrongTotal = analyticsRows.Sum(row => row.WrongCount);
        var liveCorrectTotal = liveRows.Sum(row => row.CorrectCount);
        var liveWrongTotal = liveRows.Sum(row => row.WrongCount);
        TxtOverviewCorrectTotal.Text = correctTotal.ToString();
        TxtOverviewWrongTotal.Text = wrongTotal.ToString();
        TxtOverviewSavedRoundValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtOverviewTotalBankMetricValue.Text = FormatNumber(snapshot.TotalBank);
        TxtOverviewChainMetricValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLiveCurrentPlayer.Text = string.IsNullOrWhiteSpace(snapshot.CurrentPlayer) ? "—" : snapshot.CurrentPlayer;
        TxtLiveRoundInfo.Text = snapshot.RoundNumber <= 0 ? "Раунд не начат" : $"Раунд {snapshot.RoundNumber} · {TxtHeaderQuestionCounter.Text} · {snapshot.TimerText}";
        TxtLiveQuestion.Text = string.IsNullOrWhiteSpace(snapshot.QuestionText) ? "Вопрос появится здесь" : snapshot.QuestionText;
        TxtLiveAnswer.Text = string.IsNullOrWhiteSpace(snapshot.AnswerText) ? "—" : snapshot.AnswerText;
        TxtLiveStrongestValue.Text = string.IsNullOrWhiteSpace(snapshot.StrongestLink) ? "—" : snapshot.StrongestLink;
        TxtLiveWeakestValue.Text = string.IsNullOrWhiteSpace(snapshot.WeakestLink) ? "—" : snapshot.WeakestLink;
        TxtLiveCorrectValue.Text = liveCorrectTotal.ToString();
        TxtLiveWrongValue.Text = liveWrongTotal.ToString();
        TxtLiveSavedBankValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtLiveCurrentChainValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLivePlayForValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLivePassedValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtLiveTotalValue.Text = FormatNumber(snapshot.TotalBank);
        TxtTeleprompterStatus.Text = snapshot.CurrentState is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation
            ? "СУФЛЁР — PRE-GAME"
            : snapshot.CurrentState == GameState.FinalDuel
                ? "СУФЛЁР — DUEL"
            : "СУФЛЁР — ВЫКЛ";
        TxtAnalyticsRoundValue.Text = $"R{Math.Max(snapshot.RoundNumber, 0)}";
        TxtAnalyticsGoalBankValue.Text = FormatNumber(snapshot.RoundTargetBank);
        TxtAnalyticsStrongestValue.Text = string.IsNullOrWhiteSpace(snapshot.StrongestLink) ? "—" : snapshot.StrongestLink;
        TxtAnalyticsTimerValue.Text = snapshot.TimerText;
        TxtAnalyticsPredictionReason.Text = string.IsNullOrWhiteSpace(snapshot.PredictionReason)
            ? "Прогноз появится после завершения раунда."
            : snapshot.PredictionReason;
        TxtPlayersSummary.Text = $"Активных: {snapshot.ActivePlayerCount}  Выбыло: {snapshot.EliminatedPlayerCount}";
        TxtSettingsPresetSummary.Text = string.IsNullOrWhiteSpace(snapshot.PresetSummary)
            ? $"Раундов: 7   Игроков: {Math.Max(snapshot.PlayerRows.Count, 8)}   Таймер: 2:30{Environment.NewLine}1k – 2k – 5k – 10k – 20k – 30k – 40k – 50k"
            : snapshot.PresetSummary;
        TxtSettingsRemoteStatus.Text = string.IsNullOrWhiteSpace(snapshot.RemoteStatus) ? "Не запущен" : snapshot.RemoteStatus;
        RefreshWebRemote(snapshot.RemoteUrl, snapshot.IsLocalhostOnly, TxtSettingsPin?.Text);

        ReplaceRows(_teamPlayers, snapshot.PlayerRows);
        ReplaceRows(_livePlayers, liveRows);
        ReplaceRows(_roundPlayers, analyticsRows);

        RenderOverviewChain(snapshot.BankChain, snapshot.CurrentChainIndex);
        RenderLiveChain(snapshot.BankChain, snapshot.CurrentChainIndex);
        RenderOverviewRounds(snapshot.RoundNumber);
        RenderAnalyticsRoundChips(snapshot.RoundNumber);
        RenderPreGameSteps(snapshot.CurrentState);
        RefreshLiveFinalDuel(snapshot);
        RefreshLiveStateOverlay(snapshot);
        RefreshVisibleMirrors(snapshot);
    }

    private void BtnTabOverview_Click(object sender, RoutedEventArgs e) => NavigateToTab("Overview");
    private void BtnTabLive_Click(object sender, RoutedEventArgs e) => NavigateToTab("Live");
    private void BtnTabBroadcast_Click(object sender, RoutedEventArgs e)
    {
        _screenLayoutMode = "Double";
        _currentTab = "Broadcast";
        OverviewView.Visibility = Visibility.Collapsed;
        LiveView.Visibility = Visibility.Collapsed;
        BroadcastView.Visibility = Visibility.Visible;
        AnalyticsView.Visibility = Visibility.Collapsed;
        StudioStatsView.Visibility = Visibility.Collapsed;
        PlayersView.Visibility = Visibility.Collapsed;
        PreGameView.Visibility = Visibility.Collapsed;
        HostView.Visibility = Visibility.Collapsed;
        SettingsView.Visibility = Visibility.Collapsed;
        RefreshTabButtons();
        RefreshSectionHeader();
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
    }

    private void BtnTabAnalytics_Click(object sender, RoutedEventArgs e) => NavigateToTab("Analytics");
    private void BtnTabStudioStats_Click(object sender, RoutedEventArgs e) => NavigateToTab("StudioStats");
    private void BtnTabPlayers_Click(object sender, RoutedEventArgs e) => NavigateToTab("Players");
    private void BtnTabPreGame_Click(object sender, RoutedEventArgs e) => NavigateToTab("PreGame");
    private void BtnTabHost_Click(object sender, RoutedEventArgs e) => NavigateToTab("Host");
    private void BtnTabSettings_Click(object sender, RoutedEventArgs e) => NavigateToTab("Settings");
    private void BtnScreenLayoutHost_Click(object sender, RoutedEventArgs e)
    {
        _screenLayoutMode = "Host";
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
    }

    private void BtnScreenLayoutStudio_Click(object sender, RoutedEventArgs e)
    {
        _screenLayoutMode = "StudioStats";
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
    }

    private void BtnScreenLayoutDouble_Click(object sender, RoutedEventArgs e)
    {
        _screenLayoutMode = "Double";
        RefreshScreenLayoutButtons();
        ApplyScreenLayout();
    }

    private void BtnTakeScreenshot_Click(object sender, RoutedEventArgs e)
    {
        var captureMode = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
            ? ScreenshotCaptureMode.Region
            : ScreenshotCaptureMode.FullScreen;
        CaptureScreenshot(captureMode);
    }
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    private void BtnApplyPin_Click(object sender, RoutedEventArgs e)
    {
        var pin = TxtSettingsPin?.Text?.Trim() ?? "0000";
        if (string.IsNullOrEmpty(pin))
        {
            pin = "0000";
        }

        if (TxtSettingsPin is not null)
        {
            TxtSettingsPin.Text = pin;
        }
        SettingChanged?.Invoke("Pin", pin);
    }

    private void BtnNetworkAccess_Click(object sender, RoutedEventArgs e) =>
        SettingChanged?.Invoke("NetshAccess", true);

    private void CmbPresets_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isPresetSelectionInternal)
        {
            return;
        }

        BtnApplyPreset.IsEnabled = CmbPresets.SelectedValue is int;
        BtnApplyPreset.IsHitTestVisible = BtnApplyPreset.IsEnabled;
        BtnApplyPreset.Opacity = BtnApplyPreset.IsEnabled ? 1 : 0.82;
    }

    private void BtnApplyPreset_Click(object sender, RoutedEventArgs e)
    {
        if (CmbPresets.SelectedValue is not int presetId)
        {
            return;
        }

        SettingChanged?.Invoke("ApplyPreset", presetId);
    }

    private void RefreshTabButtons()
    {
        var active = (Style)FindResource("NavButtonStyleActive");
        var normal = (Style)FindResource("NavButtonStyle");
        BtnTabOverview.Style = _currentTab == "Overview" ? active : normal;
        BtnTabLive.Style = _currentTab == "Live" ? active : normal;
        BtnTabBroadcast.Style = _currentTab == "Broadcast" ? active : normal;
        BtnTabAnalytics.Style = _currentTab == "Analytics" ? active : normal;
        BtnTabStudioStats.Style = normal;
        BtnTabPlayers.Style = _currentTab == "Players" ? active : normal;
        BtnTabPreGame.Style = _currentTab == "PreGame" ? active : normal;
        BtnTabHost.Style = normal;
        BtnTabSettings.Style = _currentTab == "Settings" ? active : normal;
    }

    private void RefreshSectionHeader()
    {
        ContentHeaderCard.Visibility = _currentTab == "Broadcast" ? Visibility.Collapsed : Visibility.Visible;
        (TxtSectionTitle.Text, TxtSectionSubtitle.Text) = _currentTab switch
        {
            "Live" => ("Эфир", "Живой сценарный экран без операторского управления"),
            "Broadcast" => ("Экраны", "Зеркала экрана ведущего и студийной статистики"),
            "Analytics" => ("Голосование", "Матрица голосов, прогноз и выбывание текущего раунда"),
            "StudioStats" => ("Студийная статистика", "Дополнительный студийный экран с таблицей и метриками раунда"),
            "Players" => ("Игроки", "Состав сессии и сводка по участникам"),
            "PreGame" => ("Подготовка", "Студийное вступление и intro-сцены"),
            "Host" => ("Ведущий", "Студийный экран ведущего с вопросом, ответом и состоянием игры"),
            "Settings" => ("Настройки", "Пресет, окно и web remote"),
            _ => ("Обзор", "Сводка раунда, состава и вопроса")
        };

        TxtFooterHint.Text = _currentTab == "Live"
            ? "Read-only окно сценарного эфира"
            : _currentTab == "Broadcast"
            ? "Read-only Экран 2: ведущий и студийная статистика"
            : _currentTab == "Analytics"
            ? "Read-only окно голосования"
            : "Read-only окно сценарной сводки";
    }

    private void RefreshScreenLayoutButtons()
    {
        var active = (Style)FindResource("SmallPillButtonActive");
        var normal = (Style)FindResource("SmallPillButton");
        BtnScreenLayoutHost.Style = _screenLayoutMode == "Host" ? active : normal;
        BtnScreenLayoutStudio.Style = _screenLayoutMode == "StudioStats" ? active : normal;
        BtnScreenLayoutDouble.Style = _screenLayoutMode == "Double" ? active : normal;
    }

    private void ApplyScreenLayout()
    {
        SingleHostPanel.Visibility = _screenLayoutMode == "Host" ? Visibility.Visible : Visibility.Collapsed;
        SingleStudioPanel.Visibility = _screenLayoutMode == "StudioStats" ? Visibility.Visible : Visibility.Collapsed;
        DoubleScreenPanel.Visibility = _screenLayoutMode == "Double" ? Visibility.Visible : Visibility.Collapsed;
        RefreshVisibleMirrors();
    }

    private void RefreshVisibleMirrors()
    {
        if (_lastSnapshot is not null)
        {
            RefreshVisibleMirrors(_lastSnapshot);
        }
    }

    private void RefreshVisibleMirrors(SidePanelSnapshot snapshot)
    {
        if (_currentTab == "Host")
        {
            HostMirror.UpdateSnapshot(snapshot);
            return;
        }

        if (_currentTab != "Broadcast")
        {
            return;
        }

        switch (_screenLayoutMode)
        {
            case "Host":
                HostMirrorSingle.UpdateSnapshot(snapshot);
                break;
            case "StudioStats":
                StudioMirrorSingle.UpdateSnapshot(snapshot);
                break;
            default:
                HostMirrorDouble.UpdateSnapshot(snapshot);
                StudioMirrorDouble.UpdateSnapshot(snapshot);
                break;
        }
    }

    private void ReplaceRows(ObservableCollection<SidePanelPlayerViewModel> target, IReadOnlyList<SidePanelPlayerViewModel> source)
    {
        if (RowsMatch(target, source))
        {
            return;
        }

        target.Clear();
        foreach (var row in source)
        {
            target.Add(row);
        }
    }

    private static bool RowsMatch(IReadOnlyList<SidePanelPlayerViewModel> current, IReadOnlyList<SidePanelPlayerViewModel> next)
    {
        if (current.Count != next.Count)
        {
            return false;
        }

        for (var index = 0; index < current.Count; index++)
        {
            if (!RowsMatch(current[index], next[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool RowsMatch(SidePanelPlayerViewModel left, SidePanelPlayerViewModel right)
    {
        return left.Name == right.Name &&
               left.CorrectCount == right.CorrectCount &&
               left.WrongCount == right.WrongCount &&
               left.BankTotal == right.BankTotal &&
               Math.Abs(left.SuccessRate - right.SuccessRate) < 0.001 &&
               left.IsCurrent == right.IsCurrent &&
               left.IsActive == right.IsActive &&
               left.IsEliminated == right.IsEliminated &&
               left.IsStrongest == right.IsStrongest &&
               left.IsWeakest == right.IsWeakest &&
               left.IsPredicted == right.IsPredicted;
    }

    public void RefreshPresets(IReadOnlyList<GamePreset> presets, int? selectedPresetId)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => RefreshPresets(presets, selectedPresetId));
            return;
        }

        _presets.Clear();
        _presets.AddRange(presets);
        _isPresetSelectionInternal = true;
        CmbPresets.ItemsSource = null;
        CmbPresets.ItemsSource = _presets;
        CmbPresets.SelectedValue = selectedPresetId;
        _isPresetSelectionInternal = false;
        BtnApplyPreset.IsEnabled = selectedPresetId.HasValue;
        BtnApplyPreset.IsHitTestVisible = BtnApplyPreset.IsEnabled;
        BtnApplyPreset.Opacity = BtnApplyPreset.IsEnabled ? 1 : 0.82;
    }

    private void RenderOverviewChain(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        OverviewChainPanel.Children.Clear();
        var descendingChain = ascendingChain.Reverse().ToArray();
        for (var index = 0; index < descendingChain.Length; index++)
        {
            var level = descendingChain.Length - index;
            OverviewChainPanel.Children.Add(CreateChainChip(descendingChain[index], level, currentChainIndex, ascendingChain.Count));
        }
    }

    private void RenderLiveChain(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        LiveChainPanel.Children.Clear();
        for (var index = 0; index < ascendingChain.Count; index++)
        {
            var chip = CreateChainChip(ascendingChain[index], index + 1, currentChainIndex, ascendingChain.Count);
            chip.Margin = new Thickness(0, 0, 8, 8);
            LiveChainPanel.Children.Add(chip);
        }
    }

    private Border CreateChainChip(int amount, int level, int currentChainIndex, int maxLevel)
    {
        var activeLevel = Math.Clamp(currentChainIndex + 1, 1, Math.Max(maxLevel, 1));
        var isActive = level == activeLevel;
        var isPassed = currentChainIndex >= level;
        return new Border
        {
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(11, 7, 11, 7),
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(1),
            BorderBrush = isActive ? new SolidColorBrush(Color.FromRgb(74, 97, 123)) : new SolidColorBrush(Color.FromRgb(30, 40, 52)),
            Background = isActive
                ? new SolidColorBrush(Color.FromRgb(22, 33, 48))
                : isPassed
                    ? new SolidColorBrush(Color.FromRgb(17, 24, 33))
                    : new SolidColorBrush(Color.FromRgb(13, 20, 29)),
            Child = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = isActive ? Brushes.White : (Brush)FindResource("SecondaryTextBrush"),
                FontWeight = FontWeights.Bold,
                Text = amount >= 1000 ? $"{amount / 1000}K" : amount.ToString()
            }
        };
    }

    private void RenderOverviewRounds(int roundNumber)
    {
        OverviewRoundsPanel.Children.Clear();
        for (var round = 1; round <= 7; round++)
        {
            var isActive = round == roundNumber;
            var isPassed = round < roundNumber;
            OverviewRoundsPanel.Children.Add(new Border
            {
                Margin = new Thickness(0, 0, 0, 4),
                Padding = new Thickness(10, 9, 10, 9),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                BorderBrush = isActive ? new SolidColorBrush(Color.FromRgb(66, 96, 132)) : new SolidColorBrush(Color.FromRgb(30, 40, 52)),
                Background = isActive
                    ? new SolidColorBrush(Color.FromRgb(18, 33, 44))
                    : isPassed
                        ? new SolidColorBrush(Color.FromRgb(16, 23, 32))
                        : new SolidColorBrush(Color.FromRgb(12, 18, 26)),
                Child = new TextBlock
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = isActive ? Brushes.White : (Brush)FindResource("SecondaryTextBrush"),
                    FontWeight = FontWeights.Bold,
                    Text = $"R{round}"
                }
            });
        }
    }

    private void RenderAnalyticsRoundChips(int roundNumber)
    {
        AnalyticsRoundChipsPanel.Children.Clear();
        AnalyticsRoundChipsPanel.Children.Add(CreateRoundChip("Все", roundNumber <= 0));
        for (var round = 1; round <= 7; round++)
        {
            AnalyticsRoundChipsPanel.Children.Add(CreateRoundChip($"R{round}", round == roundNumber));
        }
    }

    private Button CreateRoundChip(string label, bool isActive) => new()
    {
        Margin = new Thickness(0, 0, 8, 8),
        Padding = new Thickness(14, 8, 14, 8),
        Style = (Style)FindResource(isActive ? "SmallPillButtonActive" : "SmallPillButton"),
        Content = label,
        IsEnabled = false
    };

    private void RenderPreGameSteps(GameState state)
    {
        PreGameStepsPanel.Children.Clear();
        var currentStage = state switch
        {
            GameState.IntroOpening => 1,
            GameState.IntroNarrative => 2,
            GameState.PlayerIntro => 3,
            GameState.RulesExplanation => 4,
            GameState.RoundReady or GameState.Playing or GameState.RoundSummary or GameState.Voting or GameState.Discussion or GameState.Reveal or GameState.Elimination or GameState.FinalDuel => 5,
            _ => 0
        };

        AddPreGameStep(1, "OPENING", "Логотип игры на экране", currentStage);
        AddPreGameStep(2, "INTRO 1", "Рассказ о шоу", currentStage);
        AddPreGameStep(3, "INTRO 2", "Представление игроков", currentStage);
        AddPreGameStep(4, "RULES", "Правила игры и подготовка раунда", currentStage);
    }

    private void AddPreGameStep(int step, string title, string detail, int currentStage)
    {
        var isCurrent = currentStage == step;
        var isDone = currentStage > step;
        var brush = isCurrent
            ? (Brush)FindResource("AccentBlueBrush")
            : isDone
                ? (Brush)FindResource("AccentTealBrush")
                : (Brush)FindResource("SecondaryTextBrush");
        var numberBubble = new Border
        {
            Width = 42,
            Height = 42,
            Background = Brushes.Transparent,
            BorderBrush = brush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(21),
            Child = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = brush,
                FontWeight = FontWeights.Bold,
                Text = step.ToString()
            }
        };

        var details = new StackPanel
        {
            Margin = new Thickness(16, 0, 0, 0)
        };
        details.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeights.Bold
        });
        details.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = (Brush)FindResource("SecondaryTextBrush"),
            Text = detail
        });

        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(numberBubble);
        layout.Children.Add(details);
        Grid.SetColumn(details, 1);

        PreGameStepsPanel.Children.Add(new Border
        {
            Margin = new Thickness(0, 0, 0, 14),
            Padding = new Thickness(14, 12, 14, 12),
            Background = new SolidColorBrush(Color.FromRgb(17, 23, 33)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(30, 40, 52)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Child = layout
        });
    }

    private void RefreshLiveFinalDuel(SidePanelSnapshot snapshot)
    {
        var shouldShow = snapshot.CurrentState == GameState.FinalDuel && snapshot.Finalists.Count == 2;
        LiveDuelPanel.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        LiveStatsSection.Visibility = shouldShow ? Visibility.Collapsed : Visibility.Visible;

        if (!shouldShow)
        {
            return;
        }

        var finalistOne = snapshot.Finalists[0];
        var finalistTwo = snapshot.Finalists[1];
        var oneIsCurrent = finalistOne.Equals(snapshot.FinalDuelCurrentPlayer, StringComparison.OrdinalIgnoreCase);
        var twoIsCurrent = finalistTwo.Equals(snapshot.FinalDuelCurrentPlayer, StringComparison.OrdinalIgnoreCase);

        TxtLiveFinalistOne.Text = finalistOne;
        TxtLiveFinalistTwo.Text = finalistTwo;
        TxtLiveFinalScoreOne.Text = snapshot.FinalistOneScore.ToString();
        TxtLiveFinalScoreTwo.Text = snapshot.FinalistTwoScore.ToString();
        TxtLiveFinalAnsweredOne.Text = $"{snapshot.FinalistOneAnswered} ответов";
        TxtLiveFinalAnsweredTwo.Text = $"{snapshot.FinalistTwoAnswered} ответов";
        TxtLiveDuelSeries.Text = snapshot.IsSuddenDeath ? "SUDDEN DEATH" : "Серия из 5 вопросов";
        TxtLiveDuelSeries.Foreground = snapshot.IsSuddenDeath
            ? (Brush)FindResource("AccentRedBrush")
            : (Brush)FindResource("SecondaryTextBrush");
        TxtLiveDuelCurrentPlayer.Text = $"Ход: {(string.IsNullOrWhiteSpace(snapshot.FinalDuelCurrentPlayer) ? "—" : snapshot.FinalDuelCurrentPlayer)}";
        TxtLiveDuelCurrentPlayer.Foreground = snapshot.IsSuddenDeath
            ? (Brush)FindResource("AccentRedBrush")
            : (Brush)FindResource("AccentBlueBrush");
        LiveSuddenDeathBadge.Visibility = snapshot.IsSuddenDeath ? Visibility.Visible : Visibility.Collapsed;

        UpdateLiveDuelCardChrome(LiveFinalistOneBorder, oneIsCurrent);
        UpdateLiveDuelCardChrome(LiveFinalistTwoBorder, twoIsCurrent);
    }

    private static void UpdateLiveDuelCardChrome(Border border, bool isCurrentPlayer)
    {
        border.Background = isCurrentPlayer
            ? new SolidColorBrush(Color.FromRgb(26, 43, 72))
            : new SolidColorBrush(Color.FromRgb(19, 26, 37));
        border.BorderBrush = isCurrentPlayer
            ? new SolidColorBrush(Color.FromRgb(105, 143, 221))
            : new SolidColorBrush(Color.FromRgb(51, 64, 90));
    }

    private void RefreshLiveStateOverlay(SidePanelSnapshot snapshot)
    {
        LiveStateOverlay.Visibility = Visibility.Collapsed;
    }

    private void SidePanel_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!HandleScreenshotHotkeys(e))
        {
            return;
        }

        e.Handled = true;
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
                CaptureScreenshot(ScreenshotCaptureMode.FullScreen);
                return true;
            case Key.Z:
                CaptureScreenshot(ScreenshotCaptureMode.Region);
                return true;
            default:
                return false;
        }
    }

    private void CaptureScreenshot(ScreenshotCaptureMode captureMode)
    {
        try
        {
            ScreenCaptureWorkflow.TryOpenAnnotator(
                this,
                captureMode,
                ResolveScreenshotFolder(),
                "WeakestLink_Monitor2",
                message => TxtFooterHint.Text = message);
        }
        catch (Exception ex)
        {
            ObsidianMessageBox.Warn(this, $"Не удалось открыть редактор скриншота.\n{ex.Message}", "Скриншот Monitor 2");
        }
    }

    private static bool IsTextInputFocused()
    {
        return Keyboard.FocusedElement is TextBox or PasswordBox or ComboBox;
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

    private void ApplyMonitorChrome()
    {
        PreviewBadge.Visibility = _isPreviewMode ? Visibility.Visible : Visibility.Collapsed;

        var label = _isPreviewMode
            ? $"Preview {_screenIndex}"
            : $"Экран {_screenIndex}";
        TxtChromeScreenLabel.Text = label;
        TxtFooterHint.Text = _isPreviewMode
            ? $"{label} на основном экране"
            : $"Read-only {label}";
        TxtSettingsMonitorMode.Text = _isPreviewMode
            ? $"{label} на основном экране"
            : label;
        Title = _isPreviewMode
            ? $"Слабое Звено — {label}"
            : $"Слабое Звено — Монитор {_screenIndex}";
    }

    public void RefreshWebRemote(string? url, bool isLocalhostOnly, string? currentPin)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => RefreshWebRemote(url, isLocalhostOnly, currentPin));
            return;
        }

        var normalizedUrl = string.IsNullOrWhiteSpace(url) ? string.Empty : url.Trim();
        var normalizedPin = string.IsNullOrWhiteSpace(currentPin) ? "0000" : currentPin.Trim();
        var urlChanged = !string.Equals(_lastRemoteUrl, normalizedUrl, StringComparison.Ordinal);
        var pinChanged = !string.Equals(_lastRemotePin, normalizedPin, StringComparison.Ordinal);
        var localhostChanged = _lastRemoteLocalhostOnly != isLocalhostOnly;

        if (!urlChanged && !pinChanged && !localhostChanged)
        {
            return;
        }

        _lastRemoteUrl = normalizedUrl;
        _lastRemotePin = normalizedPin;
        _lastRemoteLocalhostOnly = isLocalhostOnly;

        TxtSettingsRemoteStatus.Text = string.IsNullOrWhiteSpace(normalizedUrl)
            ? "Не запущен"
            : isLocalhostOnly
                ? "Доступен (localhost)"
                : "Доступен";
        TxtSettingsRemoteUrl.Text = string.IsNullOrWhiteSpace(normalizedUrl) ? "Не запущен" : normalizedUrl;
        TxtSettingsPin.Text = normalizedPin;
        TxtSettingsRemoteHint.Visibility = isLocalhostOnly && !string.IsNullOrWhiteSpace(normalizedUrl)
            ? Visibility.Visible
            : Visibility.Collapsed;
        TxtSettingsRemoteHint.Text = isLocalhostOnly
            ? "Только localhost. Для планшета — кнопка ниже."
            : "PIN-код защищает основной web-пульт. Голосование игроков работает отдельно.";
        if (urlChanged)
        {
            SidePanelQrImage.Source = string.IsNullOrWhiteSpace(normalizedUrl)
                ? null
                : GenerateQrCode(normalizedUrl);
        }

        BtnNetworkAccess.IsEnabled = true;
        BtnNetworkAccess.IsHitTestVisible = isLocalhostOnly;
        BtnNetworkAccess.Opacity = isLocalhostOnly ? 1 : 0.82;
    }

    private void TopChrome_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (!_isPreviewMode)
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

    private BitmapImage? GenerateQrCode(string url)
    {
        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrData);
            using var stream = new MemoryStream(qrCode.GetGraphic(6));
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    private static string FormatNumber(int value) => value.ToString("N0").Replace(",", " ");
}
