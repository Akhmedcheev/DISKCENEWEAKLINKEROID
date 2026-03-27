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
    private System.Windows.Threading.DispatcherTimer? _postEliminationBankTimer;

    private void SchedulePostEliminationBankOverlay()
    {
        _postEliminationBankTimer?.Stop();
        _postEliminationBankTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        AppendLog("ТВ-оверлей: таймер банка запущен (30 сек).");
        _postEliminationBankTimer.Tick += (_, _) =>
        {
            _postEliminationBankTimer.Stop();
            AppendLog($"ТВ-оверлей: таймер сработал, состояние={_engine.CurrentState}, экранов={EnumerateBroadcastSyncTargets().Count()}.");

            _broadcastForceRoundGraphics = false;
            _broadcastShowBankOverlay = true;
            _broadcastForceDuelOverlay = false;
            ApplyBroadcastGraphicsSettings();
            RefreshBroadcastGraphicsControls();
            AppendLog("ТВ-оверлей: автоматический показ общего банка.");
        };
        _postEliminationBankTimer.Start();
    }

    private void CancelPostEliminationBankTimer()
    {
        _postEliminationBankTimer?.Stop();
        _postEliminationBankTimer = null;
    }

    private void RefreshAnalyticsData()
    {
        _analyticsRows.Clear();
        _analyticsSnapshot = _statsAnalyzer.AnalyzeCurrentRound();
        var showAgainstSelections = ShouldShowAgainstSelections();
        var showInlineVoteEditors = ShouldUseInlineVoteEditors();
        var votingPlayers = EnumerateVotingPlayersInDisplayOrder()
            .Where(player => !string.IsNullOrWhiteSpace(player))
            .Select(player => player.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var row in _analyticsSnapshot.PlayerRows)
        {
            var options = votingPlayers
                .Where(candidate => !candidate.Equals(row.PlayerName, StringComparison.OrdinalIgnoreCase))
                .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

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
                AgainstVotesText = showAgainstSelections &&
                                   _latestVoteSelections.TryGetValue(row.PlayerName, out var voteAgainst)
                    ? voteAgainst
                    : string.Empty,
                AgainstVoteEditor = showInlineVoteEditors
                    ? CreateVoteTargetPicker(row.PlayerName, options, width: 144)
                    : null,
                AgainstVoteEditorVisibility = showInlineVoteEditors
                    ? Visibility.Visible
                    : Visibility.Collapsed,
                AgainstVoteTextVisibility = showInlineVoteEditors
                    ? Visibility.Collapsed
                    : Visibility.Visible,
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

        EnsureVotingSceneStarted();
        if (!_filmVotesAccepted)
        {
            _filmVotingStage = Math.Max(_filmVotingStage, 1);
        }

        RefreshAnalyticsState();
        BroadcastVotingState();
    }

    private void VotingTimer_Tick(object? sender, EventArgs e)
    {
        _votingTimer.Stop();
        _voteSecondsRemaining = 0;
        UpdateVotingTimerText();
    }

    private void BtnAcceptVotes_Click(object sender, RoutedEventArgs e)
    {
        if (TryAcceptVotes())
        {
            _votingTimer.Stop();
            _voteSecondsRemaining = 0;
    
            _filmVotingStage = Math.Max(_filmVotingStage, 2);
            RefreshAnalyticsState();
            BroadcastVotingState();
            AppendLog("Голоса приняты.");
        }
    }

    private void BtnRevealVotes_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted && !TryAcceptVotes())
        {
            return;
        }

        if (_engine.CurrentState != GameState.Reveal)
        {
            _engine.TransitionTo(GameState.Reveal);
        }

        _filmVotingStage = Math.Max(_filmVotingStage, 5);

        _audioManager.Play("Assets/Audio/VOTING TRACKS/3_voting_reveal.mp3", false, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        BroadcastVotingState();
        AppendLog("Таблички подняты.");
        RefreshAnalyticsState();
    }

    private void BtnVerdict_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted && !TryAcceptVotes())
        {
            return;
        }

        if (_engine.CurrentState != GameState.Discussion)
        {
            _engine.TransitionTo(GameState.Discussion);
        }

        _filmVotingStage = Math.Max(_filmVotingStage, 4);

        _audioManager.Play("Assets/Audio/VOTING TRACKS/4_voting_discussion.mp3", true, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        BroadcastVotingState();
        AppendLog("Режим ОБСУЖДЕНИЕ.");
        RefreshAnalyticsState();
    }

    private void BtnEliminate_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState == GameState.Elimination)
        {
            return;
        }

        var playerName = GetSelectedEliminationPlayer();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            ShowFooterWarning("Выберите игрока на выбывание.", "VOTE");
            return;
        }

        _votingTimer.Stop();
        _voteSecondsRemaining = 0;
        _lastEliminatedPlayer = playerName;
        _engine.TransitionTo(GameState.Elimination);
        _engine.EliminatePlayer(playerName);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        BroadcastVotingState();
        Broadcast($"{GameCommands.Eliminate}|{playerName}");
        _audioManager.Play("Assets/Audio/VOTING TRACKS/5_walkofshame+after.mp3", false, _musicVolume);
        AppendLog($"Выбывает игрок {playerName}.");

        // Через 30 секунд автоматически показать общий банк на ТВ-оверлее
        SchedulePostEliminationBankOverlay();

        RefreshSetupState();
        RefreshPlayState();
        RefreshAnalyticsState();
    }

    private void BtnNextRoundFromAnalytics_Click(object sender, RoutedEventArgs e)
    {
        if (!TryCloseRoundBlock())
        {
            return;
        }
    }

    private void BtnFilmSting_Click(object sender, RoutedEventArgs e)
    {
        if (_filmVotesAccepted)
        {
            return;
        }

        OpenFilmVoteCollection(
            playCue: true,
            appendLogMessage: "Съёмочное голосование: СТОП МОТОР — сбор голосов.",
            showLockedWarning: false);
    }

    private void BtnFilmCollect_Click(object sender, RoutedEventArgs e)
    {
        OpenFilmVoteCollection(
            playCue: false,
            appendLogMessage: "Съёмочное голосование: открыт шаг сбора голосов.",
            showLockedWarning: true);
    }

    private void BtnFilmMotor_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState != GameState.Voting)
        {
            return;
        }

        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса в служебном блоке.", "VOTE");
            return;
        }

        _filmVotingStage = 3;

        _audioManager.Play("Assets/Audio/VOTING TRACKS/2_sting4_motor_on.mp3", false, _musicVolume);
        AppendLog("Съёмочное голосование: МОТОР ИДЁТ.");
        RefreshAnalyticsState();
        BroadcastVotingState();
    }

    private void BtnFilmReveal_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса в служебном блоке.", "VOTE");
            return;
        }

        if (_engine.CurrentState is GameState.Reveal or GameState.Discussion or GameState.Elimination)
        {
            return;
        }

        BtnRevealVotes_Click(sender, e);
    }

    private void BtnFilmDiscussion_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса в служебном блоке.", "VOTE");
            return;
        }

        if (_engine.CurrentState is GameState.Discussion or GameState.Elimination)
        {
            return;
        }

        BtnVerdict_Click(sender, e);
    }

    private void BtnFilmEliminate_Click(object sender, RoutedEventArgs e) => BtnEliminate_Click(sender, e);

    private void BtnFilmPrepOpenVotes_Click(object sender, RoutedEventArgs e)
    {
        OpenFilmVoteCollection(
            playCue: false,
            appendLogMessage: "Служебный режим: открыт сбор голосов.",
            showLockedWarning: true);
    }

    private void BtnCloseVotePopup_Click(object sender, RoutedEventArgs e)
    {

        RefreshAnalyticsState();
    }

    private void OpenFilmVoteCollection(bool playCue, string appendLogMessage, bool showLockedWarning)
    {
        if (_engine.CurrentState is GameState.Reveal or GameState.Discussion or GameState.Elimination)
        {
            ShowFooterWarning("Служебный сбор голосов уже закрыт для этой сцены.", "VOTE");
            return;
        }

        BtnStartVote_Click(this, new RoutedEventArgs());

        if (_filmVotesAccepted)
        {
            if (showLockedWarning)
            {
                ShowFooterWarning("Голоса уже зафиксированы. Этап сбора закрыт.", "VOTE");
                return;
            }
        }

        // Vote collection now handled by VotingMatrixGrid
        _filmVotingStage = 2;

        if (playCue)
        {
            _audioManager.Play("Assets/Audio/VOTING TRACKS/1_sting4_motor_off.mp3", false, _musicVolume);
        }

        AppendLog(appendLogMessage);
        RefreshAnalyticsData();
        BroadcastVotingState();
    }

    private void EnsureVotingSceneStarted()
    {
        _votingTimer.Stop();
        _voteSecondsRemaining = 0;
        UpdateVotingTimerText();

        if (_filmVotingCueStarted)
        {
            return;
        }

        _filmVotingCueStarted = true;
        BroadcastVotingState();
        AppendLog("Голосование запущено.");
    }

    private void UpdateVotingTimerText()
    {
        TxtVotingTimer.Text = string.Empty;
    }

    private bool TryAcceptVotes(bool showErrors = true)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in _latestVoteSelections.Values.Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            counts.TryGetValue(target, out var current);
            counts[target] = current + 1;
        }

        if (counts.Count == 0)
        {
            if (showErrors)
            {
                ShowFooterWarning("Сначала заполните голоса.", "VOTE");
            }

            return false;
        }

        _latestVoteCounts.Clear();
        foreach (var pair in counts)
        {
            _latestVoteCounts[pair.Key] = pair.Value;
        }

        var strongest = _analyticsSnapshot?.StrongestLink ?? string.Empty;
        var tied = _statsAnalyzer.GetTiedPlayerNames(counts);

        var eliminationCandidates = new List<string>();
        _filmTieMessage = string.Empty;
        if (tied.Count > 1)
        {
            if (tied.Contains(strongest, StringComparer.OrdinalIgnoreCase))
            {
                foreach (var player in tied.Where(name => !name.Equals(strongest, StringComparison.OrdinalIgnoreCase)))
                {
                    eliminationCandidates.Add(player);
                }

                var candidateNames = string.Join(", ", eliminationCandidates);
                _filmTieMessage = $"⚡ Ничья! Сильное звено {strongest} защищено. Выбирает кого исключить из: {candidateNames}.";
            }
            else
            {
                foreach (var player in tied)
                {
                    eliminationCandidates.Add(player);
                }

                var candidateNames = string.Join(", ", eliminationCandidates);
                _filmTieMessage = $"⚡ Ничья! Сильное звено {strongest} решает кого исключить из: {candidateNames}.";
            }
        }
        else
        {
            eliminationCandidates.Add(tied[0]);
        }

        SetEliminationCandidates(eliminationCandidates, autoSelectFirst: true);
        _filmVotesAccepted = true;
        _filmVoteResultsText = FormatFilmVoteResultsText(
            counts
                .OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            GetSelectedEliminationPlayer());
        TxtPredictionReason.Text = !string.IsNullOrWhiteSpace(_filmTieMessage)
            ? _filmTieMessage
            : $"Максимум голосов получил {GetSelectedEliminationPlayer()}.";
        RefreshAnalyticsData();
        BroadcastVotingState();
        return true;
    }

    private void OpenFilmVoting()
    {
        _votingTimer.Stop();
        _filmVotingStage = 1;
        _filmVotesAccepted = false;
        _lastEliminatedPlayer = null;
        _latestVoteCounts.Clear();
        _latestVoteSelections.Clear();
        _filmVoteResultsText = "Итоги появятся после принятия голосов.";
        _filmTieMessage = string.Empty;
        _filmVotingCueStarted = false;

        _voteSecondsRemaining = 0;
        UpdateVotingTimerText();
        TxtPredictionReason.Text = "Нажмите «1. ОТБИВКА» на пульте режиссёра.";
        ClearEliminationCandidates();
        RefreshAnalyticsData();
        BuildVotingMatrix();
        RefreshDirectorVotingSection();
        BroadcastVotingState();
    }

    private void ResetFilmVotingFlow(bool clearSelections = true)
    {
        _votingTimer.Stop();
        _voteSecondsRemaining = 0;
        _filmVotingStage = 0;
        _filmVotesAccepted = false;
        _lastEliminatedPlayer = null;
        _filmVotingCueStarted = false;

        _latestVoteCounts.Clear();
        if (clearSelections)
        {
            _latestVoteSelections.Clear();
        }

        _filmVoteResultsText = "Итоги появятся после принятия голосов.";
        _filmTieMessage = string.Empty;
        UpdateVotingTimerText();
        ClearEliminationCandidates();
        RefreshAnalyticsData();
        ClearVotingBroadcastState();
    }

    private void RefreshFilmVotingPanelState()
    {
        if (_engine.CurrentState is not (GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination))
        {
            return;
        }

        var activeStage = GetFilmVotingDisplayStage();
        FilmVotingContentRow.Height = activeStage >= 4
            ? new GridLength(1, GridUnitType.Star)
            : GridLength.Auto;

        // Detail border: show vote results/elimination after reveal
        FilmVotingDetailBorder.Visibility = activeStage >= 4
            ? Visibility.Visible
            : Visibility.Collapsed;

        FilmVoteResultsPanel.Visibility = _filmVotesAccepted && activeStage >= 4
            ? Visibility.Visible
            : Visibility.Collapsed;
        FilmTieInfoPanel.Visibility = !string.IsNullOrWhiteSpace(_filmTieMessage) && _filmVotesAccepted && activeStage >= 4
            ? Visibility.Visible
            : Visibility.Collapsed;
        FilmEliminationBanner.Visibility = _filmVotesAccepted && activeStage >= 4
            ? Visibility.Visible
            : Visibility.Collapsed;
        TxtFilmVoteTally.Visibility = Visibility.Collapsed;

        // Matrix: visible only during collection (stages 1-3), hidden on reveal+
        if (activeStage >= 4)
        {
            VotingMatrixHeader.Visibility = Visibility.Collapsed;
            VotingMatrixBoardBorder.Visibility = Visibility.Collapsed;
            VotingMatrixGrid.Visibility = Visibility.Collapsed;
            VotingMatrixSummaryRow.Visibility = Visibility.Collapsed;
        }
        else
        {
            VotingMatrixHeader.Visibility = Visibility.Visible;
            VotingMatrixBoardBorder.Visibility = Visibility.Visible;
            VotingMatrixGrid.Visibility = Visibility.Visible;
            VotingMatrixGrid.IsHitTestVisible = !_filmVotesAccepted;
            VotingMatrixGrid.Opacity = _filmVotesAccepted ? 0.6 : 1;
            VotingMatrixSummaryRow.Visibility = Visibility.Collapsed;
        }

        RefreshVoteDistributionPanel();
        RefreshFilmVotingPlaceholderVisibility();
        TxtFilmTieInfo.Text = _filmTieMessage;
        TxtFilmVoteTally.Text = ResolveFilmVoteTallyText(activeStage);
        TxtFilmEliminationName.Text = ResolveFilmEliminationDisplayName();

        var canFinalizeElimination = _engine.CurrentState == GameState.Discussion &&
                                     _filmVotesAccepted &&
                                     activeStage >= 5;

        SetEliminationPickerInteractive(canFinalizeElimination);
        // Elimination controls moved to director panel — hide center duplicates
        FilmEliminatePanel.Visibility = Visibility.Collapsed;
        BtnNextRoundFromAnalytics.Visibility = Visibility.Collapsed;
        BtnNextRoundFromAnalytics.IsEnabled = false;
        BtnNextRoundFromAnalytics.IsHitTestVisible = false;
        BtnNextRoundFromAnalytics.Opacity = 0;
    }

    private int GetFilmVotingVisualStage()
    {
        var activeStage = GetFilmVotingDisplayStage();

        if (_engine.CurrentState == GameState.Reveal)
        {
            return 4;
        }

        if (_engine.CurrentState is GameState.Discussion or GameState.Elimination)
        {
            return 4;
        }

        return activeStage switch
        {
            <= 1 => 1,
            2 => 2,
            _ => 3
        };
    }

    private string ResolveFilmSectionTitle(int activeStage, int visualStage)
    {
        return activeStage switch
        {
            <= 1 => "ГОЛОСОВАНИЕ (СЪЁМКА)",
            2 => "СТОП МОТОР — СБОР ГОЛОСОВ",
            3 => "МОТОР ИДЁТ",
            4 when _engine.CurrentState == GameState.Reveal => "ТАБЛИЧКИ ПОДНЯТЫ",
            >= 5 => "ОБСУЖДЕНИЕ",
            _ => visualStage switch
            {
                1 => "ГОЛОСОВАНИЕ (СЪЁМКА)",
                2 => "СТОП МОТОР — СБОР ГОЛОСОВ",
                3 => "МОТОР ИДЁТ",
                _ => "ОБСУЖДЕНИЕ"
            }
        };
    }

    private string ResolveFilmSectionHint(int activeStage, int visualStage)
    {
        return activeStage switch
        {
            <= 3 => string.Empty,
            4 => "Таблички подняты. На экране появилось полное распределение голосов.",
            5 when _engine.CurrentState == GameState.Elimination => $"Игрок {ResolveFilmEliminationDisplayName()} исключён. Закройте блок для перехода дальше.",
            5 => "Идёт обсуждение. Если есть ничья, оператор ждёт решение сильного звена и затем исключает игрока.",
            _ => visualStage >= 4
                ? "Идёт обсуждение."
                : string.Empty
        };
    }

    private string ResolveFilmVoteTallyText(int activeStage)
    {
        if (!_filmVotesAccepted)
        {
            var (submittedVotes, expectedVotes) = GetFilmVoteProgress();
            return expectedVotes == 0
                ? "Подготовьте состав игроков перед сбором голосов."
                : $"Служебный сбор: {submittedVotes}/{expectedVotes} голосов заполнено.";
        }

        if (activeStage == 2)
        {
            return "Голоса приняты. Теперь можно переходить к шагу «3. МОТОР» и возвращаться в эфир.";
        }

        if (activeStage == 3)
        {
            return "Мотор идёт. Вердикт уже известен бригаде, но зритель ещё его не видел.";
        }

        if (activeStage == 4)
        {
            return "Таблички подняты. Система пересчитала голоса и подготовила вердикт к обсуждению.";
        }

        if (GetSelectedEliminationPlayer() is string selectedPlayer &&
            _latestVoteCounts.TryGetValue(selectedPlayer, out var selectedVotes))
        {
            return activeStage >= 5
                ? $"ВЕРДИКТ: ВЫБЫВАЕТ {selectedPlayer} ({selectedVotes} {GetVoteWord(selectedVotes)})."
                : $"Подготовка вердикта: на выбывание выбран {selectedPlayer} ({selectedVotes} {GetVoteWord(selectedVotes)}).";
        }

        return "Решение по выбыванию ещё не определено.";
    }

    private (int submittedVotes, int expectedVotes) GetFilmVoteProgress()
    {
        var players = EnumerateVotingPlayersInDisplayOrder()
            .Where(player => !string.IsNullOrWhiteSpace(player))
            .Select(player => player.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return (CountSubmittedPlayerVotes(players), players.Length);
    }

    private int GetFilmVotingDisplayStage()
    {
        var activeStage = Math.Clamp(_filmVotingStage == 0 ? 1 : _filmVotingStage, 1, 5);

        if (_engine.CurrentState == GameState.Reveal)
        {
            return 4;
        }

        if (_engine.CurrentState is GameState.Discussion or GameState.Elimination)
        {
            return 5;
        }

        return activeStage;
    }

    private bool ShouldShowAgainstSelections() =>
        _filmVotesAccepted && GetFilmVotingDisplayStage() >= 2;

    private static bool ShouldUseInlineVoteEditors() => false; // Inline editors removed — matrix replaces them

    private IEnumerable<string> EnumerateVotingPlayersInDisplayOrder()
    {
        if (_analyticsSnapshot is not null)
        {
            return _analyticsSnapshot.PlayerRows.Select(row => row.PlayerName);
        }

        return _engine.ActivePlayers;
    }

    private void RefreshVoteDistributionPanel()
    {
        if (TxtFilmVoteResults is null || VoteDistributionItemsControl is null)
        {
            return;
        }

        VoteDistributionItemsControl.Items.Clear();
        foreach (var (voterName, targetName) in BuildVoteDistributionRows())
        {
            VoteDistributionItemsControl.Items.Add(CreateVoteDistributionRow(voterName, targetName));
        }

        VoteDistributionItemsControl.Visibility = VoteDistributionItemsControl.Items.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        TxtFilmVoteResults.Text = BuildFilmVoteSummaryText();
    }

    private void RefreshFilmVotingPlaceholderVisibility()
    {
        if (FilmVotingEmptyPlaceholder is null || FilmVotingDetailBorder is null)
        {
            return;
        }

        var activeStage = GetFilmVotingDisplayStage();
        var showPlaceholder = FilmVotingDetailBorder.Visibility == Visibility.Visible &&
                              FilmVoteResultsPanel.Visibility != Visibility.Visible &&
                              FilmTieInfoPanel.Visibility != Visibility.Visible &&
                              activeStage <= 1;

        FilmVotingEmptyPlaceholder.Visibility = showPlaceholder
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private IReadOnlyList<(string VoterName, string TargetName)> BuildVoteDistributionRows()
    {
        var orderedRows = EnumerateVotingPlayersInDisplayOrder()
            .Where(player => !string.IsNullOrWhiteSpace(player))
            .Select(player => player.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(player => (
                VoterName: player,
                TargetName: _latestVoteSelections.TryGetValue(player, out var targetName)
                    ? targetName?.Trim()
                    : "—"))
            .Select(row => (row.VoterName, string.IsNullOrWhiteSpace(row.TargetName) ? "—" : row.TargetName!))
            .ToList();

        if (orderedRows.Count > 0)
        {
            return orderedRows;
        }

        return _latestVoteSelections
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Key))
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => (pair.Key.Trim(), string.IsNullOrWhiteSpace(pair.Value) ? "—" : pair.Value.Trim()))
            .ToArray();
    }

    private Border CreateVoteDistributionRow(string voterName, string targetName)
    {
        var isNoVote = string.IsNullOrWhiteSpace(targetName) || targetName == "—";

        var grid = new Grid
        {
            MinHeight = 30
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());

        grid.Children.Add(new TextBlock
        {
            Text = voterName,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = (Brush)FindResource("PrimaryTextBrush")
        });

        var arrowPath = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0,6 L14,6 M10,2 L14,6 L10,10"),
            Stroke = (Brush)new BrushConverter().ConvertFromString("#8994B3")!,
            StrokeThickness = 2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = Brushes.Transparent,
            Stretch = Stretch.Uniform
        };
        var arrowHost = new Viewbox
        {
            Width = 18,
            Height = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(3, 0, 3, 0),
            Stretch = Stretch.Uniform,
            Child = arrowPath
        };
        Grid.SetColumn(arrowHost, 1);
        grid.Children.Add(arrowHost);

        var targetText = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0),
            FontSize = 12,
            FontWeight = isNoVote ? FontWeights.Normal : FontWeights.Bold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = isNoVote
                ? (Brush)new BrushConverter().ConvertFromString("#7E89A6")!
                : (Brush)new BrushConverter().ConvertFromString("#FF707B")!,
            Text = targetName
        };
        Grid.SetColumn(targetText, 2);
        grid.Children.Add(targetText);

        return new Border
        {
            Margin = new Thickness(0, 0, 0, 6),
            Padding = new Thickness(12, 6, 12, 6),
            Background = (Brush)new BrushConverter().ConvertFromString("#171F2E")!,
            BorderBrush = (Brush)new BrushConverter().ConvertFromString("#27344B")!,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = grid
        };
    }

    private string BuildFilmVoteSummaryText()
    {
        if (_latestVoteCounts.Count == 0)
        {
            return "Итоги появятся после принятия голосов.";
        }

        var parts = _latestVoteCounts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => $"{pair.Key}: {pair.Value} гол.");

        return $"ИТОГ: {string.Join("  •  ", parts)}";
    }

    private void BroadcastVotingState()
    {
        Broadcast(BuildVotingBroadcastMessage());
    }

    private void ClearVotingBroadcastState()
    {
        Broadcast($"{GameCommands.Vote}|CLEAR");
    }

    private string BuildVotingBroadcastMessage()
    {
        if (_engine.CurrentState is not (GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination))
        {
            return $"{GameCommands.Vote}|CLEAR";
        }

        return $"{GameCommands.Vote}|{VotingBroadcastPayload.Serialize(CreateVotingBroadcastPayload())}";
    }

    private VotingBroadcastPayload CreateVotingBroadcastPayload()
    {
        var activeStage = Math.Clamp(_filmVotingStage == 0 ? 1 : _filmVotingStage, 1, 5);
        activeStage = _engine.CurrentState switch
        {
            GameState.Reveal => Math.Max(activeStage, 4),
            GameState.Discussion or GameState.Elimination => Math.Max(activeStage, 5),
            _ => activeStage
        };

        var selectedPlayer = GetSelectedEliminationPlayer() ?? string.Empty;
        return new VotingBroadcastPayload
        {
            State = _engine.CurrentState.ToString(),
            Stage = activeStage,
            VotesAccepted = _filmVotesAccepted,
            SecondsRemaining = Math.Max(_voteSecondsRemaining, 0),
            StrongestLink = _analyticsSnapshot?.StrongestLink ?? string.Empty,
            Prediction = _analyticsSnapshot?.EliminationPrediction ?? string.Empty,
            Reason = TxtPredictionReason.Text ?? string.Empty,
            ResultsText = _filmVoteResultsText,
            TieMessage = _filmTieMessage,
            SelectedPlayer = selectedPlayer,
            TallyText = _engine.CurrentState == GameState.Elimination
                ? BuildEliminationTallyText(selectedPlayer)
                : ResolveFilmVoteTallyText(activeStage)
        };
    }

    private string BuildEliminationTallyText(string selectedPlayer)
    {
        if (string.IsNullOrWhiteSpace(selectedPlayer))
        {
            return "Вердикт утверждён.";
        }

        return _latestVoteCounts.TryGetValue(selectedPlayer, out var selectedVotes)
            ? $"ВЫБЫВАЕТ {selectedPlayer} ({selectedVotes} {GetVoteWord(selectedVotes)})."
            : $"ВЫБЫВАЕТ {selectedPlayer}.";
    }

    private string FormatFilmVoteResultsText(
        IReadOnlyList<KeyValuePair<string, int>> orderedVotes,
        string? selectedPlayer)
    {
        if (orderedVotes.Count == 0)
        {
            return "Итоги появятся после принятия голосов.";
        }

        var labelWidth = orderedVotes.Max(pair => pair.Key.Length) + 2;
        return string.Join(
            Environment.NewLine,
            orderedVotes.Select(pair =>
            {
                var marker = !string.IsNullOrWhiteSpace(selectedPlayer) &&
                             pair.Key.Equals(selectedPlayer, StringComparison.OrdinalIgnoreCase)
                    ? ">"
                    : " ";

                return $"{marker} {pair.Key.PadRight(labelWidth)} {pair.Value} {GetVoteWord(pair.Value)}";
            }));
    }

    private static string GetVoteWord(int count)
    {
        var mod100 = Math.Abs(count) % 100;
        var mod10 = Math.Abs(count) % 10;
        if (mod100 is >= 11 and <= 14)
        {
            return "голосов";
        }

        return mod10 switch
        {
            1 => "голос",
            2 or 3 or 4 => "голоса",
            _ => "голосов"
        };
    }

    private bool SelectRemoteEliminationCandidate(string rawTargetName)
    {
        var targetName = rawTargetName?.Trim();
        if (string.IsNullOrWhiteSpace(targetName))
        {
            return false;
        }

        if (!SelectEliminationCandidate(targetName))
        {
            return false;
        }

        AppendLog($"Пульт: выбран {GetSelectedEliminationPlayer()}.");
        return true;
    }

    private void ApplyRemoteVote(string rawVoterName, string rawTargetName)
    {
        var voterName = rawVoterName?.Trim();
        var targetName = rawTargetName?.Trim();
        if (string.IsNullOrWhiteSpace(voterName) || string.IsNullOrWhiteSpace(targetName))
        {
            return;
        }

        if (_engine.CurrentState != GameState.Voting || _filmVotesAccepted)
        {
            AppendLog($"Пульт голосования проигнорирован: {voterName} -> {targetName} (голосование закрыто).");
            return;
        }

        if (!_engine.ActivePlayers.Contains(voterName, StringComparer.OrdinalIgnoreCase) ||
            !_engine.ActivePlayers.Contains(targetName, StringComparer.OrdinalIgnoreCase) ||
            voterName.Equals(targetName, StringComparison.OrdinalIgnoreCase))
        {
            AppendLog($"Пульт голосования отклонён: {voterName} -> {targetName}.");
            return;
        }

        _latestVoteSelections[voterName] = targetName;
        RefreshVoteEntriesVisuals();

        var submittedVotes = CountSubmittedPlayerVotes(_engine.ActivePlayers);
        AppendLog($"Голос с пульта: {voterName} -> {targetName}. {submittedVotes}/{_engine.ActivePlayers.Count} проголосовали.");
    }

    private WebRemoteVoteSnapshot BuildWebRemoteVoteStateSnapshot(string? voterName)
    {
        var activePlayers = (_sessionStarted
                ? _engine.ActivePlayers
                : _playerCards.Where(card => !card.IsEmpty).Select(card => card.Name).ToArray())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var normalizedVoter = activePlayers.FirstOrDefault(name =>
            name.Equals(voterName?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        var isRegistered = !string.IsNullOrWhiteSpace(normalizedVoter);
        var selectedTarget = isRegistered &&
                             _latestVoteSelections.TryGetValue(normalizedVoter, out var target)
            ? target
            : string.Empty;
        var submittedVotes = CountSubmittedPlayerVotes(activePlayers);
        var progressText = activePlayers.Length == 0
            ? "Игроки ещё не готовы"
            : $"{submittedVotes}/{activePlayers.Length} проголосовали";
        var votesAccepted = _filmVotesAccepted || _engine.CurrentState is GameState.Reveal or GameState.Discussion or GameState.Elimination;
        var canVote = isRegistered &&
                      _engine.CurrentState == GameState.Voting &&
                      !_filmVotesAccepted &&
                      activePlayers.Length > 1;
        var showVoteCard = isRegistered &&
                           !string.IsNullOrWhiteSpace(selectedTarget) &&
                           _engine.CurrentState is GameState.Reveal or GameState.Discussion or GameState.Elimination;
        var candidates = isRegistered
            ? activePlayers
                .Where(name => !name.Equals(normalizedVoter, StringComparison.OrdinalIgnoreCase))
                .ToArray()
            : Array.Empty<string>();

        var stageLabel = _engine.CurrentState switch
        {
            GameState.Voting when _filmVotesAccepted => "ГОЛОСОВАНИЕ ЗАКРЫТО",
            GameState.Voting => "ИДЁТ ГОЛОСОВАНИЕ",
            GameState.Reveal => "ВСКРЫТИЕ ТАБЛИЧЕК",
            GameState.Discussion => "ВЕРДИКТ",
            GameState.Elimination => "ВЫБЫВАНИЕ",
            _ => "ОЖИДАНИЕ"
        };

        var header = "Пульт голосования";
        var subtitle = "Ожидание состояния игры.";
        var status = isRegistered
            ? $"Игрок зарегистрирован: {normalizedVoter}."
            : "Устройство не привязано к игроку.";

        if (!isRegistered)
        {
            header = activePlayers.Length == 0 ? "Игроки ещё не готовы" : "Выберите своё имя";
            subtitle = activePlayers.Length == 0
                ? "После подтверждения состава список игроков появится автоматически."
                : "Регистрация нужна один раз на устройстве. После этого откроется личный экран голосования.";
            status = activePlayers.Length == 0
                ? "Пульт ждёт подтверждения состава."
                : "Доступна регистрация пульта игрока.";
        }
        else if (_engine.CurrentState == GameState.Voting && !_filmVotesAccepted)
        {
            header = string.IsNullOrWhiteSpace(selectedTarget) ? "Кого считаете слабым звеном?" : "Голос принят";
            subtitle = string.IsNullOrWhiteSpace(selectedTarget)
                ? "Выберите одного из остальных активных игроков."
                : "Оператор ещё не закрыл голосование. При необходимости можно изменить выбор.";
            status = progressText;
        }
        else if (_engine.CurrentState == GameState.Voting && _filmVotesAccepted)
        {
            header = "Голос сохранён";
            subtitle = "Оператор зафиксировал результаты. Ждите вскрытия табличек.";
            status = "Голосование закрыто.";
        }
        else if (_engine.CurrentState is GameState.Reveal or GameState.Discussion or GameState.Elimination)
        {
            header = "Мой голос";
            subtitle = string.IsNullOrWhiteSpace(selectedTarget)
                ? "Ваш выбор не был найден в текущей сессии."
                : "Этот голос уже участвует в вердикте и показан как ваша табличка.";
            status = string.IsNullOrWhiteSpace(selectedTarget)
                ? "Голос не найден."
                : $"Вы выбрали игрока {selectedTarget}.";
        }
        else if (isRegistered)
        {
            header = "Ожидание голосования";
            subtitle = "Пульт запомнил вас как игрока. Экран переключится автоматически, когда начнётся голосование.";
            status = $"Игрок зарегистрирован: {normalizedVoter}.";
        }

        return new WebRemoteVoteSnapshot
        {
            GameState = _engine.CurrentState.ToString(),
            StageLabel = stageLabel,
            Header = header,
            Subtitle = subtitle,
            StatusText = status,
            ProgressText = progressText,
            VoterName = normalizedVoter,
            SelectedTarget = selectedTarget,
            IsRegistered = isRegistered,
            CanRegister = activePlayers.Length > 0,
            CanVote = canVote,
            VoteSubmitted = !string.IsNullOrWhiteSpace(selectedTarget),
            VotesAccepted = votesAccepted,
            ShowVoteCard = showVoteCard,
            VotesSubmittedCount = submittedVotes,
            ExpectedVotesCount = activePlayers.Length,
            ActivePlayers = activePlayers,
            Candidates = candidates
        };
    }

    private int CountSubmittedPlayerVotes(IEnumerable<string> activePlayers)
    {
        var playerSet = activePlayers.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return _latestVoteSelections
            .Where(pair =>
                playerSet.Contains(pair.Key) &&
                !string.IsNullOrWhiteSpace(pair.Value) &&
                playerSet.Contains(pair.Value))
            .Count();
    }

    private void SetFilmStepperStyles(int visualStage)
    {
        var defaultStyle = (Style)FindResource("FilmStepperStepStyle");
        var activeStyle = (Style)FindResource("FilmStepperStepActiveStyle");

        BtnFilmSting.Style = visualStage == 1 ? activeStyle : defaultStyle;
        BtnFilmCollect.Style = defaultStyle;
        BtnFilmMotor.Style = visualStage == 2 ? activeStyle : defaultStyle;
        BtnFilmReveal.Style = visualStage == 3 ? activeStyle : defaultStyle;
        BtnFilmDiscussion.Style = visualStage == 4 ? activeStyle : defaultStyle;
    }

    private void BtnRoundChip_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalyticsData();
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_analyticsSnapshot is null)
        {
            ObsidianMessageBox.Show(this, "Сначала завершите раунд и перейдите к голосованию.", "Экспорт");
            return;
        }

        var exportPath = Path.Combine(
            ResolveArtifactFolder("Exports"),
            $"voting_round_{_analyticsSnapshot.RoundNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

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
            ObsidianMessageBox.Show(this, "Сначала завершите раунд и перейдите к голосованию.", "Экспорт");
            return;
        }

        var exportPath = Path.Combine(
            ResolveArtifactFolder("Exports"),
            $"voting_round_{_analyticsSnapshot.RoundNumber}_{DateTime.Now:yyyyMMdd_HHmmss}.html");

        var builder = new StringBuilder();
        builder.AppendLine("<!doctype html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>Weakest Link Voting</title>");
        builder.AppendLine("<style>body{background:#0d1118;color:#f2f5ff;font-family:Segoe UI,sans-serif;padding:24px}table{width:100%;border-collapse:collapse}th,td{padding:12px;border-bottom:1px solid #273044;text-align:left}th{color:#aeb7cb;background:#0f1520}.muted{color:#8f97af}</style>");
        builder.AppendLine("</head><body>");
        builder.AppendLine($"<h1>Голосование R{_analyticsSnapshot.RoundNumber}</h1>");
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
        e.Row.FontWeight = row.IsStrongest ? FontWeights.SemiBold : FontWeights.Normal;
        e.Row.Background = row.IsStrongest
            ? new SolidColorBrush(Color.FromRgb(18, 25, 22))
            : row.IsWeakest
                ? new SolidColorBrush(Color.FromRgb(20, 19, 28))
                : row.IsPredicted
                    ? new SolidColorBrush(Color.FromRgb(18, 22, 30))
                    : new SolidColorBrush(Color.FromRgb(17, 22, 30));
    }

    // ── Voting Matrix ────────────────────────────────────────────

    private string[] _votingMatrixPlayers = [];

    private void BuildVotingMatrix()
    {
        VotingMatrixGrid.Children.Clear();
        VotingMatrixGrid.RowDefinitions.Clear();
        VotingMatrixGrid.ColumnDefinitions.Clear();

        var players = EnumerateVotingPlayersInDisplayOrder()
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _votingMatrixPlayers = players;
        if (players.Length == 0)
        {
            TxtVotingMatrixStatus.Text = "Нет голосов";
            TxtVotingMatrixSubtitle.Text = "Матрица появится, когда в голосовании появятся участники.";
            TxtVotingMatrixSummaryLeader.Text = "—";
            TxtVotingMatrixSummaryLeaderMeta.Text = "Нет игроков для построения матрицы.";
            TxtVotingMatrixSummaryPrediction.Text = "—";
            TxtVotingMatrixSummaryPredictionMeta.Text = "Прогноз обновится после анализа раунда.";
            TxtVotingMatrixSummaryCollection.Text = "0 / 0";
            TxtVotingMatrixSummaryCollectionMeta.Text = "Оператор ещё не отметил ни одного голоса.";
            return;
        }

        var n = players.Length;
        var cellStyle = (Style)FindResource("VotingMatrixCellStyle");
        var votedStyle = (Style)FindResource("VotingMatrixCellVotedStyle");
        var isEditable = !_filmVotesAccepted && _filmVotingStage <= 1;
        var metaByPlayer = _analyticsRows
            .GroupBy(row => row.PlayerName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var voteCounts = new int[n];
        var selectedTargets = new string?[n];

        for (var row = 0; row < n; row++)
        {
            var voterName = players[row];
            if (_latestVoteSelections.TryGetValue(voterName, out var currentVote) &&
                !string.IsNullOrWhiteSpace(currentVote))
            {
                selectedTargets[row] = currentVote.Trim();
                var targetIndex = Array.FindIndex(
                    players,
                    player => player.Equals(currentVote, StringComparison.OrdinalIgnoreCase));
                if (targetIndex >= 0)
                {
                    voteCounts[targetIndex]++;
                }
            }
        }

        var maxVotes = voteCounts.Length > 0 ? voteCounts.Max() : 0;
        var tiedAtMax = maxVotes > 0 && voteCounts.Count(c => c == maxVotes) > 1;
        var leaderIndexes = Enumerable.Range(0, n)
            .Where(i => voteCounts[i] == maxVotes && maxVotes > 0)
            .ToArray();
        var predictedName = _analyticsSnapshot?.EliminationPrediction?.Trim() ?? string.Empty;
        var predictionReason = TxtPredictionReason.Text ?? string.Empty;

        const double headerColumnWidth = 128;
        const double voteCellWidth = 112;
        // Column 0 = row header, Columns 1..N = targets.
        VotingMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(headerColumnWidth) });
        for (var i = 0; i < n; i++)
        {
            VotingMatrixGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(voteCellWidth) });
        }

        // Row 0 = column headers, Rows 1..N = voters, Row N+1 = totals row.
        for (var i = 0; i <= n + 1; i++)
        {
            VotingMatrixGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        var axisLabel = new TextBlock
        {
            Text = "КТО ГОЛОСУЕТ",
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = MatrixBrush(0x94, 0xA8, 0xC4),
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 10, 8)
        };
        Grid.SetRow(axisLabel, 0);
        Grid.SetColumn(axisLabel, 0);
        VotingMatrixGrid.Children.Add(axisLabel);

        // Column headers (row 0)
        for (var col = 0; col < n; col++)
        {
            metaByPlayer.TryGetValue(players[col], out var meta);
            var isLeader = leaderIndexes.Contains(col);
            var header = CreateVotingMatrixAxisCard(
                players[col],
                meta,
                isLeader,
                tiedAtMax,
                voteCounts[col]);
            Grid.SetRow(header, 0);
            Grid.SetColumn(header, col + 1);
            VotingMatrixGrid.Children.Add(header);
        }

        // Voter rows
        for (var row = 0; row < n; row++)
        {
            var voterName = players[row];
            metaByPlayer.TryGetValue(voterName, out var rowMeta);
            var currentVote = selectedTargets[row];
            var hasVote = !string.IsNullOrWhiteSpace(currentVote);

            // Row header
            var rowHeader = CreateVotingMatrixAxisCard(
                voterName,
                rowMeta,
                rowMeta?.IsWeakest == true,
                false,
                0,
                hasVote,
                centered: false);
            Grid.SetRow(rowHeader, row + 1);
            Grid.SetColumn(rowHeader, 0);
            VotingMatrixGrid.Children.Add(rowHeader);

            for (var col = 0; col < n; col++)
            {
                var targetName = players[col];

                if (row == col)
                {
                    var dashBorder = CreateVotingMatrixDiagonalCell();
                    Grid.SetRow(dashBorder, row + 1);
                    Grid.SetColumn(dashBorder, col + 1);
                    VotingMatrixGrid.Children.Add(dashBorder);
                    continue;
                }

                var isVoted = currentVote != null && currentVote.Equals(targetName, StringComparison.OrdinalIgnoreCase);

                var cellButton = new Button
                {
                    Content = isVoted ? "●" : "",
                    Style = isVoted ? votedStyle : cellStyle,
                    Tag = $"{row},{col}",
                    Margin = new Thickness(2),
                    IsEnabled = isEditable,
                    IsHitTestVisible = isEditable,
                    Opacity = isEditable ? 1 : (isVoted ? 0.96 : 0.72),
                    ToolTip = isVoted ? $"{voterName} → {targetName}" : null
                };

                if (isEditable)
                {
                    cellButton.Click += VotingMatrixCell_Click;
                }

                Grid.SetRow(cellButton, row + 1);
                Grid.SetColumn(cellButton, col + 1);
                VotingMatrixGrid.Children.Add(cellButton);
            }

        }

        // Bottom row: "ПРОТИВ" totals
        var totalLabel = new TextBlock
        {
            Text = "ПРОТИВ:",
            FontSize = 10.5,
            FontWeight = FontWeights.Bold,
            Foreground = MatrixBrush(0xA9, 0xB9, 0xD7),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 10, 8, 0)
        };
        Grid.SetRow(totalLabel, n + 1);
        Grid.SetColumn(totalLabel, 0);
        VotingMatrixGrid.Children.Add(totalLabel);

        for (var col = 0; col < n; col++)
        {
            var count = voteCounts[col];
            var isMax = count > 0 && count == maxVotes;
            var countCard = CreateVotingMatrixTotalCell(
                count,
                maxVotes,
                isMax,
                tiedAtMax,
                players[col].Equals(predictedName, StringComparison.OrdinalIgnoreCase));
            countCard.ToolTip = count > 0 ? $"{players[col]}: {count} гол." : null;
            Grid.SetRow(countCard, n + 1);
            Grid.SetColumn(countCard, col + 1);
            VotingMatrixGrid.Children.Add(countCard);
        }

        var (filled, total) = GetFilmVoteProgress();
        TxtVotingMatrixStatus.Text = total > 0 ? $"Собрано {filled}/{total} голосов" : "Нет голосов";
        TxtVotingMatrixSubtitle.Text = isEditable
            ? "Оператор отмечает голоса по строкам. По табличкам слева видно, кто уже завершил выбор."
            : _filmVotesAccepted
                ? "Голоса зафиксированы. Матрица показывает лидера по выбыванию и общий расклад."
                : "Матрица переведена в режим просмотра. Следующие шаги запускаются справа.";

        var tiedNames = leaderIndexes.Length > 0
            ? string.Join(", ", leaderIndexes.Select(i => players[i]))
            : string.Empty;
        TxtVotingMatrixSummaryLeader.Text = maxVotes == 0
            ? "—"
            : tiedAtMax
                ? tiedNames
                : players[leaderIndexes[0]];
        TxtVotingMatrixSummaryLeaderMeta.Text = maxVotes == 0
            ? "Голоса ещё не собраны."
            : tiedAtMax
                ? $"Ничья по {maxVotes} голос. против."
                : $"{maxVotes} голос. против.";
        TxtVotingMatrixSummaryPrediction.Text = !string.IsNullOrWhiteSpace(predictedName) ? predictedName : "—";
        TxtVotingMatrixSummaryPredictionMeta.Text = !string.IsNullOrWhiteSpace(predictionReason)
            ? predictionReason
            : "Прогноз обновится после анализа раунда.";
        TxtVotingMatrixSummaryCollection.Text = total > 0 ? $"{filled} / {total}" : "0 / 0";
        TxtVotingMatrixSummaryCollectionMeta.Text = total == 0
            ? "Оператор ещё не отметил ни одного голоса."
            : filled == total
                ? (_filmVotesAccepted ? "Все голоса собраны и зафиксированы." : "Все голоса собраны. Можно фиксировать.")
                : $"Не хватает ещё {total - filled} голосов.";
    }

    private static SolidColorBrush MatrixBrush(byte red, byte green, byte blue, byte alpha = 0xFF)
        => new(Color.FromArgb(alpha, red, green, blue));

    private static Border CreateVotingMatrixDiagonalCell()
    {
        var dash = new TextBlock
        {
            Text = "×",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = MatrixBrush(0x5D, 0x6D, 0x83),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        return new Border
        {
            Background = MatrixBrush(0x0A, 0x11, 0x18),
            BorderBrush = MatrixBrush(0x1A, 0x27, 0x36),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            MinHeight = 34,
            Margin = new Thickness(3),
            Child = dash
        };
    }

    private static Border CreateVotingMatrixAxisCard(
        string playerName,
        AnalyticsRowViewModel? meta,
        bool emphasize,
        bool isTie,
        int voteCount,
        bool hasVote = false,
        bool centered = true)
    {
        const double cardHeight = 60;

        var borderBrush = hasVote && !centered
            ? MatrixBrush(0x57, 0xB9, 0x95)
            : emphasize
            ? (isTie ? MatrixBrush(0xC4, 0x9B, 0x4B) : MatrixBrush(0xC9, 0x5B, 0x5B))
            : MatrixBrush(0x25, 0x35, 0x47);
        var background = hasVote && !centered
            ? MatrixBrush(0x13, 0x23, 0x26)
            : MatrixBrush(0x0F, 0x17, 0x22);

        var labels = new List<(string Text, Brush Foreground)>();
        if (emphasize)
        {
            labels.Add((
                isTie ? $"НИЧЬЯ {voteCount}" : voteCount > 0 ? $"ЛИДЕР {voteCount}" : "СЛАБОЕ",
                isTie ? MatrixBrush(0xE5, 0xC7, 0x82) : voteCount > 0 ? MatrixBrush(0xFF, 0xB0, 0xB0) : MatrixBrush(0xF0, 0xB6, 0xC0)));
        }

        if (meta?.IsPredicted == true)
        {
            labels.Add(("ПРОГНОЗ", MatrixBrush(0x8C, 0xC6, 0xFF)));
        }

        if (meta?.IsStrongest == true)
        {
            labels.Add(("СИЛЬНОЕ", MatrixBrush(0xE4, 0xC0, 0x73)));
        }

        if (meta?.IsWeakest == true && !emphasize)
        {
            labels.Add(("СЛАБОЕ", MatrixBrush(0xE2, 0xA6, 0xB0)));
        }

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });

        var nameBlock = new TextBlock
        {
            Text = playerName,
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = MatrixBrush(0xE1, 0xEA, 0xF8),
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            TextAlignment = centered ? TextAlignment.Center : TextAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = centered ? 84 : 102
        };
        Grid.SetRow(nameBlock, 0);
        layout.Children.Add(nameBlock);

        for (var i = 0; i < 2; i++)
        {
            var hasLabel = i < labels.Count;
            var metaLine = new TextBlock
            {
                Text = hasLabel ? labels[i].Text : " ",
                FontSize = 8.6,
                FontWeight = FontWeights.Bold,
                Foreground = hasLabel ? labels[i].Foreground : Brushes.Transparent,
                HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = centered ? TextAlignment.Center : TextAlignment.Left,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = centered ? 84 : 102
            };
            Grid.SetRow(metaLine, i + 1);
            layout.Children.Add(metaLine);
        }

        return new Border
        {
            Background = background,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            Height = cardHeight,
            Padding = centered ? new Thickness(8, 6, 8, 6) : new Thickness(10, 6, 10, 6),
            Margin = centered ? new Thickness(3, 0, 3, 8) : new Thickness(0, 3, 10, 3),
            Child = layout
        };
    }

    private static Border CreateVotingMatrixTotalCell(
        int count,
        int maxVotes,
        bool isLeader,
        bool isTie,
        bool isPredicted)
    {
        var accent = isLeader
            ? (isTie ? MatrixBrush(0xD2, 0xA7, 0x54) : MatrixBrush(0xE1, 0x64, 0x64))
            : isPredicted
                ? MatrixBrush(0x78, 0xBF, 0xFF)
                : count > 0
                    ? MatrixBrush(0x9E, 0xC8, 0xFF)
                    : MatrixBrush(0x51, 0x6A, 0x82);
        var fillWidth = maxVotes > 0 ? 34.0 * count / maxVotes : 0;
        var track = new Border
        {
            Width = 34,
            Height = 4,
            Background = MatrixBrush(0x12, 0x1B, 0x26),
            CornerRadius = new CornerRadius(3),
            Child = new Border
            {
                Width = fillWidth,
                Height = 4,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = accent,
                CornerRadius = new CornerRadius(3)
            }
        };

        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        stack.Children.Add(new TextBlock
        {
            Text = count > 0 ? count.ToString() : "·",
            FontSize = isLeader ? 15 : 13.5,
            FontWeight = count > 0 ? FontWeights.Bold : FontWeights.Normal,
            Foreground = count > 0 ? accent : MatrixBrush(0x7A, 0x90, 0xAF),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        });
        stack.Children.Add(track);

        return new Border
        {
            Background = MatrixBrush(0x0E, 0x15, 0x1F),
            BorderBrush = count > 0 ? accent : MatrixBrush(0x20, 0x3A, 0x52),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(6, 7, 6, 6),
            Margin = new Thickness(3, 10, 3, 0),
            Child = stack
        };
    }

    private static string ResolveVotingMatrixRoleLabel(AnalyticsRowViewModel? meta)
    {
        if (meta is null)
        {
            return string.Empty;
        }

        if (meta.IsPredicted)
        {
            return "прогноз";
        }

        if (meta.IsWeakest)
        {
            return "слабое";
        }

        if (meta.IsStrongest)
        {
            return "сильное";
        }

        return string.Empty;
    }

    private void VotingMatrixCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag)
        {
            return;
        }

        var parts = tag.Split(',');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var voterIndex) ||
            !int.TryParse(parts[1], out var targetIndex))
        {
            return;
        }

        if (_filmVotesAccepted || _votingMatrixPlayers.Length == 0)
        {
            return;
        }

        if (voterIndex < 0 || voterIndex >= _votingMatrixPlayers.Length ||
            targetIndex < 0 || targetIndex >= _votingMatrixPlayers.Length)
        {
            return;
        }

        var voter = _votingMatrixPlayers[voterIndex];
        var target = _votingMatrixPlayers[targetIndex];

        // Toggle: click same cell clears, click different cell in same row moves
        if (_latestVoteSelections.TryGetValue(voter, out var existing) &&
            existing.Equals(target, StringComparison.OrdinalIgnoreCase))
        {
            _latestVoteSelections.Remove(voter);
        }
        else
        {
            _latestVoteSelections[voter] = target;
        }

        BuildVotingMatrix();
        RefreshDirectorVotingSection();
        BroadcastVotingState();
    }

    // ── Director Panel Voting Handlers ───────────────────────────

    private void BtnDirVoteSting_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState is not (GameState.Voting or GameState.Reveal or GameState.Discussion))
        {
            _engine.TransitionTo(GameState.Voting);
        }

        EnsureVotingSceneStarted();
        _filmVotingStage = Math.Max(_filmVotingStage, 1);
        _audioManager.Play("Assets/Audio/VOTING TRACKS/1_sting4_motor_off.mp3", false, _musicVolume);
        AppendLog("Голосование: ОТБИВКА.");
        RefreshAnalyticsData();
        RefreshDirectorVotingSection();
        BroadcastVotingState();
    }

    private void BtnDirVoteAccept_Click(object sender, RoutedEventArgs e)
    {
        if (TryAcceptVotes())
        {
            _votingTimer.Stop();
            _voteSecondsRemaining = 0;
            _filmVotingStage = Math.Max(_filmVotingStage, 2);
            BuildVotingMatrix();
            RefreshAnalyticsState();
            RefreshDirectorVotingSection();
            BroadcastVotingState();
            AppendLog("Голоса зафиксированы.");
        }
    }

    private void BtnDirVoteMotor_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса.", "VOTE");
            return;
        }

        if (_engine.CurrentState != GameState.Voting)
        {
            return;
        }

        _filmVotingStage = Math.Max(_filmVotingStage, 3);
        _audioManager.Play("Assets/Audio/VOTING TRACKS/2_sting4_motor_on.mp3", false, _musicVolume);
        AppendLog("Голосование: МОТОР.");
        RefreshAnalyticsState();
        RefreshDirectorVotingSection();
        BroadcastVotingState();
    }

    private void BtnDirVoteReveal_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса.", "VOTE");
            return;
        }

        if (_engine.CurrentState is GameState.Discussion or GameState.Elimination)
        {
            return;
        }

        if (_engine.CurrentState != GameState.Reveal)
        {
            _engine.TransitionTo(GameState.Reveal);
        }

        _filmVotingStage = Math.Max(_filmVotingStage, 4);
        _audioManager.Play("Assets/Audio/VOTING TRACKS/3_voting_reveal.mp3", false, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        BroadcastVotingState();
        AppendLog("Голосование: ТАБЛИЧКИ.");
        RefreshAnalyticsState();
        RefreshDirectorVotingSection();
    }

    private void BtnDirVoteDiscussion_Click(object sender, RoutedEventArgs e)
    {
        if (!_filmVotesAccepted)
        {
            ShowFooterWarning("Сначала зафиксируйте голоса.", "VOTE");
            return;
        }

        if (_engine.CurrentState is GameState.Discussion or GameState.Elimination)
        {
            return;
        }

        if (_engine.CurrentState != GameState.Discussion)
        {
            _engine.TransitionTo(GameState.Discussion);
        }

        _filmVotingStage = Math.Max(_filmVotingStage, 5);
        _audioManager.Play("Assets/Audio/VOTING TRACKS/4_voting_discussion.mp3", true, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        BroadcastVotingState();
        AppendLog("Голосование: ОБСУЖДЕНИЕ.");
        RefreshAnalyticsState();
        RefreshDirectorVotingSection();
    }

    private void BtnDirEliminate_Click(object sender, RoutedEventArgs e) => BtnEliminate_Click(sender, e);

    private void BtnDirNextRound_Click(object sender, RoutedEventArgs e)
    {
        if (!TryCloseRoundBlock())
        {
            return;
        }
    }

    private void RefreshDirectorVotingSection()
    {
        if (_engine.CurrentState is not (GameState.Voting or GameState.Reveal or GameState.Discussion or GameState.Elimination))
        {
            DirVoteProgressPanel.Visibility = Visibility.Collapsed;
            DirEliminationPanel.Visibility = Visibility.Collapsed;
            return;
        }

        var (filled, total) = GetFilmVoteProgress();
        var stage = GetFilmVotingDisplayStage();

        // Progress panel
        TxtDirVoteProgress.Text = total > 0
            ? $"Заполнено {filled}/{total} голосов"
            : "Игроки ещё не определены.";

        var allFilled = filled >= total && total > 0;
        BtnDirVoteAccept.Content = _filmVotesAccepted ? "ЗАФИКСИРОВАНО" : "ЗАФИКСИРОВАТЬ";
        BtnDirVoteAccept.Style = (Style)FindResource(_filmVotesAccepted ? "SetupConfirmedButton" : "VotingConfirmButton");
        BtnDirVoteAccept.IsEnabled = !_filmVotesAccepted && allFilled;
        BtnDirVoteAccept.IsHitTestVisible = !_filmVotesAccepted;
        BtnDirVoteAccept.Opacity = _filmVotesAccepted ? 0.94 : (allFilled ? 1 : 0.86);
        DirVoteProgressPanel.Visibility = Visibility.Visible;

        // Stepper button styles
        var stingActiveStyle = (Style)FindResource("FilmStepperStepCueActiveStyle");
        var motorActiveStyle = (Style)FindResource("FilmStepperStepMotorActiveStyle");
        var revealActiveStyle = (Style)FindResource("FilmStepperStepRevealActiveStyle");
        var discussionActiveStyle = (Style)FindResource("FilmStepperStepDiscussionActiveStyle");
        var completedStyle = (Style)FindResource("FilmStepperStepCompletedStyle");
        var pendingStyle = (Style)FindResource("FilmStepperStepPendingStyle");
        var defaultStyle = (Style)FindResource("FilmStepperStepStyle");

        BtnDirVoteSting.Style = stage >= 2 ? completedStyle : stage >= 1 ? stingActiveStyle : defaultStyle;
        BtnDirVoteSting.IsHitTestVisible = stage < 2;
        BtnDirVoteSting.Opacity = stage >= 2 ? 0.9 : 1;

        BtnDirVoteMotor.Style = stage >= 3 ? completedStyle : stage >= 2 ? motorActiveStyle : pendingStyle;
        BtnDirVoteMotor.IsHitTestVisible = _filmVotesAccepted && stage == 2;
        BtnDirVoteMotor.Opacity = stage >= 3 ? 0.9 : 1;

        BtnDirVoteReveal.Style = stage >= 4 ? completedStyle : stage >= 3 ? revealActiveStyle : pendingStyle;
        BtnDirVoteReveal.IsHitTestVisible = _filmVotesAccepted && stage == 3;
        BtnDirVoteReveal.Opacity = stage >= 4 ? 0.9 : 1;

        var discussionDone = _engine.CurrentState is GameState.Discussion or GameState.Elimination;
        BtnDirVoteDiscussion.Style = discussionDone
            ? _engine.CurrentState == GameState.Elimination ? completedStyle : discussionActiveStyle
            : stage >= 4 ? discussionActiveStyle : pendingStyle;
        BtnDirVoteDiscussion.IsHitTestVisible = _filmVotesAccepted && stage >= 4 && !discussionDone;
        BtnDirVoteDiscussion.Opacity = discussionDone && _engine.CurrentState == GameState.Elimination ? 0.9 : 1;

        // Elimination panel
        var showElimination = _filmVotesAccepted && stage >= 5 &&
            _engine.CurrentState is GameState.Discussion or GameState.Elimination;
        DirEliminationPanel.Visibility = showElimination ? Visibility.Visible : Visibility.Collapsed;

        if (showElimination)
        {
            TxtDirEliminationName.Text = ResolveFilmEliminationDisplayName();
            var canEliminate = _engine.CurrentState == GameState.Discussion &&
                               !string.IsNullOrWhiteSpace(GetSelectedEliminationPlayer());
            var eliminated = _engine.CurrentState == GameState.Elimination;

            BtnDirEliminate.Visibility = eliminated ? Visibility.Collapsed : Visibility.Visible;
            BtnDirEliminate.IsEnabled = canEliminate;
            BtnDirEliminate.IsHitTestVisible = canEliminate;
            BtnDirEliminate.Opacity = canEliminate ? 1 : 0.86;

            BtnDirNextRound.Visibility = eliminated ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
