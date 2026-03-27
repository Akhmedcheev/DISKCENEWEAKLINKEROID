using System.Windows;
using WeakestLink.Core;
using WeakestLink.Core.Models;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    // These round beds share the same measured intro, so a single offset keeps the
    // first visual timer beat aligned with the first audible metronome accent.
    private static readonly IReadOnlyDictionary<int, int> MetronomeOffsetMs = new Dictionary<int, int>
    {
        [1] = 505,
        [2] = 505,
        [3] = 505,
        [4] = 505,
        [5] = 505,
        [6] = 505,
        [7] = 505
    };

    private bool IsPrefinalRound =>
        _engine.CurrentRound == PrefinalRoundNumber &&
        _engine.ActivePlayers.Count == 2;

    private bool IsFinalTransitionPending => _awaitingFinalTransition || _isFinalPreparationActive;

    private bool CanPrepareRoundNow() =>
        _sessionStarted &&
        !_awaitingFinalTransition &&
        !_isFinalPreparationActive &&
        OperatorRoundFlowRules.CanPrepareRound(_engine.CurrentState);

    private IReadOnlyList<string> GetFinalTransitionPlayers()
    {
        var finalists = _engine.Finalists.ToArray();
        if (finalists.Length == 2)
        {
            return finalists;
        }

        return _engine.ActivePlayers.Take(2).ToArray();
    }

    private string? ResolveStrongestLinkForFinalSelection()
    {
        var finalists = GetFinalTransitionPlayers();
        if (finalists.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_engine.LastStrongestLinkName))
        {
            var strongestLink = finalists.FirstOrDefault(name =>
                name.Equals(_engine.LastStrongestLinkName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(strongestLink))
            {
                return strongestLink;
            }
        }

        return finalists[0];
    }

    private string? ResolvePreferredFinalStarter()
    {
        var finalists = GetFinalTransitionPlayers();
        if (finalists.Count != 2)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_selectedFinalStarter))
        {
            var selectedStarter = finalists.FirstOrDefault(name =>
                name.Equals(_selectedFinalStarter, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(selectedStarter))
            {
                return selectedStarter;
            }
        }

        return ResolveStrongestLinkForFinalSelection() ?? finalists[0];
    }

    private int ResolvePrefinalAppliedBankAmount()
    {
        var multiplier = _engine.ActivePlayers.Count == 2 && _engine.FinalMultiplier > 1
            ? _engine.FinalMultiplier
            : 1;
        return _engine.SavedRoundBank * multiplier;
    }

    private bool TryLeaveFinalWinnerSummary()
    {
        if (!_completedSessionReportExported &&
            ObsidianMessageBox.Confirm(
                this,
                "Сохранить HTML-рапорт по завершённой игре перед возвратом в Setup?",
                "Рапорт игры",
                "Сохранить",
                "Пропустить") &&
            !TryExportCompletedSessionReportCore(ExportCompletedSessionReportHtml, "HTML"))
        {
            return false;
        }

        _isFinalWinnerSummaryActive = false;
        RestoreDefaultSetupAfterCompletedSession();
        AppendLog("Сессия завершена. Возврат к обычному экрану набора состава.");
        RefreshChrome();
        RefreshPlayState();
        OpenView("Setup");
        return true;
    }

    private void ActivateFinalTransitionAfterPrefinal(bool summaryBedAlreadyStarted)
    {
        _awaitingFinalTransition = true;
        _isFinalPreparationActive = false;
        _isUpcomingRoundPrepOverlayDismissed = true;
        _selectedFinalStarter = null;
        _currentQuestion = null;
        _lastFinalQuestionText = null;
        _lastFinalAnswerText = null;

        if (!summaryBedAlreadyStarted)
        {
            _audioManager.StartBedWithFadeIn("Assets/Audio/general_bed.mp3", 2.0, _musicVolume);
        }

        if (_engine.CurrentState == GameState.RoundSummary)
        {
            _engine.TransitionTo(GameState.Idle);
        }

        Broadcast($"{GameCommands.ClearQuestion}");
        BroadcastPrefinalRoundHostMessage();
        RefreshPlayState();
        RefreshChrome();
        OpenView("Play");
        AppendLog($"Префинал завершён: в общий банк добавлено {FormatCurrency(ResolvePrefinalAppliedBankAmount())}.");
    }

    private void BroadcastPrefinalRoundHostMessage()
    {
        var roundBank = _engine.SavedRoundBank;
        var appliedBank = ResolvePrefinalAppliedBankAmount();
        Broadcast(
            $"{GameCommands.HostMessage}|В этом раунде вы заработали {FormatHostMoney(roundBank)}. " +
            $"Мы удваиваем эту сумму и отправляем в общий банк {FormatHostMoney(appliedBank)}. " +
            "Впереди финальная дуэль.");
    }

    private void BroadcastFinalPreparationHostMessage()
    {
        var strongestLink = ResolveStrongestLinkForFinalSelection();
        var finalSelectionRule = string.IsNullOrWhiteSpace(strongestLink)
            ? "Как сильное звено прошлого раунда, вы выбираете, кто будет первым отвечать на вопросы."
            : $"{strongestLink}, как сильное звено прошлого раунда, вы выбираете, кто будет первым отвечать на вопросы.";

        Broadcast(
            $"{GameCommands.HostMessage}|Сейчас вам придётся играть друг против друга. " +
            $"Вы по очереди ответите на 5 пар вопросов. На кону {FormatHostMoney(_engine.TotalBank)}. " +
            finalSelectionRule);
    }

    private static string FormatHostMoney(int amount) =>
        $"{amount:N0} рублей".Replace(",", " ");

    private void BeginFinalPreparation()
    {
        var finalists = GetFinalTransitionPlayers();
        if (finalists.Count != 2)
        {
            ShowFooterWarning("Для подготовки финала нужны два финалиста.", "ФИНАЛ");
            return;
        }

        _awaitingFinalTransition = false;
        _isFinalPreparationActive = true;
        _isUpcomingRoundPrepOverlayDismissed = true;
        _selectedFinalStarter = null;
        _audioManager.Play("Assets/Audio/final_round_prestart.mp3", false, _musicVolume);
        BroadcastFinalPreparationHostMessage();
        RefreshPlayState();
        RefreshChrome();
        OpenView("Play");
        AppendLog($"Открыта подготовка финальной дуэли: {finalists[0]} vs {finalists[1]}.");
    }

    private void BtnReadyRound_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        if (IsFinalTransitionPending)
        {
            ShowFooterWarning("Сначала завершите переход к финалу.", "ФИНАЛ");
            return;
        }

        if (!CanPrepareRoundNow())
        {
            AppendLog($"Ready проигнорирован: состояние {_engine.CurrentState}.");
            return;
        }

        PrepareRound();
    }

    private void PrepareRound()
    {
        if (_engine.CurrentState == GameState.FinalDuel || IsFinalTransitionPending)
        {
            return;
        }

        _isUpcomingRoundPrepOverlayDismissed = true;
        CancelPendingRoundStart();
        CancelPostEliminationBankTimer();
        _roundTimer.Stop();
        ResetFilmVotingFlow();
        _latestVoteCounts.Clear();
        _analyticsSnapshot = null;
        Broadcast($"{GameCommands.ClearElimination}");

        var shouldCreateRound =
            _engine.CurrentRound == 0 ||
            _engine.CurrentState == GameState.Elimination ||
            (_engine.CurrentState == GameState.Idle && _sessionStarted);

        if (shouldCreateRound)
        {
            _engine.PrepareNewRound();
        }
        else
        {
            _engine.TransitionTo(GameState.RoundReady);
        }

        _roundTotalSeconds = _engine.GetRoundDuration();
        _roundSecondsRemaining = _roundTotalSeconds;
        LoadNextQuestion(false);
        _audioManager.Play("Assets/Audio/playgame_with_general_bed.mp3", true, _musicVolume);

        // Автоматически переключить ТВ-оверлей на графику раунда (цепочка + таймер)
        _broadcastForceRoundGraphics = true;
        _broadcastShowBankOverlay = false;
        _broadcastForceDuelOverlay = false;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();

        RefreshPlayState();
        RefreshChrome();
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.UpdateTimer}|{_roundSecondsRemaining}");
        Broadcast($"{GameCommands.CurrentPlayer}|{_engine.CurrentPlayer}");
        SyncBroadcastWindow();
        OpenView("Play");
    }

    private async void BtnStartClock_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState != GameState.RoundReady)
        {
            return;
        }

        CancelPendingRoundStart();
        _roundTimer.Stop();
        _audioManager.Play(ResolveRoundBedTrack(_engine.CurrentRound), false, _musicVolume);
        _engine.TransitionTo(GameState.Playing);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.HostMessage}|CLEAR");
        RefreshChrome();
        RefreshPlayState();
        OpenView("Play");

        var delayCts = BeginPendingRoundStart();
        try
        {
            var offsetMs = ResolveRoundMetronomeOffsetMs(_engine.CurrentRound);
            if (offsetMs > 0)
            {
                await Task.Delay(offsetMs, delayCts.Token);
            }

            if (delayCts.IsCancellationRequested || _engine.CurrentState != GameState.Playing)
            {
                return;
            }

            _roundTimer.Start();
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            CompletePendingRoundStart(delayCts);
        }
    }

    private void BtnCorrect_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState == GameState.FinalDuel)
        {
            HandleFinalDuelAnswer(true);
            return;
        }

        if (_engine.CurrentState != GameState.Playing)
        {
            return;
        }

        _engine.CorrectAnswer();
        if (_soundEvents) _audioManager.PlaySfx("Assets/Audio/correct.mp3", _sfxVolume);
        Broadcast($"{GameCommands.AnswerResult}|CORRECT");
        AfterRegularTurn();
    }

    private void BtnWrong_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState == GameState.FinalDuel)
        {
            HandleFinalDuelAnswer(false);
            return;
        }

        if (_engine.CurrentState != GameState.Playing)
        {
            return;
        }

        _engine.WrongAnswer();
        if (_soundEvents) _audioManager.PlaySfx("Assets/Audio/wrong.mp3", _sfxVolume);
        Broadcast($"{GameCommands.AnswerResult}|WRONG");
        AfterRegularTurn();
    }

    private void BtnPass_Click(object sender, RoutedEventArgs e)
    {
        BtnWrong_Click(sender, e);
    }

    private void BtnBank_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState != GameState.Playing)
        {
            return;
        }

        _engine.Bank();
        if (_soundEvents) _audioManager.PlaySfx("Assets/Audio/bank.mp3", _sfxVolume);
        Broadcast($"{GameCommands.UpdateBank}|{_engine.CurrentChainIndex}|{_engine.RoundBank}");
        RefreshPlayState();
        RefreshChrome();
    }

    private void BtnEndRound_Click(object sender, RoutedEventArgs e)
    {
        if (!TryCloseRoundBlock())
        {
            return;
        }
    }

    private void AfterRegularTurn()
    {
        if (_engine.CurrentState == GameState.Playing)
        {
            LoadNextQuestion(false);
        }

        Broadcast($"{GameCommands.UpdateBank}|{_engine.CurrentChainIndex}|{_engine.RoundBank}");
        Broadcast($"{GameCommands.CurrentPlayer}|{_engine.CurrentPlayer}");
        RefreshPlayState();
        RefreshChrome();
    }

    private void CompleteRoundAndShowSummary(bool startSummaryBed = false)
    {
        CancelPendingRoundStart();
        _roundTimer.Stop();
        if (startSummaryBed)
        {
            _audioManager.StartBedWithFadeIn("Assets/Audio/general_bed.mp3", 2.0, _musicVolume);
        }

        _engine.CompleteRound(_roundTotalSeconds - _roundSecondsRemaining);
        _analyticsSnapshot = _statsAnalyzer.AnalyzeCurrentRound();
        _engine.SetLastStrongestLink(_analyticsSnapshot.StrongestLink);
        RefreshAnalyticsData();

        if (IsPrefinalRound)
        {
            ActivateFinalTransitionAfterPrefinal(startSummaryBed);
            return;
        }

        RefreshPlayState();
        OpenView("Play");
        RefreshChrome();
    }

    private void ContinueFromRoundSummary()
    {
        if (!OperatorRoundFlowRules.CanContinueFromRoundSummary(_engine.CurrentState))
        {
            return;
        }

        _engine.TransitionTo(GameState.Voting);
        OpenFilmVoting();
        RefreshAnalyticsData();
        OpenView("Analytics");
        RefreshChrome();
    }

    private bool TryCloseRoundBlock()
    {
        if (!EnsureSessionStarted() || !OperatorRoundFlowRules.CanCloseRoundBlock(_engine.CurrentState))
        {
            return false;
        }

        CancelPendingRoundStart();
        _roundTimer.Stop();
        _votingTimer.Stop();
        ResetFilmVotingFlow();
        Broadcast($"{GameCommands.ClearElimination}");
        _engine.TransitionTo(GameState.Idle);
        _isUpcomingRoundPrepOverlayDismissed = false;
        _currentQuestion = null;

        // Сбросить force-флаги — чистый зелёный экран до автопоказа банка (30 сек) или ручной кнопки
        _broadcastForceRoundGraphics = false;
        _broadcastForceDuelOverlay = false;
        ApplyBroadcastGraphicsSettings();
        RefreshBroadcastGraphicsControls();

        RefreshSetupState();
        RefreshPlayState();
        RefreshAnalyticsState();
        RefreshChrome();
        OpenView("Play");
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        AppendLog(_engine.ActivePlayers.Count == 2 && _engine.CurrentRound == PrefinalRoundNumber - 1
            ? "Игровой блок закрыт. Доступен Ready для префинального 7-го раунда."
            : "Игровой блок закрыт. Доступен Ready для подготовки следующего раунда.");
        return true;
    }

    private void BtnTransitionAction_Click(object sender, RoutedEventArgs e)
    {
        if (_isFinalWinnerSummaryActive)
        {
            TryLeaveFinalWinnerSummary();
            return;
        }

        if (_sessionStarted &&
            _engine.CurrentState == GameState.Idle &&
            !_awaitingFinalTransition &&
            !_isFinalPreparationActive)
        {
            _isUpcomingRoundPrepOverlayDismissed = true;
            RefreshPlayState();
            RefreshChrome();
            OpenView("Play");
            return;
        }

        if (_awaitingFinalTransition)
        {
            BeginFinalPreparation();
            return;
        }

        ContinueFromRoundSummary();
    }

    private void BtnToFinal_Click(object sender, RoutedEventArgs e)
    {
        if (!_awaitingFinalTransition)
        {
            return;
        }

        BeginFinalPreparation();
    }

    private void BtnApplyDuel_Click(object sender, RoutedEventArgs e)
    {
        if (!_isFinalPreparationActive)
        {
            return;
        }

        var startingPlayer = _selectedFinalStarter;
        if (string.IsNullOrWhiteSpace(startingPlayer))
        {
            ShowFooterWarning("Выберите игрока, который начнёт финальную дуэль.", "ФИНАЛ");
            return;
        }

        StartFinalDuelFlow(startingPlayer);
    }

    private void LoadNextQuestion(bool isFinalDuel)
    {
        _currentQuestion = isFinalDuel
            ? _questionProvider.GetRandomFinalQuestion()
            : _questionProvider.GetRandomQuestion(_engine.CurrentRound);

        _questionNumber++;
        RefreshPlayState();
        RefreshChrome();
        Broadcast($"{GameCommands.Question}|{EscapePipe(_currentQuestion.Text)}|{EscapePipe(_currentQuestion.Answer)}|{_questionNumber}");
    }

    private static string EscapePipe(string value) => value.Replace("|", "/");

    private void RoundTimer_Tick(object? sender, EventArgs e)
    {
        if (_roundSecondsRemaining <= 0)
        {
            return;
        }

        _roundSecondsRemaining--;
        Broadcast($"{GameCommands.UpdateTimer}|{_roundSecondsRemaining}");
        RefreshPlayState();

        if (_roundSecondsRemaining <= 0)
        {
            CompleteRoundAndShowSummary(startSummaryBed: true);
        }
    }

    private void StartFinalDuelFlow(string? startingPlayer = null)
    {
        var finalists = GetFinalTransitionPlayers();
        if (finalists.Count != 2)
        {
            return;
        }

        CancelPendingRoundStart();
        _roundTimer.Stop();
        _votingTimer.Stop();
        ResetFilmVotingFlow();
        Broadcast($"{GameCommands.ClearElimination}");
        Broadcast($"{GameCommands.HostMessage}|CLEAR");
        _awaitingFinalTransition = false;
        _isFinalPreparationActive = false;
        _selectedFinalStarter = startingPlayer ?? ResolvePreferredFinalStarter();
        _lastFinalQuestionText = null;
        _lastFinalAnswerText = null;
        _engine.StartFinalDuel(_selectedFinalStarter);
        _questionProvider.ResetSession();
        _audioManager.Play("Assets/Audio/final_round_start.mp3", false, _musicVolume);
        LoadNextQuestion(true);
        RefreshPlayState();
        RefreshChrome();
        OpenView("Play");
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.CurrentPlayer}|{_engine.FinalDuelCurrentPlayer}");
        Broadcast($"{GameCommands.FinalShow}|{finalists[0]}|{finalists[1]}");
        BroadcastDuelUpdate();
        AppendLog($"Финальная дуэль: {finalists[0]} vs {finalists[1]} (начинает {_engine.FinalDuelCurrentPlayer}).");
    }

    private void HandleFinalDuelAnswer(bool isCorrect)
    {
        if (_engine.CurrentState != GameState.FinalDuel)
        {
            return;
        }

        var wasSuddenDeath = _engine.IsSuddenDeath;
        _engine.SubmitFinalDuelAnswer(isCorrect);
        BroadcastDuelUpdate();

        if (!wasSuddenDeath && _engine.IsSuddenDeath && _engine.CurrentState == GameState.FinalDuel)
        {
            _audioManager.Play("Assets/Audio/sudden_death_bed.mp3", false, _musicVolume);
            Broadcast(
                $"{GameCommands.HostMessage}|Счёт равный. Мы продолжаем до первого проигрыша. " +
                "Один ошибается, а верный ответ соперника сразу приносит победу.");
            AppendLog("Финальная дуэль перешла в режим sudden death.");
        }

        if (_engine.CurrentState == GameState.FinalDuel)
        {
            LoadNextQuestion(true);
            Broadcast($"{GameCommands.CurrentPlayer}|{_engine.FinalDuelCurrentPlayer}");
        }

        RefreshPlayState();
        RefreshChrome();
    }

    private void BroadcastDuelUpdate()
    {
        var finalists = _engine.Finalists.ToList();
        if (finalists.Count != 2)
        {
            return;
        }

        var scoreOne = SerializeDuelScore(_engine.GetFinalDuelResults(finalists[0]));
        var scoreTwo = SerializeDuelScore(_engine.GetFinalDuelResults(finalists[1]));
        Broadcast($"{GameCommands.DuelUpdate}|{finalists[0]}|{finalists[1]}|{scoreOne}|{scoreTwo}");
    }

    private static string SerializeDuelScore(IReadOnlyList<bool?> values) =>
        string.Join(",", values.Select(value => value switch
        {
            true => "1",
            false => "0",
            _ => string.Empty
        }));

    private CancellationTokenSource BeginPendingRoundStart()
    {
        CancelPendingRoundStart();
        _roundStartDelayCts = new CancellationTokenSource();
        return _roundStartDelayCts;
    }

    private void CompletePendingRoundStart(CancellationTokenSource delayCts)
    {
        if (!ReferenceEquals(_roundStartDelayCts, delayCts))
        {
            return;
        }

        _roundStartDelayCts = null;
        delayCts.Dispose();
    }

    private void CancelPendingRoundStart()
    {
        if (_roundStartDelayCts is null)
        {
            return;
        }

        _roundStartDelayCts.Cancel();
        _roundStartDelayCts.Dispose();
        _roundStartDelayCts = null;
    }

    private static int ResolveRoundMetronomeOffsetMs(int round) =>
        MetronomeOffsetMs.TryGetValue(round, out var offsetMs) ? offsetMs : 0;

    private static string ResolveRoundBedTrack(int round) => round switch
    {
        1 => "Assets/Audio/Round_bed_(230).mp3",
        2 => "Assets/Audio/Round_bed_(220).mp3",
        3 => "Assets/Audio/Round_bed_(210).mp3",
        4 => "Assets/Audio/Round_bed_(200).mp3",
        5 => "Assets/Audio/Round_bed_(150).mp3",
        6 => "Assets/Audio/Round_bed_(140).mp3",
        7 => "Assets/Audio/Round_bed_(130).mp3",
        _ => "Assets/Audio/Round_bed_(130).mp3"
    };
}
