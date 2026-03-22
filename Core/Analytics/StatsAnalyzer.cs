using WeakestLink.Core.Models;

namespace WeakestLink.Core.Analytics;

public sealed class StatsAnalyzer
{
    private readonly GameEngine _engine;

    public StatsAnalyzer(GameEngine engine)
    {
        _engine = engine;
    }

    public RoundAnalyticsSnapshot AnalyzeCurrentRound()
    {
        var round = _engine.CurrentRound;
        var players = _engine.ActivePlayers
            .Select(name => new PlayerRoundStats(name, _engine.GetStatsForRound(name, round)))
            .ToList();

        if (players.Count == 0)
        {
            return new RoundAnalyticsSnapshot
            {
                RoundNumber = round
            };
        }

        var strongest = players
            .OrderByDescending(player => player.Stats.CorrectAnswers)
            .ThenByDescending(player => player.Stats.BankedMoney)
            .ThenByDescending(player => player.Stats.SuccessPercentage)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .First();

        var weakest = players
            .OrderByDescending(player => player.Stats.TotalMistakes)
            .ThenBy(player => player.Stats.BankedMoney)
            .ThenBy(player => player.Stats.CorrectAnswers)
            .ThenBy(player => player.Stats.SuccessPercentage)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .First();

        var prediction = PredictElimination(players, weakest.Name);

        var panicBanker = players
            .Where(player => player.Stats.BankPressCount > 0)
            .OrderBy(player => player.Stats.AverageBankAmount)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        var averageBankAmount = players.Sum(player => player.Stats.BankedMoney);
        var bankOperationCount = players.Sum(player => player.Stats.BankPressCount);
        var efficiencyDenominator = _engine.SavedRoundBank + _engine.RoundBurned;

        var rows = players
            .Select(player => new RoundPlayerAnalytics
            {
                PlayerName = player.Name,
                Stats = player.Stats,
                IsStrongestLink = player.Name.Equals(strongest.Name, StringComparison.OrdinalIgnoreCase),
                IsWeakestLink = player.Name.Equals(weakest.Name, StringComparison.OrdinalIgnoreCase),
                IsPanicBanker = panicBanker is not null &&
                    player.Name.Equals(panicBanker.Name, StringComparison.OrdinalIgnoreCase),
                IsEliminationPrediction = player.Name.Equals(prediction.Name, StringComparison.OrdinalIgnoreCase)
            })
            .OrderBy(row => row.PlayerName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new RoundAnalyticsSnapshot
        {
            RoundNumber = round,
            GamesPlayed = round,
            SavedRoundBank = _engine.SavedRoundBank,
            RoundBurned = _engine.RoundBurned,
            RoundDurationSeconds = _engine.LastRoundDurationSeconds,
            AverageBank = bankOperationCount == 0
                ? 0
                : Math.Round((double)averageBankAmount / bankOperationCount, 2),
            Efficiency = efficiencyDenominator == 0
                ? 0
                : Math.Round((double)_engine.SavedRoundBank / efficiencyDenominator * 100, 2),
            StrongestLink = strongest.Name,
            WeakestLink = weakest.Name,
            EliminationPrediction = prediction.Name,
            EliminationReason = prediction.Reason,
            PanicBanker = panicBanker?.Name ?? string.Empty,
            PlayerRows = rows
        };
    }

    public bool IsTieDetected(IReadOnlyDictionary<string, int> votes) =>
        GetTiedPlayerNames(votes).Count > 1;

    public IReadOnlyList<string> GetTiedPlayerNames(IReadOnlyDictionary<string, int> votes)
    {
        if (votes.Count == 0)
        {
            return Array.Empty<string>();
        }

        var maxVotes = votes.Values.Max();
        return votes
            .Where(pair => pair.Value == maxVotes)
            .Select(pair => pair.Key)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static (string Name, string Reason) PredictElimination(
        IReadOnlyList<PlayerRoundStats> players,
        string weakestLink)
    {
        var protectedPlayers = players
            .Where(player => player.Stats.CorrectAnswers > 0 && player.Stats.TotalMistakes == 0)
            .Select(player => player.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var candidates = players
            .Where(player => !protectedPlayers.Contains(player.Name))
            .ToList();

        if (candidates.Count == 0)
        {
            var fallback = players
                .OrderBy(player => player.Stats.CorrectAnswers)
                .ThenBy(player => player.Stats.SuccessPercentage)
                .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
                .First();

            return (fallback.Name, "все игроки без ошибок, выбран минимум верных ответов");
        }

        var scoreboard = candidates.ToDictionary(player => player.Name, _ => 0, StringComparer.OrdinalIgnoreCase);
        var reasons = candidates.ToDictionary(player => player.Name, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);

        AddWeightedVote(
            candidates,
            scoreboard,
            reasons,
            candidate => candidate.Name.Equals(weakestLink, StringComparison.OrdinalIgnoreCase),
            2,
            "слабое звено");

        var maxMistakes = candidates.Max(player => player.Stats.TotalMistakes);
        AddWeightedVote(candidates, scoreboard, reasons, candidate => candidate.Stats.TotalMistakes == maxMistakes, 2, "больше всего ошибок");

        var maxLosses = candidates.Max(player => player.Stats.TotalLosses);
        AddWeightedVote(candidates, scoreboard, reasons, candidate => candidate.Stats.TotalLosses == maxLosses, 1, "максимальные потери");

        var minSuccess = candidates.Min(player => player.Stats.SuccessPercentage);
        AddWeightedVote(
            candidates,
            scoreboard,
            reasons,
            candidate => Math.Abs(candidate.Stats.SuccessPercentage - minSuccess) < 0.001,
            1,
            "худший процент");

        var minCorrect = candidates.Min(player => player.Stats.CorrectAnswers);
        AddWeightedVote(candidates, scoreboard, reasons, candidate => candidate.Stats.CorrectAnswers == minCorrect, 1, "меньше всего верных");

        var winner = candidates
            .OrderByDescending(candidate => scoreboard[candidate.Name])
            .ThenByDescending(candidate => candidate.Name.Equals(weakestLink, StringComparison.OrdinalIgnoreCase))
            .ThenBy(candidate => candidate.Name, StringComparer.OrdinalIgnoreCase)
            .First();

        return (
            winner.Name,
            string.Join(", ", reasons[winner.Name].Distinct(StringComparer.OrdinalIgnoreCase)));
    }

    private static void AddWeightedVote(
        IReadOnlyList<PlayerRoundStats> candidates,
        IDictionary<string, int> scoreboard,
        IDictionary<string, List<string>> reasons,
        Func<PlayerRoundStats, bool> predicate,
        int weight,
        string label)
    {
        foreach (var candidate in candidates.Where(predicate))
        {
            scoreboard[candidate.Name] += weight;
            reasons[candidate.Name].Add(label);
        }
    }

    private sealed record PlayerRoundStats(string Name, PlayerStats Stats);
}
