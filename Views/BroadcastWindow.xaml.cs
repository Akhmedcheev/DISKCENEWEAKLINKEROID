using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class BroadcastWindow : Window
{
    private static bool TvOverlayOnlyMode => true;
    private readonly Dictionary<string, BitmapImage?> _imageCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (double Left, double Top)> _chainLayoutCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly GameClient _client = new();
    private readonly GameEngine _engine;
    private int[] _chainAmountsAscending = Constants.FallbackBankChain.ToArray();
    private int[] _chainAmountsDescending = [50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000];

    private VotingBroadcastPayload? _votingPayload;
    private Rect _restoreBounds;
    private bool _hasRestoreBounds;
    private bool _isFullscreen;
    private bool _infoPanelVisible = true;
    private bool _hasRenderedChainLayout;
    private bool _showBankOverlay;
    private bool _forceDuelOverlay;
    private bool _forceRoundGraphics;
    private BroadcastElementMode _elementMode = BroadcastElementMode.Both;
    private int _lastRenderedChainIndex = -1;
    private BroadcastVisualStyle _visualStyle = BroadcastVisualStyle.Premium;
    private string _finalistOneName = "ФИНАЛИСТ 1";
    private string _finalistTwoName = "ФИНАЛИСТ 2";

    public BroadcastWindow(GameEngine engine)
    {
        _engine = engine;

        InitializeComponent();
        ApplyNameplateTexture();
        RenderFinalBadges(FinalistOneBadgePanel, Enumerable.Repeat<bool?>(null, 5).ToArray(), 1);
        RenderFinalBadges(FinalistTwoBadgePanel, Enumerable.Repeat<bool?>(null, 5).ToArray(), 1);
        UpdateFinalDuelMeta(1, 5, isSuddenDeath: false);
        RefreshFinalDuelHighlights();

        Loaded += BroadcastWindow_Loaded;
        Closed += BroadcastWindow_Closed;
        SizeChanged += BroadcastWindow_SizeChanged;
        PreviewKeyDown += BroadcastWindow_PreviewKeyDown;
        MouseRightButtonDown += BroadcastWindow_MouseRightButtonDown;
        MouseLeftButtonDown += BroadcastWindow_MouseLeftButtonDown;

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

        ApplyVisualStyle();
        RefreshVisibleElements();
        UpdateRound(_engine.CurrentRound);
        UpdateCurrentPlayer(_engine.FinalDuelCurrentPlayer ?? _engine.CurrentPlayer);
        UpdateBank(_engine.CurrentChainIndex, _engine.RoundBank, _engine.TotalBank);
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
                    var totalBank = roundBank;
                    if (parts.Length > 3 &&
                        int.TryParse(parts[3], out var parsedTotalBank))
                    {
                        totalBank = parsedTotalBank;
                    }

                    UpdateBank(chainIndex, roundBank, totalBank);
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

            case GameCommands.Question:
                UpdateQuestion(parts.ElementAtOrDefault(1), parts.ElementAtOrDefault(2));
                break;

            case GameCommands.ClearQuestion:
                UpdateQuestion(null, null);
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

            case "SHOW_INFO":
                ShowInfoPanel();
                break;

            case "HIDE_INFO":
                HideInfoPanel();
                break;

            case GameCommands.HostMessage:
                if (TvOverlayOnlyMode)
                {
                    break;
                }

                if (parts.Length > 1 && parts[1].Equals("[ЛОГОТИП ИГРЫ]", StringComparison.OrdinalIgnoreCase))
                {
                    ShowLogo();
                    break;
                }

                if (parts.Length > 1 && parts[1].Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
                {
                    HideLogo();
                    RefreshStatusOverlay();
                    break;
                }

                TxtStatus.Text = string.Join(" | ", parts.Skip(1)).ToUpperInvariant();
                StatusOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.Chromakey:
                SetChromakeyColor(parts.ElementAtOrDefault(1));
                break;

            case GameCommands.Panic:
                if (TvOverlayOnlyMode)
                {
                    HideLogo();
                    HideElimination();
                    ClearVotingPayload();
                    break;
                }

                HideLogo();
                HideElimination();
                ClearVotingPayload();
                TxtStatus.Text = "АВАРИЙНАЯ ОСТАНОВКА";
                StatusOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.ResetGame:
                ResetDisplay();
                break;
        }
    }

    public void UpdateBank(int chainIndex, int roundBank, int totalBank)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateBank(chainIndex, roundBank, totalBank));
            return;
        }

        TxtInfoBank.Text = FormatAmount(roundBank);
        TxtBankOverlayValue.Text = FormatAmount(totalBank);
        RefreshBankOverlay();
        RebuildChain(chainIndex);
    }

    public void UpdateBankChain(IReadOnlyList<int> ascendingChain)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateBankChain(ascendingChain));
            return;
        }

        _chainAmountsAscending = ascendingChain.ToArray();
        _chainAmountsDescending = _chainAmountsAscending.Reverse().ToArray();
        RebuildChain(_engine.CurrentChainIndex);
    }

    public void UpdateRound(int roundNumber)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateRound(roundNumber));
            return;
        }

        TxtRound.Text = roundNumber <= 0 ? "R0" : $"R{roundNumber}";
    }

    public void UpdateTimer(string timerText, int secondsLeft = -1)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateTimer(timerText, secondsLeft));
            return;
        }

        TxtTimer.Text = string.IsNullOrWhiteSpace(timerText) ? "0:00" : timerText;
        var neutralColor = _visualStyle == BroadcastVisualStyle.Premium
            ? CreateBrush(Color.FromRgb(238, 244, 255))
            : CreateBrush(Color.FromRgb(255, 231, 135));
        var isPlaying = _engine.CurrentState == GameState.Playing;
        TxtTimer.Foreground = secondsLeft switch
        {
            <= 10 and >= 0 when isPlaying => CreateBrush(Color.FromRgb(229, 72, 72)),
            <= 20 and >= 0 when isPlaying => CreateBrush(Color.FromRgb(213, 178, 61)),
            _ => neutralColor
        };
        TxtTimerState.Text = secondsLeft switch
        {
            < 0 => _engine.CurrentState == GameState.FinalDuel ? "Финальная дуэль" : "Ожидание",
            <= 10 => "Критический отсчёт",
            _ => "Эфирный таймер"
        };
    }

    public void UpdateCurrentPlayer(string? playerName)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateCurrentPlayer(playerName));
            return;
        }

        var displayName = string.IsNullOrWhiteSpace(playerName) ? "—" : playerName.Trim();
        TxtPlayerName.Text = displayName;
        RefreshFinalDuelHighlights();
    }

    public void ApplyState(GameState state)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => ApplyState(state));
            return;
        }

        TxtPhase.Text = FormatStateLabel(state);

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

        RefreshFinalDuelVisibility();
        RefreshBankOverlay();
        RefreshVisibleElements();
        RefreshStatusOverlay();
        RebuildChain(_engine.CurrentChainIndex);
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
        RefreshFinalDuelHighlights();
        RefreshFinalDuelVisibility();
    }

    public void HideFinalDuel()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(HideFinalDuel);
            return;
        }

        if (_forceDuelOverlay)
        {
            RefreshFinalDuelVisibility();
            return;
        }

        FinalDuelOverlay.Visibility = Visibility.Collapsed;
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

        var playerOneResults = _engine.GetFinalDuelResults(finalists[0]);
        var playerTwoResults = _engine.GetFinalDuelResults(finalists[1]);
        var (playerOne, playerTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(
            playerOneResults,
            playerTwoResults);

        var startNumber = (groupIndex * 5) + 1;
        RefreshFinalDuelPresentation(
            playerOne,
            playerTwo,
            startNumber,
            _engine.IsSuddenDeath || playerOneResults.Count > 5 || playerTwoResults.Count > 5);
    }

    public void ShowLogo()
    {
        if (TvOverlayOnlyMode)
        {
            HideLogo();
            return;
        }

        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(ShowLogo);
            return;
        }

        LogoImage.Source ??= TryLoadBitmap("logotipka.png");
        LogoImage.Visibility = LogoImage.Source is null ? Visibility.Collapsed : Visibility.Visible;
        LogoFallback.Visibility = LogoImage.Source is null ? Visibility.Visible : Visibility.Collapsed;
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

    public void ShowInfoPanel()
    {
        if (TvOverlayOnlyMode)
        {
            HideInfoPanel();
            return;
        }

        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(ShowInfoPanel);
            return;
        }

        _infoPanelVisible = true;
        InfoPanel.Visibility = Visibility.Visible;
    }

    public void HideInfoPanel()
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(HideInfoPanel);
            return;
        }

        _infoPanelVisible = false;
        InfoPanel.Visibility = Visibility.Collapsed;
    }

    public void SetChromakeyColor(string? colorText)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetChromakeyColor(colorText));
            return;
        }

        if (string.IsNullOrWhiteSpace(colorText))
        {
            return;
        }

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(colorText);
            var brush = CreateBrush(color);
            RootGrid.Background = brush;
            Background = brush;
        }
        catch
        {
        }
    }

    public void SetVisualStyle(BroadcastVisualStyle style)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetVisualStyle(style));
            return;
        }

        _visualStyle = style;
        ApplyNameplateTexture();
        ApplyVisualStyle();
        RebuildChain(_engine.CurrentChainIndex);
    }

    public void SetElementsMode(BroadcastElementMode mode)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetElementsMode(mode));
            return;
        }

        _elementMode = mode;
        RefreshVisibleElements();
    }

    public void SetBankOverlayVisible(bool isVisible)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetBankOverlayVisible(isVisible));
            return;
        }

        _showBankOverlay = isVisible;
        RefreshBankOverlay();
        RefreshFinalDuelVisibility();
        RefreshVisibleElements();
    }

    public void SetForceRoundGraphics(bool isVisible)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetForceRoundGraphics(isVisible));
            return;
        }

        _forceRoundGraphics = isVisible;
        RefreshVisibleElements();
    }

    public void SetForceDuelOverlay(bool isVisible)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => SetForceDuelOverlay(isVisible));
            return;
        }

        _forceDuelOverlay = isVisible;
        RefreshFinalDuelVisibility();
        RefreshBankOverlay();
        RefreshVisibleElements();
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
        RefreshStatusOverlay();
    }

    private void RefreshVotingOverlay()
    {
        if (TvOverlayOnlyMode)
        {
            VotingOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        if (_votingPayload is null || !IsVotingState(_votingPayload.State))
        {
            VotingOverlay.Visibility = Visibility.Collapsed;
            RefreshStatusOverlay();
            return;
        }

        var accentColor = ResolveVotingAccent(_votingPayload);
        var accentBrush = CreateBrush(accentColor);
        var mutedAccentBrush = CreateBrush(Color.FromArgb(96, accentColor.R, accentColor.G, accentColor.B));

        VotingOverlay.Visibility = Visibility.Visible;
        StatusOverlay.Visibility = Visibility.Collapsed;
        VotingCardBorder.BorderBrush = accentBrush;
        VoteStageBadge.BorderBrush = accentBrush;
        VoteStageBadge.Background = mutedAccentBrush;
        TxtVoteStageBadge.Text = _votingPayload.State == nameof(GameState.Elimination)
            ? "РЕШЕНИЕ"
            : $"ШАГ {Math.Clamp(_votingPayload.Stage, 1, 5)}/5";
        TxtVoteHeader.Text = ResolveVotingTitle(_votingPayload);
        TxtVoteSubheader.Text = ResolveVotingSubtitle(_votingPayload);
        TxtVoteStrongest.Text = string.IsNullOrWhiteSpace(_votingPayload.StrongestLink)
            ? "—"
            : _votingPayload.StrongestLink;
        TxtVotePrediction.Text = string.IsNullOrWhiteSpace(_votingPayload.Prediction)
            ? "—"
            : _votingPayload.Prediction;
        TxtVoteTally.Text = string.IsNullOrWhiteSpace(_votingPayload.TallyText)
            ? "После принятия голосов здесь появится вердикт."
            : _votingPayload.TallyText;
        TxtVoteResults.Text = string.IsNullOrWhiteSpace(_votingPayload.ResultsText)
            ? "Итоги появятся после принятия голосов."
            : _votingPayload.ResultsText;
        TxtVoteTimer.Text = $"{Math.Max(_votingPayload.SecondsRemaining, 0) / 60}:{Math.Max(_votingPayload.SecondsRemaining, 0) % 60:00}";
        TxtVoteTimer.Foreground = Math.Max(_votingPayload.SecondsRemaining, 0) switch
        {
            <= 10 => CreateBrush(Color.FromRgb(229, 72, 72)),
            <= 20 => CreateBrush(Color.FromRgb(213, 178, 61)),
            _ => accentBrush
        };
        VotingTieBorder.Visibility = string.IsNullOrWhiteSpace(_votingPayload.TieMessage)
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
        if (TvOverlayOnlyMode)
        {
            HideElimination();
            return;
        }

        TxtEliminationName.Text = string.IsNullOrWhiteSpace(playerName)
            ? "—"
            : playerName.Trim().ToUpperInvariant();
        EliminationOverlay.Visibility = Visibility.Visible;
    }

    private void HideElimination()
    {
        EliminationOverlay.Visibility = Visibility.Collapsed;
    }

    private void UpdateQuestion(string? question, string? answer)
    {
        TxtQuestion.Text = string.IsNullOrWhiteSpace(question) ? "Вопрос появится здесь" : question;
        TxtAnswer.Text = $"Ответ: {(string.IsNullOrWhiteSpace(answer) ? "—" : answer)}";
        TxtQuestionPlaque.Text = string.IsNullOrWhiteSpace(question) ? "Вопрос" : question;
        QuestionBorder.Visibility = Visibility.Collapsed;
        QuestionPlaque.Visibility = Visibility.Collapsed;
    }

    private void HandleDuelUpdate(IReadOnlyList<string> parts)
    {
        var playerOneName = parts.ElementAtOrDefault(1);
        var playerTwoName = parts.ElementAtOrDefault(2);
        var scoreOne = AudienceScreenFinalDuelHelper.ParseScore(parts.ElementAtOrDefault(3));
        var scoreTwo = AudienceScreenFinalDuelHelper.ParseScore(parts.ElementAtOrDefault(4));
        var (playerOne, playerTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(scoreOne, scoreTwo);

        ShowFinalDuel(playerOneName, playerTwoName);
        var startNumber = (groupIndex * 5) + 1;
        RefreshFinalDuelPresentation(
            playerOne,
            playerTwo,
            startNumber,
            _engine.IsSuddenDeath || scoreOne.Count > 5 || scoreTwo.Count > 5);
    }

    private void RenderFinalBadges(StackPanel target, IReadOnlyList<bool?> values, int startNumber)
    {
        target.Children.Clear();

        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            var number = startNumber + index;
            target.Children.Add(CreateFinalBadge(value, number));
        }
    }

    private void RefreshFinalDuelPresentation(
        IReadOnlyList<bool?> playerOne,
        IReadOnlyList<bool?> playerTwo,
        int startNumber,
        bool isSuddenDeath)
    {
        RenderFinalBadges(FinalistOneBadgePanel, playerOne, startNumber);
        RenderFinalBadges(FinalistTwoBadgePanel, playerTwo, startNumber);
        UpdateFinalDuelMeta(startNumber, Math.Max(playerOne.Count, playerTwo.Count), isSuddenDeath);
        RefreshFinalDuelHighlights();
    }

    private void UpdateFinalDuelMeta(int startNumber, int visibleCount, bool isSuddenDeath)
    {
        var normalizedCount = Math.Max(visibleCount, 1);
        var endNumber = startNumber + normalizedCount - 1;
        var rangeText = $"{startNumber}-{endNumber}";

        TxtFinalDuelStage.Text = isSuddenDeath ? "SUDDEN DEATH" : $"ВОПРОСЫ {rangeText}";
        TxtFinalDuelRange.Text = rangeText;
        TxtFinalDuelProgress.Text = isSuddenDeath
            ? $"SUDDEN DEATH • ВОПРОСЫ {rangeText}"
            : $"ВОПРОСЫ {rangeText}";

        var accent = isSuddenDeath
            ? CreateBrush(Color.FromRgb(227, 92, 92))
            : _visualStyle == BroadcastVisualStyle.Premium
                ? CreateBrush(Color.FromRgb(226, 198, 113))
                : CreateBrush(Color.FromRgb(255, 214, 92));
        var mutedAccent = isSuddenDeath
            ? CreateBrush(Color.FromRgb(244, 166, 166))
            : _visualStyle == BroadcastVisualStyle.Premium
                ? CreateBrush(Color.FromRgb(172, 193, 231))
                : CreateBrush(Color.FromRgb(226, 209, 143));

        TxtFinalDuelStage.Foreground = accent;
        TxtFinalDuelRange.Foreground = mutedAccent;
        TxtFinalDuelProgress.Foreground = mutedAccent;
    }

    private void RefreshFinalDuelHighlights()
    {
        var currentPlayer = string.IsNullOrWhiteSpace(_engine.FinalDuelCurrentPlayer)
            ? TxtPlayerName.Text
            : _engine.FinalDuelCurrentPlayer!.Trim();
        var displayName = string.IsNullOrWhiteSpace(currentPlayer) ? "—" : currentPlayer;
        var isSuddenDeath = _engine.IsSuddenDeath;
        var accent = isSuddenDeath
            ? CreateBrush(Color.FromRgb(227, 92, 92))
            : _visualStyle == BroadcastVisualStyle.Premium
                ? CreateBrush(Color.FromRgb(240, 211, 120))
                : CreateBrush(Color.FromRgb(255, 214, 92));
        var idleAccent = _visualStyle == BroadcastVisualStyle.Premium
            ? CreateBrush(Color.FromRgb(152, 169, 197))
            : CreateBrush(Color.FromRgb(205, 191, 141));

        TxtFinalDuelCurrentPlayer.Text = $"Ход: {displayName}";
        TxtFinalDuelCurrentPlayer.Foreground = string.Equals(displayName, "—", StringComparison.Ordinal)
            ? idleAccent
            : accent;

        ApplyFinalistHighlight(
            FinalistOneCard,
            TxtFinalistOneName,
            TxtFinalistOneStatus,
            string.Equals(displayName, _finalistOneName, StringComparison.OrdinalIgnoreCase),
            isSuddenDeath);
        ApplyFinalistHighlight(
            FinalistTwoCard,
            TxtFinalistTwoName,
            TxtFinalistTwoStatus,
            string.Equals(displayName, _finalistTwoName, StringComparison.OrdinalIgnoreCase),
            isSuddenDeath);
    }

    private void ApplyFinalistHighlight(
        Border card,
        TextBlock nameText,
        TextBlock statusText,
        bool isActive,
        bool isSuddenDeath)
    {
        var activeStatus = isSuddenDeath
            ? CreateBrush(Color.FromRgb(248, 181, 181))
            : CreateBrush(Color.FromRgb(240, 219, 156));
        var inactiveStatus = _visualStyle == BroadcastVisualStyle.Premium
            ? CreateBrush(Color.FromRgb(152, 169, 197))
            : CreateBrush(Color.FromRgb(205, 191, 141));

        card.BorderBrush = Brushes.Transparent;
        card.BorderThickness = new Thickness(0);
        card.Background = Brushes.Transparent;
        card.Opacity = isActive ? 1.0 : 0.95;
        card.Effect = new DropShadowEffect
        {
            BlurRadius = isActive ? 24 : 16,
            Color = isActive
                ? (isSuddenDeath ? Color.FromRgb(176, 38, 38) : Color.FromRgb(168, 123, 33))
                : Colors.Black,
            Opacity = isActive ? 0.28 : 0.10,
            RenderingBias = RenderingBias.Quality,
            ShadowDepth = 0
        };

        nameText.Foreground = isActive ? Brushes.White : CreateBrush(Color.FromRgb(234, 239, 247));
        statusText.Text = isActive ? "ОТВЕЧАЕТ" : "ОЖИДАНИЕ";
        statusText.Foreground = isActive ? activeStatus : inactiveStatus;
        statusText.Visibility = Visibility.Collapsed;
    }

    private FrameworkElement CreateFinalBadge(bool? value, int number)
    {
        var image = TryGetFinalBadgeImage(value);
        if (image is null)
        {
            return CreateFallbackFinalBadge(value, number);
        }

        var badge = new Grid
        {
            Width = 54,
            Height = 54,
            Margin = new Thickness(4, 0, 4, 0),
            IsHitTestVisible = false,
            ClipToBounds = false
        };
        ApplySoftRendering(badge);

        var badgeImage = new Image
        {
            Source = image,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = false
        };
        ApplySoftRendering(badgeImage);
        badge.Children.Add(badgeImage);

        if (!value.HasValue)
        {
            badge.Children.Add(new Viewbox
            {
                Width = 18,
                Height = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Stretch = Stretch.Uniform,
                Child = new TextBlock
                {
                    FontFamily = new FontFamily("Arial Black"),
                    FontSize = 17,
                    FontWeight = FontWeights.Black,
                    Foreground = Brushes.White,
                    Text = number.ToString(),
                    Effect = new DropShadowEffect
                    {
                        BlurRadius = 4,
                        ShadowDepth = 0,
                        Opacity = 0.78,
                        RenderingBias = RenderingBias.Quality,
                        Color = Colors.Black
                    }
                }
            });
        }

        return badge;
    }

    private FrameworkElement CreateFallbackFinalBadge(bool? value, int number)
    {
        var border = new Border
        {
            Width = 54,
            Height = 54,
            Margin = new Thickness(4, 0, 4, 0),
            CornerRadius = new CornerRadius(27),
            BorderThickness = new Thickness(2),
            BorderBrush = value switch
            {
                true => CreateBrush(Color.FromRgb(30, 166, 93)),
                false => CreateBrush(Color.FromRgb(212, 63, 70)),
                _ => CreateBrush(Color.FromRgb(81, 114, 194))
            },
            Background = value switch
            {
                true => CreateBrush(Color.FromRgb(19, 118, 65)),
                false => CreateBrush(Color.FromRgb(148, 33, 40)),
                _ => CreateBrush(Color.FromRgb(35, 68, 144))
            },
            Effect = new DropShadowEffect
            {
                BlurRadius = 14,
                Color = Colors.Black,
                Opacity = 0.26,
                RenderingBias = RenderingBias.Quality,
                ShadowDepth = 0
            }
        };

        border.Child = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontFamily = new FontFamily("Arial Black"),
            FontSize = 16,
            FontWeight = FontWeights.Black,
            Foreground = Brushes.White,
            Text = value.HasValue ? string.Empty : number.ToString()
        };

        return border;
    }

    private BitmapImage? TryGetFinalBadgeImage(bool? value) =>
        value switch
        {
            true => TryLoadBitmap("FIXED final_green.png", "final_green.png"),
            false => TryLoadBitmap("FIXED final_red.png", "final_red.png"),
            _ => TryLoadBitmap("FIXED final_blue.png", "final_blue.png")
        };

    private void ApplyNameplateTexture()
    {
        var nameplate = _visualStyle == BroadcastVisualStyle.Premium
            ? TryLoadBitmap("FIXED_NEW_GREY_UNUSED.PNG", "final_nameplate.png")
            : TryLoadBitmap("final_nameplate.png", "FIXED_NEW_GREY_UNUSED.PNG");

        FinalistOneNameplateImage.Source = nameplate;
        FinalistTwoNameplateImage.Source = nameplate;
        FinalistOneNameplateImage.Visibility = nameplate is null ? Visibility.Collapsed : Visibility.Visible;
        FinalistTwoNameplateImage.Visibility = nameplate is null ? Visibility.Collapsed : Visibility.Visible;
        FinalistOneNameplateFallback.Visibility = nameplate is null ? Visibility.Visible : Visibility.Collapsed;
        FinalistTwoNameplateFallback.Visibility = nameplate is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyVisualStyle()
    {
        var isPremium = _visualStyle == BroadcastVisualStyle.Premium;
        var cardBackground = isPremium ? Color.FromArgb(230, 11, 16, 22) : Color.FromArgb(232, 10, 11, 16);
        var cardBorder = isPremium ? Color.FromRgb(68, 99, 138) : Color.FromRgb(171, 132, 42);
        var statusBorder = isPremium ? Color.FromRgb(74, 88, 116) : Color.FromRgb(137, 109, 38);
        var nameplateBorder = isPremium ? Color.FromRgb(64, 80, 108) : Color.FromRgb(103, 84, 34);
        var timerTexture = TryLoadBitmap("FIXED_NEW_TIMER.png", "TIMER.png", "TIMER_NEW.png");
        TimerBorder.Background = timerTexture is not null
            ? CreateTextureBrush(timerTexture)
            : CreateTimerPlateFill(isPremium);
        TimerBorder.BorderBrush = Brushes.Transparent;
        TimerBorder.BorderThickness = new Thickness(0);
        InfoPanel.Background = CreateBrush(cardBackground);
        InfoPanel.BorderBrush = CreateBrush(cardBorder);
        StatusOverlay.Background = CreateBrush(cardBackground);
        StatusOverlay.BorderBrush = CreateBrush(statusBorder);
        BankOverlay.Background = Brushes.Transparent;
        BankOverlay.BorderBrush = Brushes.Transparent;
        BankOverlay.BorderThickness = new Thickness(0);
        ImgBankOverlay.Source = TryLoadBitmap("FIXED_NEW_overlay_bank.png", "overlay_bank.png");
        FinalistOneCard.Background = Brushes.Transparent;
        FinalistTwoCard.Background = Brushes.Transparent;
        FinalistOneCard.BorderBrush = Brushes.Transparent;
        FinalistTwoCard.BorderBrush = Brushes.Transparent;
        FinalDuelFooter.Background = CreateBrush(cardBackground);
        FinalDuelFooter.BorderBrush = CreateBrush(statusBorder);
        FinalistOneNameplateFallback.Background = CreateBrush(cardBackground);
        FinalistTwoNameplateFallback.Background = CreateBrush(cardBackground);
        FinalistOneNameplateFallback.BorderBrush = CreateBrush(nameplateBorder);
        FinalistTwoNameplateFallback.BorderBrush = CreateBrush(nameplateBorder);
        TxtTimerState.Foreground = isPremium ? CreateBrush(Color.FromRgb(148, 160, 181)) : CreateBrush(Color.FromRgb(212, 190, 116));
        TxtInfoBank.Foreground = isPremium ? CreateBrush(Color.FromRgb(246, 212, 95)) : CreateBrush(Color.FromRgb(255, 214, 92));
        RefreshFinalDuelHighlights();
    }

    private void RefreshVisibleElements()
    {
        var shouldShowChain = _elementMode is BroadcastElementMode.ChainOnly or BroadcastElementMode.Both;
        var shouldShowTimer = _elementMode is BroadcastElementMode.TimerOnly or BroadcastElementMode.Both;
        var shouldShowRoundGraphics = ShouldShowRoundGraphics();

        var wasChainCollapsed = ChainCanvas.Visibility == Visibility.Collapsed;
        ChainCanvas.Visibility = shouldShowRoundGraphics && shouldShowChain
            ? Visibility.Visible
            : Visibility.Collapsed;
        TimerBorder.Visibility = shouldShowRoundGraphics && shouldShowTimer
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Когда ChainCanvas переходит из Collapsed в Visible, ActualHeight ещё 0 —
        // WPF не успел пересчитать layout. Откладываем RebuildChain на один layout pass.
        if (wasChainCollapsed && ChainCanvas.Visibility == Visibility.Visible)
        {
            Dispatcher.InvokeAsync(
                () => RebuildChain(_engine.CurrentChainIndex),
                System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void RefreshBankOverlay()
    {
        var state = _engine.CurrentState;
        var isVotingPhase = state is GameState.Voting or GameState.Reveal or GameState.Discussion;
        BankOverlay.Visibility = _showBankOverlay && !isVotingPhase
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void RefreshFinalDuelVisibility()
    {
        var shouldShow = ShouldShowFinalGraphics();
        FinalDuelOverlay.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        if (shouldShow)
        {
            RefreshFinalDuelHighlights();
        }
    }

    private bool ShouldShowRoundGraphics()
    {
        if (_showBankOverlay || ShouldShowFinalGraphics())
            return false;

        var state = _engine.CurrentState;
        var isVotingPhase = state is GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination;
        if (isVotingPhase)
            return false;

        if (_forceRoundGraphics)
            return true;

        return state is GameState.RoundReady or GameState.Playing or GameState.RoundSummary;
    }

    private bool ShouldShowFinalGraphics()
    {
        if (_showBankOverlay)
        {
            return false;
        }

        if (_forceDuelOverlay)
        {
            return true;
        }

        var finalists = _engine.Finalists.ToArray();
        return finalists.Length == 2 && _engine.CurrentState == GameState.FinalDuel;
    }

    private void RefreshStatusOverlay()
    {
        if (TvOverlayOnlyMode)
        {
            StatusOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        if (VotingOverlay.Visibility == Visibility.Visible ||
            LogoOverlay.Visibility == Visibility.Visible ||
            ShouldShowFinalGraphics())
        {
            StatusOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var state = _engine.CurrentState;
        if (state == GameState.Playing || state == GameState.Idle)
        {
            StatusOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        TxtStatus.Text = FormatStateLabel(state).ToUpperInvariant();
        StatusOverlay.Visibility = Visibility.Visible;
    }

    private void RebuildChain(int chainIndex)
    {
        if (!IsLoaded || ChainCanvas.ActualHeight <= 0)
        {
            return;
        }

        foreach (var child in ChainCanvas.Children.OfType<FrameworkElement>())
        {
            StopPulse(child);
        }

        ChainCanvas.Children.Clear();
        var nextLayoutCache = new Dictionary<string, (double Left, double Top)>(StringComparer.OrdinalIgnoreCase);

        var chainCount = Math.Max(1, _chainAmountsDescending.Length);
        const double chipAspectRatio = 1024.0 / 374.0;
        const double bankAspectRatio = 778.0 / 563.0;
        var baseWidth = _visualStyle == BroadcastVisualStyle.Premium ? 200.0 : 192.0;
        var chipWidth = Math.Clamp(baseWidth, 170.0, 220.0);
        var chipHeight = chipWidth / chipAspectRatio;
        var bankWidth = chipWidth * 1.02;
        var bankHeight = bankWidth / bankAspectRatio;
        var topOffset = 12.0;
        var bottomPadding = 0.0;
        var bankGap = 0.0;
        var slotRegionHeight = Math.Max(
            chipHeight,
            ChainCanvas.ActualHeight - topOffset - bottomPadding - bankGap - bankHeight);
        var rowPitch = chainCount > 1
            ? (slotRegionHeight - chipHeight) / (chainCount - 1)
            : 0.0;
        // Future chips stay on their fixed rows. Passed levels should drop into a
        // bank-side stack that grows upward from the BANK plaque.
        var preferredStackStep = Math.Max(18.0, chipHeight * 0.40);
        var stackGapAboveBank = Math.Max(12.0, chipHeight * 0.16);
        // Банк на расстоянии rowPitch от последнего чипа (как между чипами)
        var lastChipTop = topOffset + (chainCount - 1) * rowPitch;
        var bankTop = lastChipTop + rowPitch;
        var activeAmount = BankChainProgress.GetNextTargetAmount(_chainAmountsAscending, chainIndex);
        var bankElement = CreateBankBaseElement(bankWidth, bankHeight);
        var shouldAnimateLayout = _hasRenderedChainLayout &&
            _engine.CurrentState == GameState.Playing &&
            _lastRenderedChainIndex != chainIndex;

        double GetCenteredLeft(FrameworkElement element)
        {
            var elementWidth = double.IsNaN(element.Width) || element.Width <= 0
                ? chipWidth
                : element.Width;
            return (chipWidth - elementWidth) / 2.0;
        }

        double GetFixedRowTop(int index) => topOffset + (index * rowPitch);

        double GetAlignedRowTop(int index, FrameworkElement element)
        {
            var elementHeight = double.IsNaN(element.Height) || element.Height <= 0
                ? chipHeight
                : element.Height;
            return GetFixedRowTop(index) - ((elementHeight - chipHeight) / 2.0);
        }

        void PlaceChainElement(string key, FrameworkElement element, double left, double top, int zIndex)
        {
            ApplySoftRendering(element);
            Panel.SetZIndex(element, zIndex);

            if (shouldAnimateLayout && _chainLayoutCache.TryGetValue(key, out var previous))
            {
                Canvas.SetLeft(element, previous.Left);
                Canvas.SetTop(element, previous.Top);
                AnimateCanvasProperty(element, Canvas.LeftProperty, previous.Left, left);
                AnimateCanvasProperty(element, Canvas.TopProperty, previous.Top, top);
            }
            else
            {
                element.BeginAnimation(Canvas.LeftProperty, null);
                element.BeginAnimation(Canvas.TopProperty, null);
                Canvas.SetLeft(element, left);
                Canvas.SetTop(element, top);
            }

            nextLayoutCache[key] = (left, top);
            ChainCanvas.Children.Add(element);
        }

        if (activeAmount <= 0)
        {
            for (var index = 0; index < _chainAmountsDescending.Length; index++)
            {
                var amount = _chainAmountsDescending[index];
                var chip = CreateChainChip(amount, chipWidth, chipHeight, isActive: false, isPassed: false, isBankBase: false);
                PlaceChainElement($"CHAIN:{amount}", chip, GetCenteredLeft(chip), GetAlignedRowTop(index, chip), 10 + (chainCount - index));
            }

            PlaceChainElement("BANK_BASE", bankElement, GetCenteredLeft(bankElement), bankTop, 0);
            CommitChainLayoutCache(nextLayoutCache, chainIndex);
            return;
        }

        var activeIndex = Array.IndexOf(_chainAmountsDescending, activeAmount);
        if (activeIndex < 0)
        {
            activeIndex = chainCount - 1;
        }

        var passedCount = Math.Max(0, chainCount - activeIndex - 1);
        var shouldPulseActiveChip = _engine.CurrentState == GameState.Playing;

        for (var index = 0; index < activeIndex; index++)
        {
            var amount = _chainAmountsDescending[index];
            var chip = CreateChainChip(amount, chipWidth, chipHeight, isActive: false, isPassed: false, isBankBase: false);
            PlaceChainElement($"CHAIN:{amount}", chip, GetCenteredLeft(chip), GetAlignedRowTop(index, chip), 10 + (chainCount - index));
        }

        if (passedCount > 0)
        {
            // The passed stack is anchored near the BANK plaque. Older levels stay
            // low, and each newly passed amount lands on top of that stack.
            var stackBaseTop = bankTop - stackGapAboveBank - chipHeight;
            var stackStep = preferredStackStep;
            var topOfStack = stackBaseTop - ((passedCount - 1) * stackStep);

            for (var passedIndex = 0; passedIndex < passedCount; passedIndex++)
            {
                var amount = _chainAmountsDescending[activeIndex + 1 + passedIndex];
                var chip = CreateChainChip(amount, chipWidth, chipHeight, isActive: false, isPassed: true, isBankBase: false);
                var stackTop = topOfStack + (passedIndex * stackStep);
                PlaceChainElement(
                    $"CHAIN:{amount}",
                    chip,
                    GetCenteredLeft(chip),
                    stackTop,
                    20 + (passedCount - passedIndex));
            }
        }

        var activeChip = CreateChainChip(activeAmount, chipWidth, chipHeight, isActive: true, isPassed: false, isBankBase: false);
        if (shouldPulseActiveChip)
        {
            StartPulse(activeChip);
        }
        PlaceChainElement($"CHAIN:{activeAmount}", activeChip, GetCenteredLeft(activeChip), GetAlignedRowTop(activeIndex, activeChip), 100);

        PlaceChainElement("BANK_BASE", bankElement, GetCenteredLeft(bankElement), bankTop, 0);
        CommitChainLayoutCache(nextLayoutCache, chainIndex);
    }

    private FrameworkElement CreateChainChip(int amount, double width, double height, bool isActive, bool isPassed, bool isBankBase)
    {
        var isTopPrizeChip = !isBankBase && amount == 50000;
        var chipWidth = isTopPrizeChip ? width * 1.10 : width;
        var chipHeight = isTopPrizeChip ? height * 1.01 : height;
        var text = _visualStyle == BroadcastVisualStyle.Premium
            ? $"{amount:N0}".Replace(",", " ")
            : amount >= 1000
                ? $"{amount / 1000}K"
                : amount.ToString();
        var texture = ResolveChainTexture(isActive, isBankBase);
        if (texture is null)
        {
            return CreateFallbackChainChip(amount, chipWidth, chipHeight, isActive, isPassed, isBankBase);
        }

        var grid = new Grid
        {
            Width = chipWidth,
            Height = chipHeight,
            IsHitTestVisible = false,
            ClipToBounds = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = isActive ? 22 : isPassed ? 16 : 12,
                Color = isActive
                    ? Color.FromRgb(167, 41, 41)
                    : isBankBase
                        ? Color.FromRgb(68, 84, 112)
                        : Color.FromRgb(6, 10, 17),
                Opacity = isActive ? 0.24 : isPassed ? 0.15 : 0.10,
                RenderingBias = RenderingBias.Quality,
                ShadowDepth = 0
            }
        };
        ApplySoftRendering(grid);

        var chipImage = new Image
        {
            Source = texture,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = false
        };
        ApplySoftRendering(chipImage);
        grid.Children.Add(chipImage);

        // Центр текста строго на оси верхнего эллипса чипа (45.7% высоты текстуры)
        var chipEllipseCenterY = chipHeight * 0.457;
        var chipTextH = chipHeight * 0.42;
        var chipTextW = chipWidth * 0.72;
        grid.Children.Add(new Viewbox
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Width = chipTextW,
            Height = chipTextH,
            Margin = new Thickness(0, chipEllipseCenterY - chipTextH / 2, 0, 0),
            Stretch = Stretch.Uniform,
            Child = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Impact"),
                FontSize = 40,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Text = text,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 4,
                    ShadowDepth = 0,
                    Opacity = 0.82,
                    RenderingBias = RenderingBias.Quality
                }
            }
        });

        return grid;
    }

    private static void StartPulse(FrameworkElement element)
    {
        var animation = new DoubleAnimation
        {
            From = 1.0,
            To = 1.035,
            Duration = TimeSpan.FromMilliseconds(1300),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };

        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scaleTransform = element.RenderTransform as ScaleTransform ?? new ScaleTransform(1.0, 1.0);
        element.RenderTransform = scaleTransform;
        scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private static void StopPulse(FrameworkElement element)
    {
        if (element.RenderTransform is not ScaleTransform scaleTransform)
        {
            return;
        }

        scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        scaleTransform.ScaleX = 1.0;
        scaleTransform.ScaleY = 1.0;
    }

    private static void AnimateCanvasProperty(FrameworkElement element, DependencyProperty property, double from, double to)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromMilliseconds(520),
            EasingFunction = new SineEase
            {
                EasingMode = EasingMode.EaseInOut
            }
        };

        element.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void CommitChainLayoutCache(Dictionary<string, (double Left, double Top)> nextLayoutCache, int chainIndex)
    {
        _chainLayoutCache.Clear();
        foreach (var pair in nextLayoutCache)
        {
            _chainLayoutCache[pair.Key] = pair.Value;
        }

        _hasRenderedChainLayout = true;
        _lastRenderedChainIndex = chainIndex;
    }

    private FrameworkElement CreateBankBaseElement(double width, double height)
    {
        var texture = TryLoadBitmap("FIXED_NEW_BANK.png", "BANK.png", "BANK_NEW.png");
        if (texture is null)
        {
            return CreateFallbackBankBaseElement(width, height);
        }

        var grid = new Grid
        {
            Width = width,
            Height = height,
            IsHitTestVisible = false,
            ClipToBounds = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = 16,
                Color = Color.FromRgb(54, 69, 96),
                Opacity = 0.16,
                RenderingBias = RenderingBias.Quality,
                ShadowDepth = 0
            }
        };
        ApplySoftRendering(grid);

        var bankImage = new Image
        {
            Source = texture,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = false
        };
        ApplySoftRendering(bankImage);
        grid.Children.Add(bankImage);

        // Цифра банка — центр строго на оси верхнего эллипса (49.1% высоты текстуры)
        // VerticalAlignment=Top + Margin top = ellipseCenter - halfTextHeight
        // Viewbox занимает ~28% ширины платформы, высота подбирается для pill-shape (1:2)
        var ellipseCenterY = height * 0.491;
        var textH = height * 0.28;
        var textW = width * 0.28;
        grid.Children.Add(new Viewbox
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Width = textW,
            Height = textH,
            Margin = new Thickness(0, ellipseCenterY - textH / 2, 0, 0),
            Stretch = Stretch.Uniform,
            Child = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Impact"),
                FontSize = 40,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Text = "0",
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 4,
                    ShadowDepth = 0,
                    Opacity = 0.82,
                    RenderingBias = RenderingBias.Quality
                }
            }
        });

        // "БАНК" уже нарисован на текстуре FIXED_NEW_BANK.png

        return grid;
    }

    private BitmapImage? ResolveChainTexture(bool isActive, bool isBankBase)
    {
        if (isBankBase)
        {
            return TryLoadBitmap("FIXED_NEW_BANK.png", "BANK.png", "BANK_NEW.png");
        }

        return isActive
            ? TryLoadBitmap("FIXED_NEW_moneytree_red.png", "moneytree_red.png", "moneytree_red_new.png")
            : TryLoadBitmap("FIXED_NEW_moneytree_blue.png", "moneytree_blue.png", "moneytree_blue_new.png");
    }

    private FrameworkElement CreateFallbackChainChip(int amount, double width, double height, bool isActive, bool isPassed, bool isBankBase)
    {
        var fill = ResolveChainFill(isActive, isPassed, isBankBase);
        var border = ResolveChainBorder(isActive, isPassed, isBankBase);
        var text = _visualStyle == BroadcastVisualStyle.Premium
            ? $"{amount:N0}".Replace(",", " ")
            : amount >= 1000
                ? $"{amount / 1000}K"
                : amount.ToString();

        return new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(height / 2.0),
            Background = fill,
            BorderBrush = border,
            BorderThickness = new Thickness(2),
            Effect = new DropShadowEffect
            {
                BlurRadius = isActive ? 20 : 14,
                Color = Colors.Black,
                Opacity = isActive ? 0.26 : 0.16,
                RenderingBias = RenderingBias.Quality,
                ShadowDepth = 0
            },
            Child = new Grid
            {
                ClipToBounds = true,
                Children =
                {
                    new Viewbox
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Width = width * 0.54,
                        Height = height * 0.34,
                        Stretch = Stretch.Uniform,
                        Child = new TextBlock
                        {
                            FontFamily = new FontFamily("Arial Black"),
                            FontSize = 40,
                            FontWeight = FontWeights.Black,
                            Foreground = isBankBase
                                ? CreateBrush(Color.FromRgb(238, 243, 250))
                                : isActive
                                    ? Brushes.White
                                    : _visualStyle == BroadcastVisualStyle.Premium
                                        ? CreateBrush(Color.FromRgb(229, 236, 248))
                                        : CreateBrush(Color.FromRgb(255, 231, 135)),
                            Text = text
                        }
                    }
                }
            }
        };
    }

    private FrameworkElement CreateFallbackBankBaseElement(double width, double height)
    {
        var labelGap = 4.0;
        var labelFontSize = Math.Max(18.0, height * 0.18);
        var chipHeight = Math.Max(40.0, height - labelGap - labelFontSize);
        var panel = new Grid
        {
            Width = width,
            Height = chipHeight + labelGap + labelFontSize
        };

        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(chipHeight) });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(labelGap) });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(labelFontSize) });

        var chip = CreateFallbackChainChip(0, width, chipHeight, isActive: false, isPassed: false, isBankBase: true);
        panel.Children.Add(chip);

        var label = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontFamily = new FontFamily("Arial Black"),
            FontSize = labelFontSize,
            FontWeight = FontWeights.Black,
            Foreground = CreateBrush(Color.FromRgb(238, 243, 250)),
            Text = "БАНК"
        };
        Grid.SetRow(label, 2);
        panel.Children.Add(label);

        return panel;
    }

    private Brush ResolveChainFill(bool isActive, bool isPassed, bool isBankBase)
    {
        if (isBankBase)
        {
            return new LinearGradientBrush(
                Color.FromRgb(118, 137, 166),
                Color.FromRgb(72, 90, 118),
                90);
        }

        if (_visualStyle == BroadcastVisualStyle.Classic)
        {
            if (isActive)
            {
                return new LinearGradientBrush(
                    Color.FromRgb(120, 19, 19),
                    Color.FromRgb(199, 50, 42),
                    90);
            }

            return new LinearGradientBrush(
                isPassed ? Color.FromRgb(26, 49, 95) : Color.FromRgb(17, 29, 59),
                isPassed ? Color.FromRgb(49, 82, 148) : Color.FromRgb(31, 56, 103),
                90);
        }

        if (isActive)
        {
            return new LinearGradientBrush(
                Color.FromRgb(118, 15, 17),
                Color.FromRgb(224, 46, 49),
                90);
        }

        return new LinearGradientBrush(
            isPassed ? Color.FromRgb(24, 39, 68) : Color.FromRgb(18, 33, 67),
            isPassed ? Color.FromRgb(48, 70, 108) : Color.FromRgb(27, 87, 196),
            90);
    }

    private Brush ResolveChainBorder(bool isActive, bool isPassed, bool isBankBase)
    {
        if (isBankBase)
        {
            return CreateBrush(Color.FromRgb(173, 194, 215));
        }

        if (_visualStyle == BroadcastVisualStyle.Classic)
        {
            return isActive
                ? CreateBrush(Color.FromRgb(255, 190, 94))
                : isPassed
                    ? CreateBrush(Color.FromRgb(107, 149, 234))
                    : CreateBrush(Color.FromRgb(80, 112, 182));
        }

        return isActive
            ? CreateBrush(Color.FromRgb(255, 120, 120))
            : isPassed
                ? CreateBrush(Color.FromRgb(84, 107, 152))
                : CreateBrush(Color.FromRgb(61, 82, 116));
    }

    private static void ApplySoftRendering(FrameworkElement element)
    {
        element.SnapsToDevicePixels = false;
        element.UseLayoutRounding = false;
        RenderOptions.SetBitmapScalingMode(element, BitmapScalingMode.Fant);
        RenderOptions.SetEdgeMode(element, EdgeMode.Unspecified);
        TextOptions.SetTextFormattingMode(element, TextFormattingMode.Ideal);
        TextOptions.SetTextHintingMode(element, TextHintingMode.Animated);
    }

    private Brush CreateTimerPlateFill(bool isPremium)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0.5, 0.0),
            EndPoint = new Point(0.5, 1.0)
        };

        if (isPremium)
        {
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(153, 176, 201), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(109, 132, 160), 0.18));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(73, 94, 121), 0.52));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(118, 144, 176), 1.0));
        }
        else
        {
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(176, 184, 196), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(126, 135, 149), 0.22));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(81, 91, 105), 0.55));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(138, 148, 166), 1.0));
        }

        brush.Freeze();
        return brush;
    }

    private Brush CreateTextureBrush(ImageSource imageSource)
    {
        var brush = new ImageBrush(imageSource)
        {
            Stretch = Stretch.Fill,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center
        };
        brush.Freeze();
        return brush;
    }

    private BitmapImage? TryLoadBitmap(params string[] fileNames)
    {
        foreach (var root in EnumerateCandidateRoots())
        {
            foreach (var fileName in fileNames)
            {
                var assetPath = Path.Combine(root, "Assets", "Images", fileName);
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
                    bitmap.UriSource = new Uri(assetPath, UriKind.Absolute);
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

    private void ResetDisplay()
    {
        HideLogo();
        HideElimination();
        ClearVotingPayload();
        FinalDuelOverlay.Visibility = Visibility.Collapsed;
        StatusOverlay.Visibility = Visibility.Collapsed;
        UpdateRound(0);
        UpdateCurrentPlayer(null);
        UpdateBank(0, 0, 0);
        UpdateTimer("0:00", -1);
        UpdateQuestion(null, null);
        TxtPhase.Text = FormatStateLabel(GameState.Idle);
        RefreshBankOverlay();
    }

    private void BroadcastWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_hasRestoreBounds)
        {
            _restoreBounds = new Rect(Left, Top, Width, Height);
            _hasRestoreBounds = true;
        }

        RebuildChain(_engine.CurrentChainIndex);
    }

    private void BroadcastWindow_Closed(object? sender, EventArgs e)
    {
        _engine.BankChanged -= Engine_BankChanged;
        _engine.StateChanged -= Engine_StateChanged;
        _client.MessageReceived -= Client_MessageReceived;
        _client.Stop();
    }

    private void BroadcastWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RebuildChain(_engine.CurrentChainIndex);
    }

    private void BroadcastWindow_PreviewKeyDown(object sender, KeyEventArgs e)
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
            return;
        }

        if (e.Key == Key.F10)
        {
            if (_infoPanelVisible)
            {
                HideInfoPanel();
            }
            else
            {
                ShowInfoPanel();
            }

            e.Handled = true;
        }
    }

    private void BroadcastWindow_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleFullscreen();
            return;
        }

        if (_isFullscreen)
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

    private void BroadcastWindow_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        ToggleFullscreen();
        e.Handled = true;
    }

    private void Engine_BankChanged(object? sender, BankChangedEventArgs e)
    {
        UpdateRound(e.CurrentRound);
        UpdateBank(e.CurrentChainIndex, e.RoundBank, e.TotalBank);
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

    private void ToggleFullscreen() => SetFullscreen(!_isFullscreen);

    public void SetFullscreen(bool isFullscreen)
    {
        if (isFullscreen)
        {
            if (!_isFullscreen)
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
        var clamped = Math.Max(seconds, 0);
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
            GameState.Discussion => "Вердикт",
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

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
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
}
