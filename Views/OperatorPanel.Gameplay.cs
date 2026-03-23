using System.Windows;
using WeakestLink.Core;
using WeakestLink.Core.Models;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void BtnReadyRound_Click(object sender, RoutedEventArgs e)
    {
        if (!EnsureSessionStarted())
        {
            return;
        }

        PrepareRound();
    }

    private void PrepareRound()
    {
        if (_engine.CurrentState == GameState.FinalDuel)
        {
            return;
        }

        _latestVoteCounts.Clear();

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
        RefreshPlayState();
        RefreshChrome();
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.UpdateTimer}|{_roundSecondsRemaining}");
        Broadcast($"{GameCommands.CurrentPlayer}|{_engine.CurrentPlayer}");
        OpenView("Play");
    }

    private void BtnStartClock_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.CurrentState != GameState.RoundReady)
        {
            return;
        }

        _engine.TransitionTo(GameState.Playing);
        _roundTimer.Start();
        _audioManager.Play("Assets/Audio/playgame_with_general_bed.mp3", true, _musicVolume);
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.HostMessage}|CLEAR");
        RefreshChrome();
        RefreshPlayState();
        OpenView("Play");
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
        if (_engine.CurrentState != GameState.Playing)
        {
            return;
        }

        CompleteRoundAndOpenAnalytics();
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

    private void CompleteRoundAndOpenAnalytics()
    {
        _roundTimer.Stop();
        _engine.CompleteRound(_roundTotalSeconds - _roundSecondsRemaining);
        _analyticsSnapshot = _statsAnalyzer.AnalyzeCurrentRound();
        _engine.SetLastStrongestLink(_analyticsSnapshot.StrongestLink);
        _engine.TransitionTo(GameState.Voting);
        RefreshAnalyticsData();
        OpenView("Analytics");
        RefreshChrome();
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
            CompleteRoundAndOpenAnalytics();
        }
    }

    private void StartFinalDuelFlow()
    {
        _engine.StartFinalDuel();
        _questionProvider.ResetSession();
        _audioManager.Play("Assets/Audio/final_duel_start.mp3", false, _musicVolume);
        LoadNextQuestion(true);
        RefreshPlayState();
        RefreshChrome();
        OpenView("Play");
        Broadcast($"{GameCommands.State}|{_engine.CurrentState}");
        Broadcast($"{GameCommands.CurrentPlayer}|{_engine.FinalDuelCurrentPlayer}");
        BroadcastDuelUpdate();
        AppendLog($"Финальная дуэль: {_engine.Finalists[0]} vs {_engine.Finalists[1]}");
    }

    private void HandleFinalDuelAnswer(bool isCorrect)
    {
        if (_engine.CurrentState != GameState.FinalDuel)
        {
            return;
        }

        _engine.SubmitFinalDuelAnswer(isCorrect);
        BroadcastDuelUpdate();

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
}
