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
    private readonly Dictionary<int, TextBlock> _chainLabels = [];
    private readonly Dictionary<string, BitmapImage?> _imageCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly GameClient _client = new();
    private readonly GameEngine _engine;
    private int[] _chainAmountsAscending = Constants.FallbackBankChain.ToArray();
    private int[] _chainAmountsDescendingWithZero = [50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000, 0];

    private VotingBroadcastPayload? _votingPayload;
    private Rect _restoreBounds;
    private bool _hasRestoreBounds;
    private bool _isFullscreen;
    public bool StartFullscreen { get; set; } = true;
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

            case GameCommands.BankChain:
                var parsedChain = ParseBankChain(parts.ElementAtOrDefault(1));
                if (parsedChain.Length > 0)
                {
                    UpdateBankChain(parsedChain);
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

            case GameCommands.VotingTimer:
                if (parts.Length > 1 &&
                    int.TryParse(parts[1], out var voteSeconds) &&
                    _votingPayload is not null)
                {
                    _votingPayload.SecondsRemaining = voteSeconds;
                    RefreshVotingOverlay();
                }

                break;

            case GameCommands.Vote:
                if (parts.Length > 1 &&
                    parts[1].Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
                {
                    ClearVotingPayload();
                    break;
                }

                if (VotingBroadcastPayload.TryDeserialize(parts.ElementAtOrDefault(1), out var payload) &&
                    payload is not null)
                {
                    ApplyVotingPayload(payload);
                }

                break;

            case GameCommands.Eliminate:
                ShowElimination(parts.ElementAtOrDefault(1));
                if (_votingPayload is not null)
                {
                    _votingPayload.State = nameof(GameState.Elimination);
                    _votingPayload.SelectedPlayer = parts.ElementAtOrDefault(1) ?? string.Empty;
                    RefreshVotingOverlay();
                }

                break;

            case GameCommands.ClearElimination:
                HideElimination();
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
                HideElimination();
                ClearVotingPayload();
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

        var activeAmount = BankChainProgress.GetNextTargetAmount(_chainAmountsAscending, chainIndex);

        var activeBrush = CreateFrozenBrush(Color.FromRgb(255, 34, 34));

        foreach (var pair in _chainLabels)
        {
            pair.Value.Foreground = pair.Key == activeAmount
                ? activeBrush
                : Brushes.White;
        }
    }

    public void UpdateBankChain(IReadOnlyList<int> ascendingChain)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateBankChain(ascendingChain));
            return;
        }

        _chainAmountsAscending = ascendingChain.ToArray();
        _chainAmountsDescendingWithZero = [.. _chainAmountsAscending.Reverse(), 0];
        BuildChain();
        UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank);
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

        if (state is not (GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination))
        {
            ClearVotingPayload();
            HideElimination();
        }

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

    private void ApplyVotingPayload(VotingBroadcastPayload payload)
    {
        _votingPayload = payload;
        RefreshVotingOverlay();
    }

    private void ClearVotingPayload()
    {
        _votingPayload = null;
        VotingOverlay.Visibility = Visibility.Collapsed;
    }

    private void RefreshVotingOverlay()
    {
        if (_votingPayload is null || !IsVotingState(_votingPayload.State))
        {
            VotingOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var accentColor = ResolveVotingAccent(_votingPayload);
        var accentBrush = CreateFrozenBrush(accentColor);
        var timerBrush = Math.Max(_votingPayload.SecondsRemaining, 0) switch
        {
            <= 10 => CreateFrozenBrush(Color.FromRgb(255, 84, 84)),
            <= 20 => CreateFrozenBrush(Color.FromRgb(244, 194, 76)),
            _ => accentBrush
        };

        VotingOverlay.Visibility = Visibility.Visible;
        VotingCardBorder.BorderBrush = accentBrush;
        VoteStageBadge.BorderBrush = accentBrush;
        VoteStageBadge.Background = CreateFrozenBrush(Color.FromArgb(76, accentColor.R, accentColor.G, accentColor.B));
        TxtVoteStageBadge.Text = _votingPayload.State == nameof(GameState.Elimination)
            ? "РЕШЕНИЕ"
            : $"ШАГ {Math.Clamp(_votingPayload.Stage, 1, 5)}/5";
        TxtVoteHeader.Text = ResolveVotingTitle(_votingPayload);
        TxtVoteSubheader.Text = ResolveVotingSubtitle(_votingPayload);
        TxtVoteTimer.Text = $"{Math.Max(_votingPayload.SecondsRemaining, 0) / 60}:{Math.Max(_votingPayload.SecondsRemaining, 0) % 60:00}";
        TxtVoteTimer.Foreground = timerBrush;
        TxtVoteStrongest.Text = string.IsNullOrWhiteSpace(_votingPayload.StrongestLink)
            ? "—"
            : _votingPayload.StrongestLink.ToUpperInvariant();
        TxtVotePrediction.Text = string.IsNullOrWhiteSpace(_votingPayload.Prediction)
            ? "—"
            : _votingPayload.Prediction.ToUpperInvariant();
        TxtVoteTally.Text = string.IsNullOrWhiteSpace(_votingPayload.TallyText)
            ? "После принятия голосов здесь появится вердикт."
            : _votingPayload.TallyText;
        TxtVoteResults.Text = string.IsNullOrWhiteSpace(_votingPayload.ResultsText)
            ? "Итоги появятся после принятия голосов."
            : _votingPayload.ResultsText;
        VoteTiePanel.Visibility = string.IsNullOrWhiteSpace(_votingPayload.TieMessage)
            ? Visibility.Collapsed
            : Visibility.Visible;
        TxtVoteTie.Text = _votingPayload.TieMessage;

        if (_votingPayload.State == nameof(GameState.Elimination) &&
            !string.IsNullOrWhiteSpace(_votingPayload.SelectedPlayer))
        {
            ShowElimination(_votingPayload.SelectedPlayer);
        }
    }

    private void ShowElimination(string? playerName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ShowElimination(playerName));
            return;
        }

        TxtVoteEliminationName.Text = string.IsNullOrWhiteSpace(playerName)
            ? "—"
            : playerName.Trim().ToUpperInvariant();
        VoteEliminationOverlay.Visibility = Visibility.Visible;
    }

    private void HideElimination()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(HideElimination);
            return;
        }

        VoteEliminationOverlay.Visibility = Visibility.Collapsed;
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

        if (StartFullscreen)
        {
            SetFullscreen(true, preserveCurrentBounds: false);
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            _isFullscreen = false;
        }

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

        foreach (var amount in _chainAmountsDescendingWithZero)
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

    private static int[] ParseBankChain(string? rawChain)
    {
        return string.IsNullOrWhiteSpace(rawChain)
            ? []
            : rawChain
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => int.TryParse(value, out var parsed) ? parsed : 0)
                .Where(value => value > 0)
                .ToArray();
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

    private static bool IsVotingState(string rawState) =>
        rawState is nameof(GameState.Voting) or
            nameof(GameState.Reveal) or
            nameof(GameState.Discussion) or
            nameof(GameState.Elimination);

    private static string ResolveVotingTitle(VotingBroadcastPayload payload) =>
        payload.State switch
        {
            nameof(GameState.Reveal) => "ВСКРЫТИЕ ТАБЛИЧЕК",
            nameof(GameState.Discussion) => "ВЕРДИКТ",
            nameof(GameState.Elimination) => "СЛАБОЕ ЗВЕНО",
            _ when payload.Stage >= 3 => "МОТОР ИДЁТ",
            _ when payload.VotesAccepted => "ГОЛОСА ЗАФИКСИРОВАНЫ",
            _ => "ИДЁТ ГОЛОСОВАНИЕ"
        };

    private static string ResolveVotingSubtitle(VotingBroadcastPayload payload)
    {
        if (!string.IsNullOrWhiteSpace(payload.Reason))
        {
            return payload.Reason;
        }

        return payload.State switch
        {
            nameof(GameState.Elimination) => "Студия приняла решение по выбыванию.",
            nameof(GameState.Discussion) => "Сильное звено озвучивает вердикт.",
            nameof(GameState.Reveal) => "Таблички раскрыты, результаты объявлены.",
            _ when payload.Stage >= 3 => "Съёмка возобновлена. Ведущая ведёт сцену к поднятию табличек.",
            _ when payload.Stage == 2 && payload.VotesAccepted => "Голоса собраны и зафиксированы вне эфира.",
            _ when payload.Stage == 2 => "Идёт служебный сбор голосов при остановленном моторе.",
            _ => "Студия готовится к сцене голосования."
        };
    }

    private static Color ResolveVotingAccent(VotingBroadcastPayload payload)
    {
        if (!string.IsNullOrWhiteSpace(payload.TieMessage))
        {
            return Color.FromRgb(197, 149, 67);
        }

        return payload.State switch
        {
            nameof(GameState.Elimination) => Color.FromRgb(193, 70, 74),
            nameof(GameState.Discussion) => Color.FromRgb(193, 70, 74),
            nameof(GameState.Reveal) => Color.FromRgb(197, 149, 67),
            _ when payload.Stage >= 2 => Color.FromRgb(63, 176, 179),
            _ => Color.FromRgb(78, 116, 184)
        };
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
