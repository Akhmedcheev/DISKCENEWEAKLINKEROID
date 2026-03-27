using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class HostMirrorView : UserControl
{
    private const string DefaultQuestionText = "ОЖИДАНИЕ ВОПРОСА ДЛЯ ВЕДУЩЕГО...";
    private const string DefaultAnswerText = "—";
    private readonly ObservableCollection<BankStepModel> _bankSteps = [];
    private IReadOnlyList<int> _bankChainAscending = Constants.FallbackBankChain;

    public HostMirrorView()
    {
        InitializeComponent();
        BankChainItemsControl.ItemsSource = _bankSteps;
        UpdateBankChain(Constants.FallbackBankChain, 0);
        ApplyQuestionPayload(null, null);
        RenderFinalDots(FinalistOneResults, Array.Empty<bool?>());
        RenderFinalDots(FinalistTwoResults, Array.Empty<bool?>());
    }

    public void UpdateSnapshot(SidePanelSnapshot snapshot)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => UpdateSnapshot(snapshot));
            return;
        }

        var currentPlayer = snapshot.CurrentState == GameState.FinalDuel
            ? snapshot.FinalDuelCurrentPlayer ?? snapshot.CurrentPlayer
            : snapshot.CurrentPlayer;
        var displayPlayer = string.IsNullOrWhiteSpace(currentPlayer) ? "—" : currentPlayer!;
        var headerPlayer = string.IsNullOrWhiteSpace(currentPlayer) ? "---" : currentPlayer!.ToUpperInvariant();
        var playingFor = BankChainProgress.GetNextTargetAmount(_bankChainAscending, snapshot.CurrentChainIndex);

        UpdateBankChain(snapshot.BankChain, snapshot.CurrentChainIndex);
        TxtState.Text = FormatStateLabel(snapshot.CurrentState).ToUpperInvariant();
        TxtCurrentPlayer.Text = displayPlayer;
        TxtQuestion.Text = string.IsNullOrWhiteSpace(snapshot.QuestionText) ? DefaultQuestionText : snapshot.QuestionText;
        ApplyQuestionPayload(snapshot.QuestionText, snapshot.AnswerText);
        TxtTimer.Text = snapshot.CurrentState == GameState.FinalDuel ? "ДУЭЛЬ" : snapshot.TimerText;
        TxtBank.Text = FormatAmount(snapshot.RoundBank);
        TxtChainBankValue.Text = FormatAmount(snapshot.RoundBank);
        TxtPreviousBanked.Text = snapshot.CurrentChainIndex > 0
            ? FormatAmount(BankChainProgress.GetLastReachedAmount(_bankChainAscending, snapshot.CurrentChainIndex))
            : "—";
        TxtNextSum.Text = FormatAmount(playingFor);
        TxtHostQuestionInfo.Text = snapshot.CurrentState switch
        {
            GameState.Voting => "ГОЛОСОВАНИЕ",
            GameState.Reveal => "ВСКРЫТИЕ ГОЛОСОВ",
            GameState.Discussion => "ВЕРДИКТ",
            GameState.Elimination => "ИГРОК ПОКИДАЕТ ИГРУ",
            GameState.FinalDuel => "ФИНАЛЬНАЯ ДУЭЛЬ",
            _ => $"{FormatAmount(playingFor)} ВОПРОС : {headerPlayer}"
        };

        RefreshFinalDuel(snapshot);
        RefreshVoting(snapshot.VotingPayload);
        RefreshHostMessage(snapshot);
        RefreshElimination(snapshot);
    }

    private void UpdateBankChain(IReadOnlyList<int> ascendingChain, int currentChainIndex)
    {
        var nextChain = ascendingChain.Count == 0 ? Constants.FallbackBankChain : ascendingChain;
        if (!_bankChainAscending.SequenceEqual(nextChain))
        {
            _bankChainAscending = nextChain.ToArray();
            _bankSteps.Clear();

            foreach (var amount in _bankChainAscending.Reverse())
            {
                _bankSteps.Add(new BankStepModel { Amount = amount });
            }
        }

        var activeIndex = BankChainProgress.GetActiveStepIndex(_bankSteps.Count, currentChainIndex);
        for (var index = 0; index < _bankSteps.Count; index++)
        {
            var model = _bankSteps[index];
            model.IsPassed = index > activeIndex && currentChainIndex > 0;
            model.IsActive = index == activeIndex;
        }

        TxtChainCurrentValue.Text = FormatAmount(BankChainProgress.GetLastReachedAmount(_bankChainAscending, currentChainIndex));
    }

    private void ApplyQuestionPayload(string? question, string? answer)
    {
        TxtQuestion.Text = string.IsNullOrWhiteSpace(question) ? DefaultQuestionText : question;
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

    private void RefreshFinalDuel(SidePanelSnapshot snapshot)
    {
        var visible = snapshot.CurrentState == GameState.FinalDuel && snapshot.Finalists.Count == 2;
        FinalDuelPanel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

        if (!visible)
        {
            return;
        }

        TxtFinalist1.Text = snapshot.Finalists[0];
        TxtFinalist2.Text = snapshot.Finalists[1];
        RenderFinalDots(FinalistOneResults, BuildScoreDots(snapshot.FinalistOneScore, snapshot.FinalistOneAnswered));
        RenderFinalDots(FinalistTwoResults, BuildScoreDots(snapshot.FinalistTwoScore, snapshot.FinalistTwoAnswered));
    }

    private void RefreshVoting(VotingBroadcastPayload? payload)
    {
        if (payload is null || !IsVotingState(payload.State))
        {
            VotingOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        var accentColor = ResolveVotingAccent(payload);
        var accentBrush = new SolidColorBrush(accentColor);
        var mutedAccentBrush = new SolidColorBrush(Color.FromArgb(96, accentColor.R, accentColor.G, accentColor.B));

        VotingOverlay.Visibility = Visibility.Visible;
        VotingCardBorder.BorderBrush = accentBrush;
        VotingStageBadge.BorderBrush = accentBrush;
        VotingStageBadge.Background = mutedAccentBrush;
        TxtVotingStageBadge.Text = payload.State == nameof(GameState.Elimination) ? "РЕШЕНИЕ" : $"ШАГ {Math.Clamp(payload.Stage, 1, 5)}/5";
        TxtVotingTitle.Text = ResolveVotingTitle(payload);
        TxtVotingSubtitle.Text = ResolveVotingSubtitle(payload);
        TxtVotingStrongest.Text = string.IsNullOrWhiteSpace(payload.StrongestLink) ? "—" : payload.StrongestLink;
        TxtVotingPrediction.Text = string.IsNullOrWhiteSpace(payload.Prediction) ? "—" : payload.Prediction;
        TxtVotingTally.Text = string.IsNullOrWhiteSpace(payload.TallyText) ? "После принятия голосов здесь появится вердикт." : payload.TallyText;
        TxtVotingResults.Text = string.IsNullOrWhiteSpace(payload.ResultsText) ? "Итоги появятся после принятия голосов." : payload.ResultsText;
        TxtVotingTimer.Text = $"{Math.Max(payload.SecondsRemaining, 0) / 60}:{Math.Max(payload.SecondsRemaining, 0) % 60:00}";
        TxtVotingTimer.Foreground = Math.Max(payload.SecondsRemaining, 0) <= 10
            ? new SolidColorBrush(Color.FromRgb(229, 72, 72))
            : Math.Max(payload.SecondsRemaining, 0) <= 20
                ? new SolidColorBrush(Color.FromRgb(213, 178, 61))
                : accentBrush;
        VotingTieBorder.Visibility = string.IsNullOrWhiteSpace(payload.TieMessage) ? Visibility.Collapsed : Visibility.Visible;
        TxtVotingTie.Text = payload.TieMessage;
    }

    private void RefreshHostMessage(SidePanelSnapshot snapshot)
    {
        var showMessage = snapshot.CurrentState is GameState.IntroOpening or GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation;
        if (!showMessage)
        {
            HostMessageOverlay.Visibility = Visibility.Collapsed;
            return;
        }

        TxtHostMessage.Text = snapshot.CurrentState switch
        {
            GameState.IntroOpening => "ЛОГОТИП ИГРЫ",
            GameState.IntroNarrative => "ДОБРО ПОЖАЛОВАТЬ В ИГРУ!",
            GameState.PlayerIntro => "ПРЕДСТАВЛЕНИЕ УЧАСТНИКОВ",
            GameState.RulesExplanation => "ПРАВИЛА: СТРОЙТЕ ЦЕПОЧКУ И ГОВОРИТЕ БАНК.",
            _ => string.Empty
        };
        HostMessageOverlay.Visibility = Visibility.Visible;
    }

    private void RefreshElimination(SidePanelSnapshot snapshot)
    {
        var eliminated = snapshot.VotingPayload?.SelectedPlayer;
        var visible = snapshot.CurrentState == GameState.Elimination && !string.IsNullOrWhiteSpace(eliminated);
        EliminationOverlay.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        TxtElimination.Text = visible ? eliminated! : "—";
    }

    private static IReadOnlyList<bool?> BuildScoreDots(int score, int answered)
    {
        var result = new List<bool?>();
        for (var index = 0; index < answered; index++)
        {
            result.Add(index < score);
        }

        while (result.Count < 5)
        {
            result.Add(null);
        }

        return result;
    }

    private void RenderFinalDots(ItemsControl itemsControl, IReadOnlyList<bool?> values)
    {
        itemsControl.Items.Clear();
        foreach (var value in values.Take(5))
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

    private static bool IsVotingState(string rawState) =>
        rawState is nameof(GameState.Voting) or nameof(GameState.Reveal) or nameof(GameState.Discussion) or nameof(GameState.Elimination);

    private static string ResolveVotingTitle(VotingBroadcastPayload payload) =>
        payload.State switch
        {
            nameof(GameState.Reveal) => "ВСКРЫТИЕ ТАБЛИЧЕК",
            nameof(GameState.Discussion) => "ВЕРДИКТ",
            nameof(GameState.Elimination) => "ИГРОК ПОКИДАЕТ ИГРУ",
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
            nameof(GameState.Elimination) => "Студия утвердила финальное решение по выбыванию.",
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
            return Color.FromRgb(189, 138, 53);
        }

        return payload.State switch
        {
            nameof(GameState.Elimination) => Color.FromRgb(194, 70, 74),
            nameof(GameState.Discussion) => Color.FromRgb(194, 70, 74),
            nameof(GameState.Reveal) => Color.FromRgb(189, 138, 53),
            _ when payload.Stage >= 2 => Color.FromRgb(62, 156, 161),
            _ => Color.FromRgb(79, 116, 176)
        };
    }

    private static string FormatStateLabel(GameState state) =>
        state switch
        {
            GameState.Idle => "Ожидание",
            GameState.IntroOpening => "Открытие шоу",
            GameState.IntroNarrative => "Intro 1",
            GameState.PlayerIntro => "Intro 2",
            GameState.RulesExplanation => "Правила",
            GameState.RoundReady => "Готовность",
            GameState.Playing => "Идёт раунд",
            GameState.RoundSummary => "Итоги раунда",
            GameState.Voting => "Голосование",
            GameState.Reveal => "Вскрытие",
            GameState.Discussion => "Вердикт",
            GameState.Elimination => "Выбывание",
            GameState.FinalDuel => "Финальная дуэль",
            _ => state.ToString()
        };

    private static string FormatAmount(int amount) => $"{Math.Max(amount, 0):N0}".Replace(",", " ");
}
