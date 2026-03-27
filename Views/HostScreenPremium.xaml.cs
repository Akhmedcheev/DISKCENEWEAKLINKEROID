using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class HostScreenPremium : Window
{
    private const string DefaultQuestionText = "ОЖИДАНИЕ ВОПРОСА ДЛЯ ВЕДУЩЕГО...";
    private const string DefaultAnswerText = "—";

    private readonly ObservableCollection<BankStepModel> _bankSteps = [];
    private VotingBroadcastPayload? _votingPayload;
    private IReadOnlyList<int> _bankChainAscending = Constants.FallbackBankChain;
    private int _currentChainIndex;
    private int _currentRoundBank;
    private string _currentPlayer = "—";
    private string _currentState = nameof(Core.GameState.Idle);
    private Rect _restoreBounds;
    private bool _hasRestoreBounds;
    private bool _isFullscreen;

    public HostScreenPremium()
    {
        InitializeComponent();
        BankChainItemsControl.ItemsSource = _bankSteps;
        UpdateBankChain(Constants.FallbackBankChain);
        ApplyQuestionPayload(null, null);
        UpdateBankDisplay(0, 0);
        SetTimer(0);
        UpdateHeader();
        ResetAnswerResultBorder();

        RenderFinalDots(FinalistOneResults, Array.Empty<bool?>());
        RenderFinalDots(FinalistTwoResults, Array.Empty<bool?>());

        Loaded += HostScreenPremium_Loaded;
        PreviewKeyDown += HostScreenPremium_PreviewKeyDown;
        MouseRightButtonDown += HostScreenPremium_MouseRightButtonDown;
        MouseLeftButtonDown += HostScreenPremium_MouseLeftButtonDown;
    }

    public void HandleCommand(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => HandleCommand(message));
            return;
        }

        var parts = message.Split('|');
        if (parts.Length == 0)
        {
            return;
        }

        switch (parts[0])
        {
            case GameCommands.State:
            case GameCommands.SetState:
                if (parts.Length > 1)
                {
                    _currentState = parts[1];
                    TxtState.Text = FormatStateLabel(parts[1]).ToUpperInvariant();
                    UpdateHeader();
                    if (parts[1] is nameof(Core.GameState.Playing) or nameof(Core.GameState.FinalDuel))
                    {
                        HostMessageOverlay.Visibility = Visibility.Collapsed;
                    }

                    if (!IsVotingState(parts[1]))
                    {
                        ClearVotingPayload();
                    }

                    if (parts[1] != nameof(Core.GameState.Elimination))
                    {
                        EliminationOverlay.Visibility = Visibility.Collapsed;
                    }

                    if (parts[1] != nameof(Core.GameState.FinalDuel))
                    {
                        FinalDuelPanel.Visibility = Visibility.Collapsed;
                    }
                }
                break;

            case GameCommands.UpdateBank:
                if (parts.Length > 2 &&
                    int.TryParse(parts[1], out var chainIndex) &&
                    int.TryParse(parts[2], out var bankValue))
                {
                    UpdateBankDisplay(chainIndex, bankValue);
                }
                break;

            case GameCommands.BankChain:
                var parsedChain = ParseBankChain(parts.ElementAtOrDefault(1));
                if (parsedChain.Length > 0)
                {
                    UpdateBankChain(parsedChain);
                }
                break;

            case GameCommands.UpdateTimer:
                if (parts.Length > 1 && int.TryParse(parts[1], out var seconds))
                {
                    SetTimer(seconds);
                }
                break;

            case GameCommands.CurrentPlayer:
                _currentPlayer = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1] : "—";
                TxtCurrentPlayer.Text = _currentPlayer;
                UpdateHeader();
                break;

            case GameCommands.Question:
                ApplyQuestionPayload(parts.ElementAtOrDefault(1), parts.ElementAtOrDefault(2));
                break;

            case GameCommands.ClearQuestion:
                ApplyQuestionPayload(null, null);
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

                if (VotingBroadcastPayload.TryDeserialize(parts.ElementAtOrDefault(1), out var votingPayload) &&
                    votingPayload is not null)
                {
                    ApplyVotingPayload(votingPayload);
                }

                break;

            case GameCommands.HostMessage:
                if (parts.Length > 1 && parts[1].Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
                {
                    HostMessageOverlay.Visibility = Visibility.Collapsed;
                    break;
                }

                TxtHostMessage.Text = string.Join(" | ", parts.Skip(1));
                HostMessageOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.Eliminate:
                TxtElimination.Text = parts.ElementAtOrDefault(1) ?? "—";
                EliminationOverlay.Visibility = Visibility.Visible;
                if (_votingPayload is not null)
                {
                    _votingPayload.State = nameof(Core.GameState.Elimination);
                    _votingPayload.SelectedPlayer = TxtElimination.Text;
                    RefreshVotingOverlay();
                }

                break;

            case GameCommands.ClearElimination:
                EliminationOverlay.Visibility = Visibility.Collapsed;
                break;

            case GameCommands.DuelUpdate:
                HandleDuelUpdate(parts);
                break;

            case GameCommands.AnswerResult:
                if (parts.Length > 1)
                {
                    ShowAnswerResult(parts[1].Equals("CORRECT", StringComparison.OrdinalIgnoreCase));
                }
                break;

            case GameCommands.Winner:
                TxtHostMessage.Text = string.Join(" ", parts.Skip(1));
                HostMessageOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.Chromakey:
                if (parts.Length > 1)
                {
                    try
                    {
                        var color = (Color)ColorConverter.ConvertFromString(parts[1]);
                        var brush = new SolidColorBrush(color);
                        Background = brush;
                        RootSurface.Background = brush;
                    }
                    catch { }
                }
                break;

            case GameCommands.Panic:
                TxtHostMessage.Text = "АВАРИЙНАЯ ОСТАНОВКА";
                HostMessageOverlay.Visibility = Visibility.Visible;
                FinalDuelPanel.Visibility = Visibility.Collapsed;
                EliminationOverlay.Visibility = Visibility.Collapsed;
                break;

            case GameCommands.ResetGame:
                _currentPlayer = "—";
                _currentState = nameof(Core.GameState.Idle);
                TxtCurrentPlayer.Text = _currentPlayer;
                TxtState.Text = "ОЖИДАНИЕ";
                ApplyQuestionPayload(null, null);
                UpdateBankDisplay(0, 0);
                SetTimer(0);
                UpdateHeader();
                HostMessageOverlay.Visibility = Visibility.Collapsed;
                EliminationOverlay.Visibility = Visibility.Collapsed;
                FinalDuelPanel.Visibility = Visibility.Collapsed;
                ClearVotingPayload();
                ResetAnswerResultBorder();
                break;
        }
    }

    private void ApplyVotingPayload(VotingBroadcastPayload payload)
    {
        _votingPayload = payload;
        HostMessageOverlay.Visibility = Visibility.Collapsed;
        RefreshVotingOverlay();
    }

    private void ClearVotingPayload()
    {
        _votingPayload = null;
        VotingOverlay.Visibility = Visibility.Collapsed;
    }

    private void ApplyQuestionPayload(string? question, string? answer)
    {
        TxtQuestion.Text = string.IsNullOrWhiteSpace(question)
            ? DefaultQuestionText
            : question;

        ApplyAnswerText(answer);
        ResetAnswerResultBorder();
        UpdateHeader();
    }

    private void ApplyAnswerText(string? answer)
    {
        var raw = string.IsNullOrWhiteSpace(answer) ? string.Empty : answer.Trim();

        if (string.IsNullOrWhiteSpace(raw))
        {
            TxtAnswer.Text = DefaultAnswerText;
            TxtAnswerAlt.Text = "—";
            AltAnswerBorder.Visibility = Visibility.Collapsed;
            return;
        }

        var answerParts = raw
            .Split(" / ", 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        TxtAnswer.Text = answerParts.ElementAtOrDefault(0) ?? DefaultAnswerText;

        if (answerParts.Length > 1)
        {
            TxtAnswerAlt.Text = answerParts[1];
            AltAnswerBorder.Visibility = Visibility.Visible;
        }
        else
        {
            TxtAnswerAlt.Text = "—";
            AltAnswerBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateHeader()
    {
        var playingFor = BankChainProgress.GetNextTargetAmount(_bankChainAscending, _currentChainIndex);
        var playerSuffix = string.IsNullOrWhiteSpace(_currentPlayer) || _currentPlayer == "—"
            ? "---"
            : _currentPlayer.ToUpperInvariant();

        TxtHostQuestionInfo.Text = _currentState switch
        {
            nameof(Core.GameState.Voting) => "ГОЛОСОВАНИЕ",
            nameof(Core.GameState.Reveal) => "ВСКРЫТИЕ ГОЛОСОВ",
            nameof(Core.GameState.Discussion) => "ВЕРДИКТ",
            nameof(Core.GameState.Elimination) => "ИГРОК ПОКИДАЕТ ИГРУ",
            nameof(Core.GameState.FinalDuel) => "ФИНАЛЬНАЯ ДУЭЛЬ",
            _ => $"{FormatAmount(playingFor)} ВОПРОС : {playerSuffix}"
        };
    }

    private void ShowAnswerResult(bool isCorrect)
    {
        AnswerBorder.BorderThickness = new Thickness(5);
        AnswerBorder.BorderBrush = isCorrect
            ? new SolidColorBrush(Color.FromRgb(46, 181, 97))
            : new SolidColorBrush(Color.FromRgb(255, 82, 82));
    }

    private void ResetAnswerResultBorder()
    {
        AnswerBorder.BorderThickness = new Thickness(2);
        AnswerBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(94, 115, 140));
    }

    private void RefreshVotingOverlay()
    {
        if (_votingPayload is null || !IsVotingState(_votingPayload.State))
        {
            VotingOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var accentColor = ResolveVotingAccent(_votingPayload);
        var accentBrush = new SolidColorBrush(accentColor);
        var mutedAccentBrush = new SolidColorBrush(Color.FromArgb(96, accentColor.R, accentColor.G, accentColor.B));

        VotingOverlay.Visibility = Visibility.Visible;
        VotingCardBorder.BorderBrush = accentBrush;
        VotingStageBadge.BorderBrush = accentBrush;
        VotingStageBadge.Background = mutedAccentBrush;
        TxtVotingStageBadge.Text = _votingPayload.State == nameof(Core.GameState.Elimination)
            ? "РЕШЕНИЕ"
            : $"ШАГ {Math.Clamp(_votingPayload.Stage, 1, 5)}/5";
        TxtVotingTitle.Text = ResolveVotingTitle(_votingPayload);
        TxtVotingSubtitle.Text = ResolveVotingSubtitle(_votingPayload);
        TxtVotingStrongest.Text = string.IsNullOrWhiteSpace(_votingPayload.StrongestLink)
            ? "—"
            : _votingPayload.StrongestLink;
        TxtVotingPrediction.Text = string.IsNullOrWhiteSpace(_votingPayload.Prediction)
            ? "—"
            : _votingPayload.Prediction;
        TxtVotingTally.Text = string.IsNullOrWhiteSpace(_votingPayload.TallyText)
            ? "После принятия голосов здесь появится вердикт."
            : _votingPayload.TallyText;
        TxtVotingResults.Text = string.IsNullOrWhiteSpace(_votingPayload.ResultsText)
            ? "Итоги появятся после принятия голосов."
            : _votingPayload.ResultsText;
        TxtVotingTimer.Text = $"{Math.Max(_votingPayload.SecondsRemaining, 0) / 60}:{Math.Max(_votingPayload.SecondsRemaining, 0) % 60:00}";
        TxtVotingTimer.Foreground = Math.Max(_votingPayload.SecondsRemaining, 0) switch
        {
            <= 10 => new SolidColorBrush(Color.FromRgb(229, 72, 72)),
            <= 20 => new SolidColorBrush(Color.FromRgb(213, 178, 61)),
            _ => accentBrush
        };
        VotingTieBorder.Visibility = string.IsNullOrWhiteSpace(_votingPayload.TieMessage)
            ? Visibility.Collapsed
            : Visibility.Visible;
        TxtVotingTie.Text = _votingPayload.TieMessage;

        if (_votingPayload.State == nameof(Core.GameState.Elimination) &&
            !string.IsNullOrWhiteSpace(_votingPayload.SelectedPlayer))
        {
            TxtElimination.Text = _votingPayload.SelectedPlayer;
            EliminationOverlay.Visibility = Visibility.Visible;
        }
    }

    private void HandleDuelUpdate(IReadOnlyList<string> parts)
    {
        FinalDuelPanel.Visibility = Visibility.Visible;
        TxtFinalist1.Text = parts.ElementAtOrDefault(1) ?? "Финалист 1";
        TxtFinalist2.Text = parts.ElementAtOrDefault(2) ?? "Финалист 2";

        var scoreOne = ParseScore(parts.ElementAtOrDefault(3));
        var scoreTwo = ParseScore(parts.ElementAtOrDefault(4));

        RenderFinalDots(FinalistOneResults, scoreOne);
        RenderFinalDots(FinalistTwoResults, scoreTwo);
    }

    private static IReadOnlyList<bool?> ParseScore(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return Array.Empty<bool?>();
        }

        return serialized
            .Split(',', StringSplitOptions.TrimEntries)
            .Select(item => item switch
            {
                "1" => true,
                "0" => false,
                _ => (bool?)null
            })
            .ToArray();
    }

    private void RenderFinalDots(ItemsControl itemsControl, IReadOnlyList<bool?> values)
    {
        itemsControl.Items.Clear();
        var padded = values.Concat(Enumerable.Repeat<bool?>(null, Math.Max(0, 5 - values.Count))).Take(Math.Max(5, values.Count));

        foreach (var value in padded)
        {
            itemsControl.Items.Add(new Border
            {
                Width = 20,
                Height = 20,
                Margin = new Thickness(0, 0, 8, 0),
                CornerRadius = new CornerRadius(10),
                Background = value switch
                {
                    true => new SolidColorBrush(Color.FromRgb(31, 140, 77)),
                    false => new SolidColorBrush(Color.FromRgb(229, 72, 72)),
                    _ => new SolidColorBrush(Color.FromRgb(67, 76, 99))
                }
            });
        }
    }

    private void UpdateBankDisplay(int chainIndex, int bankValue)
    {
        _currentChainIndex = Math.Max(chainIndex, 0);
        _currentRoundBank = Math.Max(bankValue, 0);

        var bankNow = BankChainProgress.GetLastReachedAmount(_bankChainAscending, _currentChainIndex);
        var nextTarget = BankChainProgress.GetNextTargetAmount(_bankChainAscending, _currentChainIndex);

        TxtPreviousBanked.Text = bankNow > 0 ? FormatAmount(bankNow) : "—";
        TxtNextSum.Text = FormatAmount(nextTarget);
        TxtBank.Text = FormatAmount(_currentRoundBank);
        TxtChainCurrentValue.Text = FormatAmount(bankNow);
        TxtChainBankValue.Text = FormatAmount(_currentRoundBank);
        UpdateHeader();

        var activeIndex = BankChainProgress.GetActiveStepIndex(_bankSteps.Count, chainIndex);

        for (var index = 0; index < _bankSteps.Count; index++)
        {
            var model = _bankSteps[index];
            model.IsPassed = index > activeIndex && chainIndex > 0;
            model.IsActive = index == activeIndex;
        }
    }

    public void UpdateBankChain(IReadOnlyList<int> ascendingChain)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateBankChain(ascendingChain));
            return;
        }

        _bankChainAscending = ascendingChain.Count == 0 ? Constants.FallbackBankChain : ascendingChain.ToArray();
        _bankSteps.Clear();
        foreach (var amount in _bankChainAscending.Reverse())
        {
            _bankSteps.Add(new BankStepModel { Amount = amount });
        }

        UpdateBankDisplay(_currentChainIndex, _currentRoundBank);
    }

    private void SetTimer(int seconds)
    {
        var clamped = Math.Max(seconds, 0);
        TxtTimer.Text = $"{clamped / 60}:{clamped % 60:00}";
        TxtTimer.Foreground = clamped <= 10
            ? new SolidColorBrush(Color.FromRgb(229, 72, 72))
            : new SolidColorBrush(Color.FromRgb(238, 236, 230));
    }

    private static string FormatAmount(int amount) => $"{Math.Max(amount, 0):N0}".Replace(",", " ");

    private static bool IsVotingState(string rawState) =>
        rawState is nameof(Core.GameState.Voting) or
            nameof(Core.GameState.Reveal) or
            nameof(Core.GameState.Discussion) or
            nameof(Core.GameState.Elimination);

    private static string ResolveVotingTitle(VotingBroadcastPayload payload) =>
        payload.State switch
        {
            nameof(Core.GameState.Reveal) => "ВСКРЫТИЕ ТАБЛИЧЕК",
            nameof(Core.GameState.Discussion) => "ВЕРДИКТ",
            nameof(Core.GameState.Elimination) => "ИГРОК ПОКИДАЕТ ИГРУ",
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
            nameof(Core.GameState.Elimination) => "Студия утвердила финальное решение по выбыванию.",
            nameof(Core.GameState.Discussion) => "Сильное звено озвучивает вердикт.",
            nameof(Core.GameState.Reveal) => "Таблички раскрыты, результаты объявлены.",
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
            return Color.FromRgb(189, 138, 53);
        }

        return payload.State switch
        {
            nameof(Core.GameState.Elimination) => Color.FromRgb(194, 70, 74),
            nameof(Core.GameState.Discussion) => Color.FromRgb(194, 70, 74),
            nameof(Core.GameState.Reveal) => Color.FromRgb(189, 138, 53),
            _ when payload.Stage >= 2 => Color.FromRgb(62, 156, 161),
            _ => Color.FromRgb(79, 116, 176)
        };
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

    private static string FormatStateLabel(string rawState) =>
        rawState switch
        {
            nameof(Core.GameState.Idle) => "Ожидание",
            nameof(Core.GameState.IntroOpening) => "Открытие шоу",
            nameof(Core.GameState.IntroNarrative) => "Intro 1",
            nameof(Core.GameState.PlayerIntro) => "Intro 2",
            nameof(Core.GameState.RulesExplanation) => "Правила",
            nameof(Core.GameState.RoundReady) => "Готовность",
            nameof(Core.GameState.Playing) => "Идёт раунд",
            nameof(Core.GameState.RoundSummary) => "Итоги раунда",
            nameof(Core.GameState.Voting) => "Голосование",
            nameof(Core.GameState.Reveal) => "Вскрытие",
            nameof(Core.GameState.Discussion) => "Вердикт",
            nameof(Core.GameState.Elimination) => "Выбывание",
            nameof(Core.GameState.FinalDuel) => "Финальная дуэль",
            _ => rawState
        };

    private void HostScreenPremium_Loaded(object sender, RoutedEventArgs e)
    {
        if (_hasRestoreBounds)
        {
            return;
        }

        _restoreBounds = new Rect(
            Left,
            Top,
            Math.Max(Width, MinWidth),
            Math.Max(Height, MinHeight));
        _hasRestoreBounds = true;
    }

    private void HostScreenPremium_PreviewKeyDown(object sender, KeyEventArgs e)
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

    private void HostScreenPremium_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        ToggleFullscreen();
        e.Handled = true;
    }

    private void HostScreenPremium_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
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

    private void ToggleFullscreen() => SetFullscreen(!_isFullscreen);

    private void SetFullscreen(bool isFullscreen)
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
}
