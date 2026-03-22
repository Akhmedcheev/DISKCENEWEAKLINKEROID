using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

/// <summary>
/// Экран для игроков в студии: цепочка, таймер, банк раунда и финальная дуэль.
/// </summary>
public partial class AudienceScreen : Window
{
    private static readonly int[] ChainAmountsAscending = [1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000];
    private static readonly int[] ChainAmountsDescendingWithZero = [50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000, 0];

    private readonly Dictionary<int, TextBlock> _chainLabels = [];
    private readonly Dictionary<string, BitmapImage?> _imageCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly GameClient _client = new();
    private readonly GameEngine _engine;

    private Rect _restoreBounds;
    private bool _hasRestoreBounds;
    private bool _isFullscreen;
    private string _finalistOneName = "ФИНАЛИСТ 1";
    private string _finalistTwoName = "ФИНАЛИСТ 2";

    public AudienceScreen(GameEngine engine)
    {
        _engine = engine;

        InitializeComponent();
        BuildChain();
        RenderFinalBadges(FinalistOneBadgePanel, Enumerable.Repeat<bool?>(null, 5).ToArray());
        RenderFinalBadges(FinalistTwoBadgePanel, Enumerable.Repeat<bool?>(null, 5).ToArray());
        ApplyNameplateTexture();

        Loaded += AudienceScreen_Loaded;
        Closed += AudienceScreen_Closed;
        PreviewKeyDown += AudienceScreen_PreviewKeyDown;
        MouseRightButtonDown += AudienceScreen_MouseRightButtonDown;
        MouseLeftButtonDown += AudienceScreen_MouseLeftButtonDown;

        _engine.BankChanged += Engine_BankChanged;
        _engine.StateChanged += Engine_StateChanged;
        _client.MessageReceived += Client_MessageReceived;

        try
        {
            _ = _client.StartAsync("127.0.0.1", 8888);
        }
        catch
        {
        }

        UpdateRound(_engine.CurrentRound);
        UpdateCurrentPlayer(_engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer);
        UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank);
        UpdateTimer("0:00", -1);
        ApplyState(_engine.CurrentState);
    }

    public void HandleCommand(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => HandleCommand(message));
            return;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var parts = message.Split('|');
        if (parts.Length == 0)
        {
            return;
        }

        switch (parts[0])
        {
            case GameCommands.UpdateBank:
                if (parts.Length > 2 &&
                    int.TryParse(parts[1], out var chainIndex) &&
                    int.TryParse(parts[2], out var roundBank))
                {
                    UpdateBank(chainIndex, roundBank);
                }

                break;

            case "TIMER":
                var timerText = parts.ElementAtOrDefault(1) ?? "0:00";
                var parsedSeconds = parts.Length > 2 && int.TryParse(parts[2], out var timerSeconds)
                    ? timerSeconds
                    : TryParseTimer(timerText);
                UpdateTimer(timerText, parsedSeconds);
                break;

            case GameCommands.UpdateTimer:
                if (parts.Length > 1 && int.TryParse(parts[1], out var seconds))
                {
                    UpdateTimer(FormatTimer(seconds), seconds);
                }

                break;

            case GameCommands.CurrentPlayer:
                UpdateCurrentPlayer(parts.ElementAtOrDefault(1));
                break;

            case GameCommands.State:
            case GameCommands.SetState:
                if (parts.Length > 1 &&
                    Enum.TryParse<GameState>(parts[1], ignoreCase: true, out var state))
                {
                    ApplyState(state);
                }

                break;

            case GameCommands.DuelUpdate:
                HandleDuelUpdate(parts);
                break;

            case "FINAL_SHOW":
                ShowFinalDuel(parts.ElementAtOrDefault(1), parts.ElementAtOrDefault(2));
                break;

            case "FINAL_HIDE":
                HideFinalDuel();
                break;

            case "FINAL_UPDATE":
                UpdateFinalDuel();
                break;

            case GameCommands.HostMessage:
                if (parts.Length > 1 && parts[1].Equals("[ЛОГОТИП ИГРЫ]", StringComparison.OrdinalIgnoreCase))
                {
                    ShowLogo();
                }
                else if (parts.Length > 1 && parts[1].Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
                {
                    HideLogo();
                }

                break;

            case GameCommands.ResetGame:
                HideLogo();
                HideFinalDuel();
                UpdateRound(0);
                UpdateCurrentPlayer(null);
                UpdateBank(0, 0);
                UpdateTimer("0:00", -1);
                ShowPhase(FormatStateLabel(GameState.Idle));
                break;
        }
    }

    public void UpdateBank(int chainIndex, int roundBank)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateBank(chainIndex, roundBank));
            return;
        }

        TxtBank.Text = FormatAmount(roundBank);

        var activeAmount = chainIndex <= 0
            ? 0
            : ChainAmountsAscending[Math.Min(chainIndex, ChainAmountsAscending.Length) - 1];

        var activeBrush = CreateFrozenBrush(Color.FromRgb(255, 34, 34));

        foreach (var pair in _chainLabels)
        {
            pair.Value.Foreground = pair.Key == activeAmount
                ? activeBrush
                : Brushes.White;
        }
    }

    public void UpdateRound(int roundNumber)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateRound(roundNumber));
            return;
        }

        TxtRound.Text = roundNumber <= 0 ? "Раунд не начат" : $"Раунд {roundNumber}";
    }

    public void UpdateTimer(string timerText, int secondsLeft = -1)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateTimer(timerText, secondsLeft));
            return;
        }

        TxtTimer.Text = string.IsNullOrWhiteSpace(timerText) ? "0:00" : timerText;

        var effectiveSeconds = secondsLeft >= 0
            ? secondsLeft
            : TryParseTimer(timerText);

        TxtTimer.Foreground = effectiveSeconds is >= 0 and <= 10
            ? CreateFrozenBrush(Color.FromRgb(255, 68, 68))
            : Brushes.White;
    }

    public void UpdateCurrentPlayer(string? playerName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateCurrentPlayer(playerName));
            return;
        }

        TxtPlayerName.Text = string.IsNullOrWhiteSpace(playerName) ? string.Empty : playerName;
    }

    public void ShowPhase(string phaseText)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ShowPhase(phaseText));
            return;
        }

        TxtPhase.Text = phaseText;
    }

    public void ApplyState(GameState state)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ApplyState(state));
            return;
        }

        ShowPhase(FormatStateLabel(state));

        if (state == GameState.FinalDuel)
        {
            var finalists = _engine.Finalists.ToArray();
            if (finalists.Length == 2)
            {
                ShowFinalDuel(finalists[0], finalists[1]);
                UpdateFinalDuel();
            }
        }
        else
        {
            HideFinalDuel();
        }
    }

    public void ShowFinalDuel(string? playerOneName, string? playerTwoName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ShowFinalDuel(playerOneName, playerTwoName));
            return;
        }

        _finalistOneName = string.IsNullOrWhiteSpace(playerOneName) ? "ФИНАЛИСТ 1" : playerOneName.Trim();
        _finalistTwoName = string.IsNullOrWhiteSpace(playerTwoName) ? "ФИНАЛИСТ 2" : playerTwoName.Trim();

        TxtFinalistOneName.Text = _finalistOneName.ToUpperInvariant();
        TxtFinalistTwoName.Text = _finalistTwoName.ToUpperInvariant();
        MainLayout.Visibility = Visibility.Collapsed;
        FinalDuelOverlay.Visibility = Visibility.Visible;
        ApplyNameplateTexture();
    }

    public void HideFinalDuel()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(HideFinalDuel);
            return;
        }

        FinalDuelOverlay.Visibility = Visibility.Collapsed;
        MainLayout.Visibility = Visibility.Visible;
    }

    public void UpdateFinalDuel()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(UpdateFinalDuel);
            return;
        }

        var finalists = _engine.Finalists.ToArray();
        if (finalists.Length != 2)
        {
            return;
        }

        ShowFinalDuel(finalists[0], finalists[1]);

        var (playerOne, playerTwo, _) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(
            _engine.GetFinalDuelResults(finalists[0]),
            _engine.GetFinalDuelResults(finalists[1]));

        UpdateFinalDuel(playerOne, playerTwo);
    }

    public void ShowLogo()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(ShowLogo);
            return;
        }

        LogoImage.Source ??= TryLoadBitmap("logotipka.png");
        if (LogoImage.Source is null)
        {
            return;
        }

        LogoOverlay.Visibility = Visibility.Visible;
    }

    public void HideLogo()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(HideLogo);
            return;
        }

        LogoOverlay.Visibility = Visibility.Collapsed;
    }

    public void ToggleLogo()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(ToggleLogo);
            return;
        }

        if (LogoOverlay.Visibility == Visibility.Visible)
        {
            HideLogo();
        }
        else
        {
            ShowLogo();
        }
    }

    private void AudienceScreen_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_hasRestoreBounds)
        {
            _restoreBounds = new Rect(
                Left,
                Top,
                Math.Max(Width, MinWidth),
                Math.Max(Height, MinHeight));
            _hasRestoreBounds = true;
        }

        SetFullscreen(true, preserveCurrentBounds: false);
        Focus();
    }

    private void AudienceScreen_Closed(object? sender, EventArgs e)
    {
        _engine.BankChanged -= Engine_BankChanged;
        _engine.StateChanged -= Engine_StateChanged;
        _client.MessageReceived -= Client_MessageReceived;
        _client.Stop();
    }

    private void AudienceScreen_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 || (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)))
        {
            ToggleFullscreen();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && _isFullscreen)
        {
            SetFullscreen(false);
            e.Handled = true;
        }
    }

    private void AudienceScreen_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        ToggleFullscreen();
        e.Handled = true;
    }

    private void AudienceScreen_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isFullscreen || e.ChangedButton != MouseButton.Left)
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

    private void Engine_BankChanged(object? sender, BankChangedEventArgs e)
    {
        UpdateBank(e.CurrentChainIndex, e.RoundBank);
        UpdateRound(e.CurrentRound);
        UpdateCurrentPlayer(_engine.FinalDuelCurrentPlayer ?? e.CurrentPlayer);
    }

    private void Engine_StateChanged(object? sender, StateChangedEventArgs e)
    {
        ApplyState(e.CurrentState);
    }

    private void Client_MessageReceived(object? sender, MessageReceivedEventArgs e)
    {
        HandleCommand(e.Message);
    }

    private void BuildChain()
    {
        ChainPanel.Children.Clear();
        _chainLabels.Clear();

        foreach (var amount in ChainAmountsDescendingWithZero)
        {
            var label = new TextBlock
            {
                Margin = new Thickness(0, 0, 0, 14),
                FontFamily = new FontFamily("Arial Black"),
                FontSize = 70,
                FontWeight = FontWeights.Black,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Text = FormatAmount(amount)
            };

            TextOptions.SetTextFormattingMode(label, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(label, TextRenderingMode.ClearType);
            ChainPanel.Children.Add(label);
            _chainLabels[amount] = label;
        }
    }

    private void HandleDuelUpdate(IReadOnlyList<string> parts)
    {
        var playerOneName = parts.ElementAtOrDefault(1);
        var playerTwoName = parts.ElementAtOrDefault(2);
        var scoreOne = AudienceScreenFinalDuelHelper.ParseScore(parts.ElementAtOrDefault(3));
        var scoreTwo = AudienceScreenFinalDuelHelper.ParseScore(parts.ElementAtOrDefault(4));

        ShowFinalDuel(playerOneName, playerTwoName);

        var (playerOne, playerTwo, _) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(scoreOne, scoreTwo);
        UpdateFinalDuel(playerOne, playerTwo);
    }

    private void UpdateFinalDuel(IReadOnlyList<bool?> playerOne, IReadOnlyList<bool?> playerTwo)
    {
        RenderFinalBadges(FinalistOneBadgePanel, playerOne);
        RenderFinalBadges(FinalistTwoBadgePanel, playerTwo);
    }

    private void RenderFinalBadges(Panel target, IReadOnlyList<bool?> values)
    {
        target.Children.Clear();

        foreach (var value in values.Take(5))
        {
            var image = TryGetBadgeImage(value);
            if (image is not null)
            {
                target.Children.Add(new Image
                {
                    Width = 112,
                    Height = 112,
                    Margin = new Thickness(12, 0, 12, 0),
                    Source = image,
                    Stretch = Stretch.Uniform
                });
                continue;
            }

            target.Children.Add(new Border
            {
                Width = 112,
                Height = 112,
                Margin = new Thickness(12, 0, 12, 0),
                CornerRadius = new CornerRadius(56),
                BorderThickness = new Thickness(4),
                BorderBrush = value switch
                {
                    true => CreateFrozenBrush(Color.FromRgb(26, 175, 92)),
                    false => CreateFrozenBrush(Color.FromRgb(210, 52, 59)),
                    _ => CreateFrozenBrush(Color.FromRgb(56, 95, 189))
                },
                Background = value switch
                {
                    true => CreateFrozenBrush(Color.FromRgb(18, 120, 63)),
                    false => CreateFrozenBrush(Color.FromRgb(155, 34, 41)),
                    _ => CreateFrozenBrush(Color.FromRgb(38, 67, 143))
                },
                Effect = new DropShadowEffect
                {
                    BlurRadius = 18,
                    Color = Colors.Black,
                    Opacity = 0.35,
                    ShadowDepth = 0
                }
            });
        }
    }

    private BitmapImage? TryGetBadgeImage(bool? value) =>
        value switch
        {
            true => TryLoadBitmap("FIXED final_green.png", "final_green.png"),
            false => TryLoadBitmap("FIXED final_red.png", "final_red.png"),
            _ => TryLoadBitmap("FIXED final_blue.png", "final_blue.png")
        };

    private void ApplyNameplateTexture()
    {
        var nameplate = TryLoadBitmap("FIXED_NEW_GREY_UNUSED.PNG", "final_nameplate.png");

        FinalistOneNameplateImage.Source = nameplate;
        FinalistTwoNameplateImage.Source = nameplate;
        FinalistOneNameplateImage.Visibility = nameplate is null ? Visibility.Collapsed : Visibility.Visible;
        FinalistTwoNameplateImage.Visibility = nameplate is null ? Visibility.Collapsed : Visibility.Visible;
        FinalistOneNameplateFallback.Visibility = nameplate is null ? Visibility.Visible : Visibility.Collapsed;
        FinalistTwoNameplateFallback.Visibility = nameplate is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private BitmapImage? TryLoadBitmap(params string[] fileNames)
    {
        foreach (var root in EnumerateCandidateRoots())
        {
            foreach (var fileName in fileNames)
            {
                var assetPath = System.IO.Path.Combine(root, "Assets", "Images", fileName);
                if (!File.Exists(assetPath))
                {
                    continue;
                }

                if (_imageCache.TryGetValue(assetPath, out var cached))
                {
                    return cached;
                }

                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new System.Uri(assetPath, System.UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    _imageCache[assetPath] = bitmap;
                    return bitmap;
                }
                catch
                {
                    _imageCache[assetPath] = null;
                }
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateCandidateRoots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            if (string.IsNullOrWhiteSpace(start))
            {
                continue;
            }

            var current = start;
            for (var depth = 0; depth < 6 && !string.IsNullOrWhiteSpace(current); depth++)
            {
                if (Directory.Exists(current) && seen.Add(current))
                {
                    yield return current;
                }

                current = Directory.GetParent(current)?.FullName;
            }
        }
    }

    private void ToggleFullscreen() => SetFullscreen(!_isFullscreen);

    private void SetFullscreen(bool isFullscreen, bool preserveCurrentBounds = true)
    {
        if (isFullscreen)
        {
            if (!_isFullscreen && preserveCurrentBounds)
            {
                _restoreBounds = new Rect(
                    Left,
                    Top,
                    Math.Max(ActualWidth, MinWidth),
                    Math.Max(ActualHeight, MinHeight));
                _hasRestoreBounds = true;
            }

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }
        else
        {
            if (!_hasRestoreBounds)
            {
                _restoreBounds = new Rect(120, 120, 1600, 900);
                _hasRestoreBounds = true;
            }

            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = Math.Max(_restoreBounds.Width, MinWidth);
            Height = Math.Max(_restoreBounds.Height, MinHeight);
        }

        _isFullscreen = isFullscreen;
    }

    private static string FormatAmount(int value) => value.ToString("N0").Replace(",", " ");

    private static string FormatTimer(int seconds)
    {
        var clamped = Math.Max(0, seconds);
        return $"{clamped / 60}:{clamped % 60:00}";
    }

    private static int TryParseTimer(string? timerText)
    {
        if (string.IsNullOrWhiteSpace(timerText))
        {
            return -1;
        }

        var parts = timerText.Split(':');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var minutes) ||
            !int.TryParse(parts[1], out var seconds))
        {
            return -1;
        }

        return (minutes * 60) + seconds;
    }

    private static string FormatStateLabel(GameState state) =>
        state switch
        {
            GameState.Playing => "Игра",
            GameState.Voting => "Голосование",
            GameState.Discussion => "Обсуждение",
            GameState.Reveal => "Вскрытие",
            GameState.Elimination => "Выбывание",
            GameState.RoundSummary => "Итоги раунда",
            GameState.FinalDuel => "Финальная дуэль",
            GameState.RoundReady => "Подготовка к раунду",
            GameState.IntroOpening => "Открытие шоу",
            GameState.IntroNarrative => "Интро",
            GameState.PlayerIntro => "Представление игроков",
            GameState.RulesExplanation => "Правила",
            _ => "Ожидание"
        };

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
