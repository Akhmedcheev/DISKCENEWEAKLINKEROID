using System.IO;
using System.Net;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Core;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void RefreshAnalyticsData()
    {
        _analyticsRows.Clear();
        _analyticsSnapshot = _statsAnalyzer.AnalyzeCurrentRound();

        foreach (var row in _analyticsSnapshot.PlayerRows)
        {
            _analyticsRows.Add(new AnalyticsRowViewModel
            {
                PlayerName = row.PlayerName,
                CorrectAnswers = row.Stats.CorrectAnswers,
                IncorrectAnswers = row.Stats.IncorrectAnswers,
                Losses = row.Stats.TotalLosses,
                BankedMoney = row.Stats.BankedMoney,
                SuccessText = row.Stats.CorrectAnswers + row.Stats.TotalMistakes == 0
                    ? "---"
                    : $"{row.Stats.SuccessPercentage:0}%",
                AgainstVotesText = _latestVoteCounts.TryGetValue(row.PlayerName, out var againstVotes)
                    ? againstVotes.ToString()
                    : "0",
                IsStrongest = row.IsStrongestLink,
                IsWeakest = row.IsWeakestLink,
                IsPredicted = row.IsEliminationPrediction
            });
        }

        RefreshAnalyticsState();
        RefreshVoteEntriesVisuals();
    }

    private void BtnNavAnalytics_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalyticsData();
        OpenView("Analytics");
    }

    private void BtnStartVote_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState is not (GameState.Voting or GameState.Reveal or GameState.Discussion))
        {
            _engine.TransitionTo(GameState.Voting);
        }

        _voteSecondsRemaining = 45;
        _votingTimer.Start();
        TxtVotingTimer.Text = "Таймер голосования: 0:45";
        _audioManager.Play("Assets/Audio/voting_start.mp3", false, _musicVolume);
        Broadcast($"{GameCommands.VotingTimer}|45");
        AppendLog("Голосование запущено.");
    }

    private void VotingTimer_Tick(object? sender, EventArgs e)
    {
        if (_voteSecondsRemaining <= 0)
        {
            _votingTimer.Stop();
            return;
        }

        _voteSecondsRemaining--;
        TxtVotingTimer.Text = $"Таймер голосования: {_voteSecondsRemaining / 60}:{_voteSecondsRemaining % 60:00}";
        Broadcast($"{GameCommands.VotingTimer}|{_voteSecondsRemaining}");
    }

    private void BtnAcceptVotes_Click(object sender, RoutedEventArgs e)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (Grid grid in VoteEntriesItemsControl.Items)
        {
            if (grid.Children.OfType<ComboBox>().FirstOrDefault() is not { SelectedItem: string target })
            {
                continue;
            }

            counts.TryGetValue(target, out var current);
            counts[target] = current + 1;
        }

        if (counts.Count == 0)
        {
            MessageBox.Show(this, "Сначала заполните голоса.", "Голосование", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _latestVoteCounts.Clear();
        foreach (var pair in counts)
        {
            _latestVoteCounts[pair.Key] = pair.Value;
        }

        var strongest = _analyticsSnapshot?.StrongestLink ?? string.Empty;
        var tied = _statsAnalyzer.GetTiedPlayerNames(counts);

        CmbEliminatePlayer.Items.Clear();
        if (tied.Count > 1)
        {
            if (tied.Contains(strongest, StringComparer.OrdinalIgnoreCase))
            {
                foreach (var player in tied.Where(name => !name.Equals(strongest, StringComparison.OrdinalIgnoreCase)))
                {
                    CmbEliminatePlayer.Items.Add(player);
                }

                TxtPredictionReason.Text = $"Ничья: сильное звено {strongest} получает иммунитет.";
            }
            else
            {
                foreach (var player in tied)
                {
                    CmbEliminatePlayer.Items.Add(player);
                }

                TxtPredictionReason.Text = $"Ничья: решение за сильным звеном {strongest}.";
            }
        }
        else
        {
            CmbEliminatePlayer.Items.Add(tied[0]);
            TxtPredictionReason.Text = $"Максимум голосов получил {tied[0]}.";
        }

        CmbEliminatePlayer.SelectedIndex = 0;
        RefreshAnalyticsData();
        AppendLog("Голоса приняты.");
    }

    private void BtnRevealVotes_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState != GameState.Reveal)
        {
            _engine.TransitionTo(GameState.Reveal);
        }

        _audioManager.Play("Assets/Audio/voting_reveal.mp3", false, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        AppendLog("Режим REVEAL.");
    }

    private void BtnVerdict_Click(object sender, RoutedEventArgs e)
    {
        _engine.TransitionTo(GameState.Discussion);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        AppendLog("Режим VERDICT.");
    }

    private void BtnEliminate_Click(object sender, RoutedEventArgs e)
    {
        if (CmbEliminatePlayer.SelectedItem is not string playerName)
        {
            MessageBox.Show(this, "Выберите игрока на выбывание.", "Выбывание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _votingTimer.Stop();
        _engine.TransitionTo(GameState.Elimination);
        _engine.EliminatePlayer(playerName);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.Eliminate}|{playerName}");
        _audioManager.Play("Assets/Audio/walk_of_shame.mp3", false, _musicVolume);
        AppendLog($"Выбывает игрок {playerName}.");

        if (_engine.ActivePlayers.Count == 2)
        {
            StartFinalDuelFlow();
            return;
        }

        RefreshSetupState();
        RefreshPlayState();
        RefreshAnalyticsState();
    }

    private void BtnNextRoundFromAnalytics_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        Broadcast($"{GameCommands.ClearElimination}");
        PrepareRound();
        AppendLog("Переход к следующему раунду.");
    }

    private void BtnRoundChip_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalyticsData();
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_analyticsSnapshot is null)
        {
            MessageBox.Show(this, "Сначала завершите раунд и получите аналитику.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var exportPath = Path.Combine(
            ResolveArtifactFolder("Exports"),
            $"analytics_round_{_analyticsSnapshot.RoundNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        var builder = new StringBuilder();
        builder.AppendLine("Игрок;Верно;Неверно;Потери;Банк;Против");
        foreach (var row in _analyticsRows)
        {
            builder.AppendLine(
                $"{row.PlayerName};{row.CorrectAnswers};{row.IncorrectAnswers};{row.Losses};{row.BankedMoney};{row.AgainstVotesText}");
        }

        File.WriteAllText(exportPath, builder.ToString(), Encoding.UTF8);
        AppendLog($"Экспорт CSV: {Path.GetFileName(exportPath)}");
    }

    private void BtnExportHtml_Click(object sender, RoutedEventArgs e)
    {
        if (_analyticsSnapshot is null)
        {
            MessageBox.Show(this, "Сначала завершите раунд и получите аналитику.", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var exportPath = Path.Combine(
            ResolveArtifactFolder("Exports"),
            $"analytics_round_{_analyticsSnapshot.RoundNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.html");

        var builder = new StringBuilder();
        builder.AppendLine("<!doctype html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>Weakest Link Analytics</title>");
        builder.AppendLine("<style>body{background:#0d1118;color:#f2f5ff;font-family:Segoe UI,sans-serif;padding:24px}table{width:100%;border-collapse:collapse}th,td{padding:12px;border-bottom:1px solid #273044;text-align:left}th{color:#aeb7cb;background:#0f1520}.muted{color:#8f97af}</style>");
        builder.AppendLine("</head><body>");
        builder.AppendLine($"<h1>Analytics R{_analyticsSnapshot.RoundNumber}</h1>");
        builder.AppendLine($"<p class=\"muted\">Сильное звено: {WebUtility.HtmlEncode(_analyticsSnapshot.StrongestLink)} | Прогноз: {WebUtility.HtmlEncode(_analyticsSnapshot.EliminationPrediction)}</p>");
        builder.AppendLine("<table><thead><tr><th>Игрок</th><th>Верно</th><th>Неверно</th><th>Потери</th><th>Банк</th><th>Против</th></tr></thead><tbody>");

        foreach (var row in _analyticsRows)
        {
            builder.AppendLine(
                $"<tr><td>{WebUtility.HtmlEncode(row.PlayerName)}</td><td>{row.CorrectAnswers}</td><td>{row.IncorrectAnswers}</td><td>{row.Losses}</td><td>{row.BankedMoney}</td><td>{row.AgainstVotesText}</td></tr>");
        }

        builder.AppendLine("</tbody></table></body></html>");
        File.WriteAllText(exportPath, builder.ToString(), Encoding.UTF8);
        AppendLog($"Экспорт HTML: {Path.GetFileName(exportPath)}");
    }

    private void AnalyticsDataGrid_LoadingRow(object sender, DataGridRowEventArgs e)
    {
        if (e.Row.Item is not AnalyticsRowViewModel row)
        {
            return;
        }

        e.Row.Foreground = Brushes.White;
        e.Row.Background = row.IsStrongest
            ? new SolidColorBrush(Color.FromRgb(47, 62, 25))
            : row.IsWeakest
                ? new SolidColorBrush(Color.FromRgb(64, 21, 26))
                : row.IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(66, 48, 16))
                    : new SolidColorBrush(Color.FromRgb(21, 26, 36));
    }
}
