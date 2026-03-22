using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QRCoder;
using WeakestLink.Core;

namespace WeakestLink.Views;

[SupportedOSPlatform("windows")]
public partial class SidePanel : Window
{
    private static readonly int[] AscendingChain = [1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000];
    private static readonly int[] DisplayChain = [50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000];
    private readonly ObservableCollection<SidePanelPlayerViewModel> _teamPlayers = [];
    private readonly ObservableCollection<SidePanelPlayerViewModel> _roundPlayers = [];
    private string _currentTab = "Overview";
    private bool _isPreviewMode;

    public SidePanel()
    {
        InitializeComponent();
        OverviewStatsItemsControl.ItemsSource = _roundPlayers;
        LiveStatsItemsControl.ItemsSource = _roundPlayers;
        AnalyticsItemsControl.ItemsSource = _roundPlayers;
        PlayersItemsControl.ItemsSource = _teamPlayers;
        RefreshTabButtons();
        RefreshSectionHeader();
    }

    public void NavigateToTab(string tabName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => NavigateToTab(tabName));
            return;
        }

        _currentTab = tabName switch
        {
            "Live" or "Analytics" or "Players" or "PreGame" or "Settings" => tabName,
            _ => "Overview"
        };

        OverviewView.Visibility = _currentTab == "Overview" ? Visibility.Visible : Visibility.Collapsed;
        LiveView.Visibility = _currentTab == "Live" ? Visibility.Visible : Visibility.Collapsed;
        AnalyticsView.Visibility = _currentTab == "Analytics" ? Visibility.Visible : Visibility.Collapsed;
        PlayersView.Visibility = _currentTab == "Players" ? Visibility.Visible : Visibility.Collapsed;
        PreGameView.Visibility = _currentTab == "PreGame" ? Visibility.Visible : Visibility.Collapsed;
        SettingsView.Visibility = _currentTab == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        RefreshTabButtons();
        RefreshSectionHeader();
    }

    public void SetPreviewMode(bool isPreviewMode)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetPreviewMode(isPreviewMode));
            return;
        }

        _isPreviewMode = isPreviewMode;
        PreviewBadge.Visibility = isPreviewMode ? Visibility.Visible : Visibility.Collapsed;
        TxtChromeScreenLabel.Text = isPreviewMode ? "Preview" : "Экран 2";
        TxtFooterHint.Text = isPreviewMode ? "Preview-режим на основном экране" : "Read-only экран 2";
        TxtSettingsMonitorMode.Text = isPreviewMode ? "Preview на основном экране" : "Экран 2";
    }

    public void UpdateSnapshot(SidePanelSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateSnapshot(snapshot));
            return;
        }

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
        var correctTotal = snapshot.AnalyticsRows.Sum(row => row.CorrectCount);
        var wrongTotal = snapshot.AnalyticsRows.Sum(row => row.WrongCount);
        TxtOverviewCorrectTotal.Text = correctTotal.ToString();
        TxtOverviewWrongTotal.Text = wrongTotal.ToString();
        TxtOverviewSavedRoundValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtOverviewTotalBankMetricValue.Text = FormatNumber(snapshot.TotalBank);
        TxtOverviewChainMetricValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLiveCurrentPlayer.Text = string.IsNullOrWhiteSpace(snapshot.CurrentPlayer) ? "—" : snapshot.CurrentPlayer;
        TxtLiveRoundInfo.Text = snapshot.RoundNumber <= 0 ? "Раунд не начат" : $"Раунд {snapshot.RoundNumber} · {TxtHeaderQuestionCounter.Text} · {snapshot.TimerText}";
        TxtLiveCorrectValue.Text = correctTotal.ToString();
        TxtLiveWrongValue.Text = wrongTotal.ToString();
        TxtLiveSavedBankValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtLiveCurrentChainValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLivePlayForValue.Text = FormatNumber(snapshot.CurrentPotentialBank);
        TxtLivePassedValue.Text = FormatNumber(snapshot.SavedRoundBank);
        TxtLiveTotalValue.Text = FormatNumber(snapshot.RoundBank);
        TxtTeleprompterStatus.Text = snapshot.CurrentState is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation
            ? "СУФЛЁР — PRE-GAME"
            : "СУФЛЁР — ВЫКЛ";
        TxtAnalyticsRoundValue.Text = $"R{Math.Max(snapshot.RoundNumber, 0)}";
        TxtAnalyticsGoalBankValue.Text = FormatNumber(snapshot.RoundTargetBank);
        TxtAnalyticsStrongestValue.Text = string.IsNullOrWhiteSpace(snapshot.StrongestLink) ? "—" : snapshot.StrongestLink;
        TxtAnalyticsTimerValue.Text = snapshot.TimerText;
        TxtAnalyticsPredictionReason.Text = string.IsNullOrWhiteSpace(snapshot.PredictionReason)
            ? "Прогноз появится после завершения раунда."
            : snapshot.PredictionReason;
        TxtPlayersSummary.Text = $"Активных: {snapshot.ActivePlayerCount}  Выбыло: {snapshot.EliminatedPlayerCount}";
        TxtSettingsPresetSummary.Text = $"Раундов: 7   Игроков: {Math.Max(snapshot.PlayerRows.Count, 8)}   Таймер: 2:30{Environment.NewLine}1k – 2k – 5k – 10k – 20k – 30k – 40k – 50k";
        TxtSettingsRemoteStatus.Text = string.IsNullOrWhiteSpace(snapshot.RemoteStatus) ? "Не запущен" : snapshot.RemoteStatus;
        TxtSettingsRemoteUrl.Text = string.IsNullOrWhiteSpace(snapshot.RemoteUrl) ? "Не запущен" : snapshot.RemoteUrl;
        TxtSettingsRemoteHint.Visibility = snapshot.IsLocalhostOnly ? Visibility.Visible : Visibility.Collapsed;
        SidePanelQrImage.Source = string.IsNullOrWhiteSpace(snapshot.RemoteUrl) ? null : GenerateQrCode(snapshot.RemoteUrl);

        ReplaceRows(_teamPlayers, snapshot.PlayerRows);
        ReplaceRows(_roundPlayers, snapshot.AnalyticsRows.Count == 0 ? snapshot.PlayerRows : snapshot.AnalyticsRows);

        if (!_isPreviewMode)
        {
            TxtSettingsMonitorMode.Text = "Экран 2";
        }

        RenderOverviewChain(snapshot);
        RenderLiveChain(snapshot);
        RenderOverviewRounds(snapshot.RoundNumber);
        RenderAnalyticsRoundChips(snapshot.RoundNumber);
        RenderPreGameSteps(snapshot.CurrentState);
    }

    private void BtnTabOverview_Click(object sender, RoutedEventArgs e) => NavigateToTab("Overview");
    private void BtnTabLive_Click(object sender, RoutedEventArgs e) => NavigateToTab("Live");
    private void BtnTabAnalytics_Click(object sender, RoutedEventArgs e) => NavigateToTab("Analytics");
    private void BtnTabPlayers_Click(object sender, RoutedEventArgs e) => NavigateToTab("Players");
    private void BtnTabPreGame_Click(object sender, RoutedEventArgs e) => NavigateToTab("PreGame");
    private void BtnTabSettings_Click(object sender, RoutedEventArgs e) => NavigateToTab("Settings");
    private void BtnTakeScreenshot_Click(object sender, RoutedEventArgs e) => CaptureScreenshot();
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private void RefreshTabButtons()
    {
        var active = (Style)FindResource("NavButtonStyleActive");
        var normal = (Style)FindResource("NavButtonStyle");
        BtnTabOverview.Style = _currentTab == "Overview" ? active : normal;
        BtnTabLive.Style = _currentTab == "Live" ? active : normal;
        BtnTabAnalytics.Style = _currentTab == "Analytics" ? active : normal;
        BtnTabPlayers.Style = _currentTab == "Players" ? active : normal;
        BtnTabPreGame.Style = _currentTab == "PreGame" ? active : normal;
        BtnTabSettings.Style = _currentTab == "Settings" ? active : normal;
    }

    private void RefreshSectionHeader()
    {
        (TxtSectionTitle.Text, TxtSectionSubtitle.Text) = _currentTab switch
        {
            "Live" => ("Эфир", "Живой сценарный экран без операторского управления"),
            "Analytics" => ("Аналитика", "Сильное и слабое звено текущего раунда"),
            "Players" => ("Игроки", "Состав сессии и сводка по участникам"),
            "PreGame" => ("Подготовка", "Студийное вступление и intro-сцены"),
            "Settings" => ("Настройки", "Диагностика Monitor 2 и web remote"),
            _ => ("Обзор", "Сводка раунда, состава и вопроса")
        };
    }

    private void ReplaceRows(ObservableCollection<SidePanelPlayerViewModel> target, IReadOnlyList<SidePanelPlayerViewModel> source)
    {
        target.Clear();
        foreach (var row in source)
        {
            target.Add(row);
        }
    }

    private void RenderOverviewChain(SidePanelSnapshot snapshot)
    {
        OverviewChainPanel.Children.Clear();
        foreach (var amount in DisplayChain)
        {
            OverviewChainPanel.Children.Add(CreateChainChip(amount, snapshot.CurrentChainIndex));
        }
    }

    private void RenderLiveChain(SidePanelSnapshot snapshot)
    {
        LiveChainPanel.Children.Clear();
        foreach (var amount in AscendingChain)
        {
            var chip = CreateChainChip(amount, snapshot.CurrentChainIndex);
            chip.Margin = new Thickness(0, 0, 8, 8);
            LiveChainPanel.Children.Add(chip);
        }
    }

    private Border CreateChainChip(int amount, int currentChainIndex)
    {
        var level = Array.IndexOf(AscendingChain, amount) + 1;
        var isActive = currentChainIndex == level;
        var isPassed = currentChainIndex > level;
        return new Border
        {
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(12, 8, 12, 8),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            BorderBrush = isActive ? new SolidColorBrush(Color.FromRgb(188, 120, 92)) : new SolidColorBrush(Color.FromRgb(49, 53, 61)),
            Background = isActive
                ? Brushes.White
                : isPassed
                    ? new SolidColorBrush(Color.FromRgb(54, 57, 64))
                    : new SolidColorBrush(Color.FromRgb(38, 41, 47)),
            Child = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = isActive ? Brushes.Black : Brushes.White,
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
                Margin = new Thickness(0, 0, 0, 8),
                Padding = new Thickness(12, 16, 12, 16),
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1),
                BorderBrush = isActive ? new SolidColorBrush(Color.FromRgb(63, 187, 204)) : new SolidColorBrush(Color.FromRgb(49, 53, 61)),
                Background = isActive
                    ? new SolidColorBrush(Color.FromRgb(29, 58, 66))
                    : isPassed
                        ? new SolidColorBrush(Color.FromRgb(31, 35, 42))
                        : new SolidColorBrush(Color.FromRgb(24, 27, 33)),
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
            Padding = new Thickness(16),
            Background = new SolidColorBrush(Color.FromRgb(35, 38, 44)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(49, 53, 61)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Child = layout
        });
    }

    private void CaptureScreenshot()
    {
        try
        {
            UpdateLayout();
            Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            var bitmap = WindowScreenshotHelper.Capture(this);

            var screenshotFolder = ResolveScreenshotFolder();
            var screenshotPath = Path.Combine(
                screenshotFolder,
                $"WeakestLink_Monitor2_{DateTime.Now:yyyyMMdd_HHmmss}.png");

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (var fileStream = File.Create(screenshotPath))
            {
                encoder.Save(fileStream);
            }

            try
            {
                Clipboard.SetImage(bitmap);
                TxtFooterHint.Text = $"Скриншот сохранён: {Path.GetFileName(screenshotPath)} и скопирован в буфер.";
            }
            catch
            {
                TxtFooterHint.Text = $"Скриншот сохранён: {Path.GetFileName(screenshotPath)}.";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Не удалось сохранить скриншот.\n{ex.Message}",
                "Скриншот Monitor 2",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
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
