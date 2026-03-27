using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void RefreshPlayOverlays()
    {
        RefreshFinalDuelPanel();
        RefreshTransitionOverlay();
    }

    private void RefreshTransitionOverlay()
    {
        var showFinalWinnerSummary = _currentView == "Play" && _isFinalWinnerSummaryActive;
        var showRoundSummary = _currentView == "Play" && _engine.CurrentState == GameState.RoundSummary;
        var showUpcomingRoundPrep = _currentView == "Play" &&
                                    _sessionStarted &&
                                    _engine.CurrentState == GameState.Idle &&
                                    !_awaitingFinalTransition &&
                                    !_isFinalPreparationActive &&
                                    !_isUpcomingRoundPrepOverlayDismissed;
        var showPrefinalTransition = _currentView == "Play" && _awaitingFinalTransition;
        var showFinalPreparation = _currentView == "Play" && _isFinalPreparationActive;
        var shouldShow = showFinalWinnerSummary || showRoundSummary || showUpcomingRoundPrep || showPrefinalTransition || showFinalPreparation;

        TransitionOverlay.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        TransitionOverlay.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
            showFinalWinnerSummary ? "#F6121824" : "#F20E131B"));
        BtnTransitionAction.Visibility = showFinalWinnerSummary || showRoundSummary || showUpcomingRoundPrep ? Visibility.Visible : Visibility.Collapsed;
        BtnToFinal.Visibility = showPrefinalTransition ? Visibility.Visible : Visibility.Collapsed;
        BtnSessionReportTable.Visibility = showFinalWinnerSummary ? Visibility.Visible : Visibility.Collapsed;
        BtnSessionReportHtml.Visibility = showFinalWinnerSummary ? Visibility.Visible : Visibility.Collapsed;
        HeadToHeadPanel.Visibility = showFinalPreparation ? Visibility.Visible : Visibility.Collapsed;
        WinnerSummaryBackdrop.Visibility = showFinalWinnerSummary ? Visibility.Visible : Visibility.Collapsed;
        WinnerSummaryPanel.Visibility = showFinalWinnerSummary ? Visibility.Visible : Visibility.Collapsed;
        if (!shouldShow)
        {
            return;
        }

        if (showFinalWinnerSummary)
        {
            var finalDuelPlayers = _engine.Finalists.ToArray();
            var winnerName = _completedSessionWinnerName ?? "—";
            var runnerUp = finalDuelPlayers.FirstOrDefault(name =>
                !name.Equals(winnerName, StringComparison.OrdinalIgnoreCase)) ?? "—";
            var winnerScore = CountCorrectAnswers(winnerName);
            var runnerUpScore = CountCorrectAnswers(runnerUp);

            TxtTransitionBadge.Text = "СЕССИЯ ЗАВЕРШЕНА";
            TxtTransitionRound.Text = winnerName;
            TxtTransitionMetricOneLabel.Text = "ВЫИГРЫШ";
            TxtTransitionMetricOneValue.Text = FormatCurrency(_completedSessionWinnings);
            TxtTransitionMetricTwoLabel.Text = "ФИНАЛЬНЫЙ СЧЁТ";
            TxtTransitionMetricTwoValue.Text = $"{winnerScore} : {runnerUpScore}";
            TxtTransitionMetricThreeLabel.Text = "ФИНАЛИСТ 2";
            TxtTransitionMetricThreeValue.Text = runnerUp;
            TxtTransitionHint.Text = "Финальная дуэль завершена. Сохраните HTML-рапорт или таблицу по игре, затем переходите к набору новой команды.";
            TxtWinnerSummaryWinner.Text = winnerName;
            TxtWinnerSummaryRunnerUp.Text = runnerUp;
            TxtWinnerSummaryScore.Text = $"{winnerScore} : {runnerUpScore}";
            TxtWinnerSummaryWinnings.Text = FormatCurrency(_completedSessionWinnings);
            BtnTransitionAction.Content = "К НОВОЙ КОМАНДЕ";
            return;
        }

        if (showRoundSummary)
        {
            TxtTransitionBadge.Text = "ИТОГИ РАУНДА";
            TxtTransitionRound.Text = $"РАУНД {_engine.CurrentRound}";
            TxtTransitionMetricOneLabel.Text = "СОХРАНЕНО";
            TxtTransitionMetricOneValue.Text = FormatCurrency(_engine.SavedRoundBank);
            TxtTransitionMetricTwoLabel.Text = "СГОРЕЛО";
            TxtTransitionMetricTwoValue.Text = FormatCurrency(_engine.RoundBurned);
            TxtTransitionMetricThreeLabel.Text = "ОБЩИЙ БАНК";
            TxtTransitionMetricThreeValue.Text = FormatCurrency(_engine.TotalBank);
            TxtTransitionHint.Text = "Проверьте итоги раунда и переходите к голосованию, когда студия готова.";
            BtnTransitionAction.Content = "▶ К ГОЛОСОВАНИЮ";
            return;
        }

        if (showUpcomingRoundPrep)
        {
            var nextRound = Math.Max(1, _engine.CurrentRound + 1);
            var startingPlayer = _engine.ActivePlayers.Count >= 2
                ? _engine.GetStartingPlayerForRound(nextRound)
                : "—";
            var strongestLink = string.IsNullOrWhiteSpace(_engine.LastStrongestLinkName)
                ? "—"
                : _engine.LastStrongestLinkName;

            TxtTransitionBadge.Text = "ПОДГОТОВКА К РАУНДУ";
            TxtTransitionRound.Text = $"РАУНД {nextRound}";
            TxtTransitionMetricOneLabel.Text = "НАЧИНАЕТ";
            TxtTransitionMetricOneValue.Text = startingPlayer;
            TxtTransitionMetricTwoLabel.Text = "В ИГРЕ";
            TxtTransitionMetricTwoValue.Text = $"{_engine.ActivePlayers.Count} игроков";
            TxtTransitionMetricThreeLabel.Text = "ОБЩИЙ БАНК";
            TxtTransitionMetricThreeValue.Text = FormatCurrency(_engine.TotalBank);
            TxtTransitionHint.Text = strongestLink == "—"
                ? "Перед началом следующего раунда ведущая озвучивает текущую ситуацию в игре. Перейдите в игровую зону, а когда студия будет готова, отдельно нажмите Ready."
                : $"Сильное звено прошлого раунда: {strongestLink}. Следующий раунд начинает {startingPlayer}. Перейдите в игровую зону, а затем, когда студия будет готова, нажмите Ready.";
            BtnTransitionAction.Content = "▶ К РАУНДУ";
            return;
        }

        if (showPrefinalTransition)
        {
            TxtTransitionBadge.Text = "ПРЕФИНАЛ ЗАВЕРШЁН";
            TxtTransitionRound.Text = $"РАУНД {PrefinalRoundNumber}";
            TxtTransitionMetricOneLabel.Text = "ЗАРАБОТАНО";
            TxtTransitionMetricOneValue.Text = FormatCurrency(_engine.SavedRoundBank);
            TxtTransitionMetricTwoLabel.Text = "ПОСЛЕ УДВОЕНИЯ";
            TxtTransitionMetricTwoValue.Text = FormatCurrency(ResolvePrefinalAppliedBankAmount());
            TxtTransitionMetricThreeLabel.Text = "ОБЩИЙ БАНК";
            TxtTransitionMetricThreeValue.Text = FormatCurrency(_engine.TotalBank);
            TxtTransitionHint.Text = "Голосование больше не нужно. Переведите игру к финальной дуэли и дайте сильному звену выбрать первого отвечающего.";
            return;
        }

        var finalists = GetFinalTransitionPlayers().ToArray();
        if (finalists.Length == 2)
        {
            TxtHeadToHeadPlayer1.Text = finalists[0];
            TxtHeadToHeadPlayer2.Text = finalists[1];
        }
        else
        {
            TxtHeadToHeadPlayer1.Text = "ФИНАЛИСТ 1";
            TxtHeadToHeadPlayer2.Text = "ФИНАЛИСТ 2";
        }

        TxtTransitionBadge.Text = "ПОДГОТОВКА К ФИНАЛУ";
        TxtTransitionRound.Text = "ФИНАЛЬНАЯ ДУЭЛЬ";
        TxtTransitionMetricOneLabel.Text = "СИЛЬНОЕ ЗВЕНО";
        TxtTransitionMetricOneValue.Text = ResolveStrongestLinkForFinalSelection() ?? "—";
        TxtTransitionMetricTwoLabel.Text = "ОБЩИЙ БАНК";
        TxtTransitionMetricTwoValue.Text = FormatCurrency(_engine.TotalBank);
        TxtTransitionMetricThreeLabel.Text = "ПЕРВЫЙ ОТВЕТ";
        TxtTransitionMetricThreeValue.Text = _selectedFinalStarter ?? "ожидание выбора";
        TxtTransitionHint.Text = "Сильное звено 7-го раунда определяет, кто начнёт финальную дуэль. Зафиксируйте решение студии и нажмите «ПРИМЕНИТЬ».";
        TxtFinalStarterHint.Text = string.IsNullOrWhiteSpace(ResolveStrongestLinkForFinalSelection())
            ? "Выберите участника, который первым ответит на вопросы."
            : $"{ResolveStrongestLinkForFinalSelection()} принимает решение, кто будет отвечать первым.";

        RebuildFinalStarterPicker();

        var canApply = finalists.Length == 2 && !string.IsNullOrWhiteSpace(_selectedFinalStarter);
        BtnApplyDuel.IsEnabled = canApply;
        BtnApplyDuel.IsHitTestVisible = canApply;
        BtnApplyDuel.Opacity = canApply ? 1 : 0.82;
    }

    private int CountCorrectAnswers(string? playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            return 0;
        }

        return _engine.GetFinalDuelResults(playerName).Count(result => result == true);
    }

    private void RebuildFinalStarterPicker()
    {
        if (FinalStarterPickerHost is null)
        {
            return;
        }

        var finalists = GetFinalTransitionPlayers()
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (finalists.Length != 2)
        {
            FinalStarterPickerHost.Content = null;
            return;
        }

        FinalStarterPickerHost.Content = CreateCustomPickerHost(
            width: 238,
            placeholder: "выбрать игрока",
            finalists,
            _selectedFinalStarter,
            _isFinalPreparationActive,
            target =>
            {
                _selectedFinalStarter = target;
                RefreshPlayState();
                RefreshChrome();
            });
    }

    private void RefreshFinalDuelPanel()
    {
        var finalists = _engine.Finalists.ToArray();
        var shouldShow = _engine.CurrentState == GameState.FinalDuel && finalists.Length == 2;

        PlayFinalDuelPanel.Visibility = shouldShow ? Visibility.Visible : Visibility.Collapsed;
        if (!shouldShow)
        {
            return;
        }

        var scoreOne = _engine.GetFinalDuelResults(finalists[0]);
        var scoreTwo = _engine.GetFinalDuelResults(finalists[1]);
        var (groupOne, groupTwo, groupIndex) = AudienceScreenFinalDuelHelper.SelectVisibleGroup(scoreOne, scoreTwo);

        TxtPlayFinalist1.Text = finalists[0];
        TxtPlayFinalist2.Text = finalists[1];
        TxtPlayFinalScore1.Text = scoreOne.Count(result => result == true).ToString();
        TxtPlayFinalScore2.Text = scoreTwo.Count(result => result == true).ToString();
        TxtPlayFinalAnswered1.Text = $"{scoreOne.Count(result => result.HasValue)} ответов";
        TxtPlayFinalAnswered2.Text = $"{scoreTwo.Count(result => result.HasValue)} ответов";
        TxtPlayDuelCenterStatus.Text = $"Ход: {_engine.FinalDuelCurrentPlayer ?? "—"}";
        TxtPlayDuelCenterStatus.Foreground = _engine.IsSuddenDeath
            ? new SolidColorBrush(Color.FromRgb(229, 72, 72))
            : (Brush)FindResource("AccentBlueBrush");
        TxtPlayDuelSeries.Text = _engine.IsSuddenDeath
            ? $"SUDDEN DEATH • пара {groupIndex + 1}"
            : $"Серия {groupIndex + 1}";
        TxtPlayDuelSeries.Foreground = _engine.IsSuddenDeath
            ? new SolidColorBrush(Color.FromRgb(255, 135, 145))
            : (Brush)FindResource("SecondaryTextBrush");
        PlaySuddenDeathBadge.Visibility = _engine.IsSuddenDeath ? Visibility.Visible : Visibility.Collapsed;

        UpdateFinalDuelCardChrome(
            PlayFinalistOneBorder,
            finalists[0].Equals(_engine.FinalDuelCurrentPlayer, StringComparison.OrdinalIgnoreCase));
        UpdateFinalDuelCardChrome(
            PlayFinalistTwoBorder,
            finalists[1].Equals(_engine.FinalDuelCurrentPlayer, StringComparison.OrdinalIgnoreCase));

        RenderFinalDuelDots(PlayFinalistOneResults, groupOne);
        RenderFinalDuelDots(PlayFinalistTwoResults, groupTwo);
    }

    private static void UpdateFinalDuelCardChrome(Border border, bool isCurrentPlayer)
    {
        border.Background = isCurrentPlayer
            ? new SolidColorBrush(Color.FromRgb(26, 43, 72))
            : new SolidColorBrush(Color.FromRgb(19, 26, 37));
        border.BorderBrush = isCurrentPlayer
            ? new SolidColorBrush(Color.FromRgb(105, 143, 221))
            : new SolidColorBrush(Color.FromRgb(51, 64, 90));
    }

    private static void RenderFinalDuelDots(ItemsControl itemsControl, IReadOnlyList<bool?> values)
    {
        itemsControl.Items.Clear();

        foreach (var value in values)
        {
            itemsControl.Items.Add(new Border
            {
                Width = 16,
                Height = 16,
                Margin = new Thickness(0, 0, 6, 0),
                CornerRadius = new CornerRadius(8),
                Background = value switch
                {
                    true => new SolidColorBrush(Color.FromRgb(48, 128, 88)),
                    false => new SolidColorBrush(Color.FromRgb(196, 61, 61)),
                    _ => new SolidColorBrush(Color.FromRgb(71, 82, 106))
                }
            });
        }
    }

    private static string FormatCurrency(int amount) =>
        $"{amount:N0} ₽".Replace(",", " ");
}
