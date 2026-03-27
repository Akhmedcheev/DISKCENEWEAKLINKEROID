using WeakestLink.Core;
using WeakestLink.Core.Models;

namespace WeakestLink.Tests;

public sealed class GameEngineTests
{
    [Fact]
    public void TransitionTo_InvalidState_Throws()
    {
        var engine = new GameEngine();

        var exception = Assert.Throws<InvalidOperationException>(() => engine.TransitionTo(GameState.Playing));

        Assert.Contains("Недопустимый переход", exception.Message);
    }

    [Fact]
    public void CorrectAnswer_FullChain_AutoBanksTopPrizeAndResetsChain()
    {
        var engine = CreateEngineWithPlayingRound();

        foreach (var _ in Enumerable.Range(1, 8))
        {
            engine.CorrectAnswer();
        }

        Assert.Equal(50000, engine.RoundBank);
        Assert.Equal(0, engine.CurrentChainIndex);
    }

    [Fact]
    public void WrongAnswer_BurnsCurrentChainAndMovesTurn()
    {
        var engine = CreateEngineWithPlayingRound();

        engine.CorrectAnswer();
        engine.CorrectAnswer();
        var beforePlayer = engine.CurrentPlayer;

        engine.WrongAnswer();

        Assert.Equal(2000, engine.RoundBurned);
        Assert.Equal(0, engine.CurrentChainIndex);
        Assert.NotEqual(beforePlayer, engine.CurrentPlayer);
    }

    [Fact]
    public void Pass_IsHandledAsWrongAnswer()
    {
        var engine = CreateEngineWithPlayingRound();

        engine.CorrectAnswer();
        engine.CorrectAnswer();
        var beforePlayer = engine.CurrentPlayer;

        engine.Pass();

        var stats = engine.GetStatsForRound("Вера", engine.CurrentRound);
        Assert.Equal(2000, engine.RoundBurned);
        Assert.Equal(0, engine.CurrentChainIndex);
        Assert.Equal(1, stats.IncorrectAnswers);
        Assert.Equal(0, stats.Passes);
        Assert.NotEqual(beforePlayer, engine.CurrentPlayer);
    }

    [Fact]
    public void Bank_AddsMoneyAndKeepsCurrentPlayer()
    {
        var engine = CreateEngineWithPlayingRound();
        engine.CorrectAnswer();
        engine.CorrectAnswer();
        var currentPlayer = engine.CurrentPlayer;

        engine.Bank();

        Assert.Equal(2000, engine.RoundBank);
        Assert.Equal(0, engine.CurrentChainIndex);
        Assert.Equal(currentPlayer, engine.CurrentPlayer);
    }

    [Fact]
    public void ApplyRoundBankToTotal_DoublesWhenTwoPlayersRemain()
    {
        var engine = CreateEngineWithPlayingRound();

        foreach (var _ in Enumerable.Range(1, 2))
        {
            engine.EliminatePlayer(engine.ActivePlayers[^1]);
        }

        engine.CorrectAnswer();
        engine.CorrectAnswer();
        engine.Bank();

        var applied = engine.ApplyRoundBankToTotal();

        Assert.Equal(4000, applied);
        Assert.Equal(4000, engine.TotalBank);
    }

    [Fact]
    public void CompleteRound_TransitionsToRoundSummary_AndAddsBankToTotal()
    {
        var engine = CreateEngineWithPlayingRound();
        engine.CorrectAnswer();
        engine.CorrectAnswer();
        engine.Bank();

        engine.CompleteRound(95);

        Assert.Equal(GameState.RoundSummary, engine.CurrentState);
        Assert.Equal(2000, engine.SavedRoundBank);
        Assert.Equal(2000, engine.TotalBank);
        Assert.Equal(95, engine.LastRoundDurationSeconds);
    }

    [Fact]
    public void FinalDuel_StopsEarlyWhenLeadBecomesUnreachable()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Анна", "Борис"]);
        engine.SetLastStrongestLink("Анна");
        engine.StartFinalDuel();

        string? winner = null;
        engine.FinalDuelEnded += (_, args) => winner = args.WinnerName;

        engine.SubmitFinalDuelAnswer(true);   // A: 1
        engine.SubmitFinalDuelAnswer(false);  // B: 0
        engine.SubmitFinalDuelAnswer(true);   // A: 2
        engine.SubmitFinalDuelAnswer(false);  // B: 0
        engine.SubmitFinalDuelAnswer(true);   // A: 3
        engine.SubmitFinalDuelAnswer(false);  // B: 0, unreachable now

        Assert.Equal("Анна", winner);
        Assert.Equal(GameState.Idle, engine.CurrentState);
    }

    [Fact]
    public void StartFinalDuel_UsesSelectedStartingPlayer()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Анна", "Борис"]);

        engine.StartFinalDuel("Борис");

        Assert.Equal("Борис", engine.FinalDuelCurrentPlayer);
    }

    [Fact]
    public void FinalDuel_EntersSuddenDeathAndResolvesWinner()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Анна", "Борис"]);
        engine.StartFinalDuel();

        string? winner = null;
        engine.FinalDuelEnded += (_, args) => winner = args.WinnerName;

        foreach (var isCorrect in new[] { true, true, false, false, true, true, false, false, true, true })
        {
            engine.SubmitFinalDuelAnswer(isCorrect);
        }

        Assert.True(engine.IsSuddenDeath);

        engine.SubmitFinalDuelAnswer(true);
        engine.SubmitFinalDuelAnswer(false);

        Assert.Equal("Анна", winner);
    }

    [Fact]
    public void ApplyPreset_UsesConfiguredChainAndFinalMultiplier()
    {
        var engine = CreateEngineWithPlayingRound();
        engine.ApplyPreset(new GamePreset
        {
            Name = "Тестовый",
            BankChainRaw = "1000,3000,9000",
            RoundSeconds = 180,
            FinalMultiplier = 3
        });

        Assert.Equal(new[] { 1000, 3000, 9000 }, engine.BankChain);
        Assert.Equal(180, engine.BaseRoundSeconds);
        Assert.Equal(3, engine.FinalMultiplier);

        foreach (var _ in Enumerable.Range(1, 2))
        {
            engine.EliminatePlayer(engine.ActivePlayers[^1]);
        }

        engine.CorrectAnswer();
        engine.CorrectAnswer();
        engine.Bank();

        var applied = engine.ApplyRoundBankToTotal();

        Assert.Equal(9000, applied);
        Assert.Equal(9000, engine.TotalBank);
    }

    [Fact]
    public void SeedDebugSession_PreparesLateGameStateForPrefinalStart()
    {
        var engine = new GameEngine();
        var previousRoundStats = new Dictionary<string, PlayerStats>(StringComparer.OrdinalIgnoreCase)
        {
            ["Дарья"] = new()
            {
                CorrectAnswers = 6,
                IncorrectAnswers = 1,
                BankedMoney = 24000,
                BankPressCount = 2
            },
            ["Михаил"] = new()
            {
                CorrectAnswers = 4,
                IncorrectAnswers = 2,
                BankedMoney = 12000,
                BankPressCount = 1
            }
        };

        engine.SeedDebugSession(["Дарья", "Михаил"], 6, 186000, previousRoundStats, "Дарья");

        Assert.Equal(6, engine.CurrentRound);
        Assert.Equal(186000, engine.TotalBank);
        Assert.Equal("Дарья", engine.LastStrongestLinkName);
        Assert.Equal(6, engine.GetStatsForRound("Дарья", 6).CorrectAnswers);

        engine.PrepareNewRound();

        Assert.Equal(7, engine.CurrentRound);
        Assert.Equal(GameState.RoundReady, engine.CurrentState);
        Assert.Equal("Дарья", engine.CurrentPlayer);
    }

    private static GameEngine CreateEngineWithPlayingRound()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Анна", "Борис", "Вера", "Глеб"]);
        engine.PrepareNewRound();
        engine.TransitionTo(GameState.Playing);
        return engine;
    }
}
