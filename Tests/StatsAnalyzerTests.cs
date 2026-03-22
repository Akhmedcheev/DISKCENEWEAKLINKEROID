using WeakestLink.Core;
using WeakestLink.Core.Analytics;

namespace WeakestLink.Tests;

public sealed class StatsAnalyzerTests
{
    [Fact]
    public void AnalyzeCurrentRound_FindsStrongestWeakestAndPanicBanker()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Борис", "Вера", "Гена"]);
        engine.PrepareNewRound();
        engine.TransitionTo(GameState.Playing);

        engine.CorrectAnswer(); // Борис
        engine.CorrectAnswer(); // Вера
        engine.Bank();          // Гена banks 2000
        engine.WrongAnswer();   // Гена wrong
        engine.CorrectAnswer(); // Борис again

        var analyzer = new StatsAnalyzer(engine);
        var snapshot = analyzer.AnalyzeCurrentRound();

        Assert.Equal("Борис", snapshot.StrongestLink);
        Assert.Equal("Гена", snapshot.WeakestLink);
        Assert.Equal("Гена", snapshot.PanicBanker);
    }

    [Fact]
    public void AnalyzeCurrentRound_ProtectsPlayerWithCorrectAndNoMistakes()
    {
        var engine = new GameEngine();
        engine.InitializeSession(["Анна", "Борис", "Вера"]);
        engine.PrepareNewRound();
        engine.TransitionTo(GameState.Playing);

        engine.CorrectAnswer(); // Анна safe
        engine.WrongAnswer();   // Борис error
        engine.Pass();          // Вера pass

        var analyzer = new StatsAnalyzer(engine);
        var snapshot = analyzer.AnalyzeCurrentRound();

        Assert.NotEqual("Анна", snapshot.EliminationPrediction);
        Assert.NotEmpty(snapshot.EliminationReason);
    }

    [Fact]
    public void TieDetection_ReturnsAllPlayersWithMaxVotes()
    {
        var analyzer = new StatsAnalyzer(new GameEngine());
        var votes = new Dictionary<string, int>
        {
            ["Анна"] = 3,
            ["Борис"] = 3,
            ["Вера"] = 1
        };

        var tied = analyzer.GetTiedPlayerNames(votes);

        Assert.True(analyzer.IsTieDetected(votes));
        Assert.Equal(["Анна", "Борис"], tied);
    }
}
