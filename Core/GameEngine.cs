using WeakestLink.Core.Models;

namespace WeakestLink.Core;

public sealed class GameEngine
{
    private readonly List<string> _activePlayers = [];
    private readonly List<int> _bankChain = [];
    private readonly Dictionary<string, Dictionary<int, PlayerStats>> _playerStatistics =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<bool?>> _finalDuelResults =
        new(StringComparer.OrdinalIgnoreCase);

    private int _currentPlayerIndex;
    private int _regularFinalTurnsTaken;
    private int _suddenDeathTurnsInPair;

    public GameEngine()
    {
        _bankChain.AddRange(Constants.FallbackBankChain);
        BaseRoundSeconds = 150;
        FinalMultiplier = 2;
        CurrentState = GameState.Idle;
        UpdateStatusTexts();
    }

    public event EventHandler<StateChangedEventArgs>? StateChanged;

    public event EventHandler<BankChangedEventArgs>? BankChanged;

    public event EventHandler? MaxBankReached;

    public event EventHandler<FinalDuelEndedEventArgs>? FinalDuelEnded;

    public IReadOnlyList<int> BankChain => _bankChain;

    public IReadOnlyList<int> BankChainDisplay => [0, .. _bankChain];

    public int BaseRoundSeconds { get; private set; }

    public int FinalMultiplier { get; private set; }

    public int MaxRoundBank => _bankChain.Count == 0 ? 0 : _bankChain[^1];

    public GameState CurrentState { get; private set; }

    public int CurrentRound { get; private set; }

    public int CurrentChainIndex { get; private set; }

    public int RoundBank { get; private set; }

    public int SavedRoundBank { get; private set; }

    public int TotalBank { get; private set; }

    public int RoundBurned { get; private set; }

    public int LastRoundDurationSeconds { get; private set; }

    public string? CurrentPlayer => _activePlayers.Count == 0 ? null : _activePlayers[_currentPlayerIndex];

    public IReadOnlyList<string> ActivePlayers => _activePlayers;

    public IReadOnlyDictionary<string, Dictionary<int, PlayerStats>> PlayerStatistics => _playerStatistics;

    public string LastActionText { get; private set; } = "Ожидание действий.";

    public string StatusDescription { get; private set; } = "Сессия неактивна.";

    public string InstructionText { get; private set; } = "Добавьте игроков и подготовьте эфир.";

    public string LastStrongestLinkName { get; private set; } = string.Empty;

    public IReadOnlyList<string> Finalists => _finalDuelResults.Keys.ToList();

    public bool IsSuddenDeath { get; private set; }

    public string? FinalDuelCurrentPlayer { get; private set; }

    public void ApplyPreset(GamePreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        _bankChain.Clear();
        _bankChain.AddRange(preset.BankChain);
        BaseRoundSeconds = preset.RoundSeconds;
        FinalMultiplier = Math.Max(1, preset.FinalMultiplier);
        CurrentChainIndex = Math.Min(CurrentChainIndex, _bankChain.Count);
        RoundBank = Math.Min(RoundBank, MaxRoundBank);
        SavedRoundBank = Math.Min(SavedRoundBank, MaxRoundBank);
        RaiseBankChanged();
    }

    public void InitializeSession(IEnumerable<string> players)
    {
        var distinctPlayers = players
            .Select(player => player.Trim())
            .Where(player => !string.IsNullOrWhiteSpace(player))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinctPlayers.Count < 2)
        {
            throw new InvalidOperationException("Для запуска требуется минимум два игрока.");
        }

        _activePlayers.Clear();
        _activePlayers.AddRange(distinctPlayers);
        _playerStatistics.Clear();
        _finalDuelResults.Clear();

        foreach (var player in _activePlayers)
        {
            _playerStatistics[player] = new Dictionary<int, PlayerStats>();
        }

        _currentPlayerIndex = 0;
        _regularFinalTurnsTaken = 0;
        _suddenDeathTurnsInPair = 0;
        CurrentRound = 0;
        CurrentChainIndex = 0;
        RoundBank = 0;
        SavedRoundBank = 0;
        TotalBank = 0;
        RoundBurned = 0;
        LastRoundDurationSeconds = 0;
        LastStrongestLinkName = string.Empty;
        IsSuddenDeath = false;
        FinalDuelCurrentPlayer = null;
        LastActionText = "Состав зафиксирован.";

        TransitionTo(GameState.Idle);
        RaiseBankChanged();
    }

    public void SeedDebugSession(
        IEnumerable<string> players,
        int completedRounds,
        int totalBank,
        IReadOnlyDictionary<string, PlayerStats> previousRoundStats,
        string? lastStrongestLinkName = null)
    {
        ArgumentNullException.ThrowIfNull(previousRoundStats);

        if (completedRounds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(completedRounds));
        }

        if (totalBank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalBank));
        }

        InitializeSession(players);

        CurrentRound = completedRounds;
        TotalBank = totalBank;
        RoundBank = 0;
        SavedRoundBank = 0;
        RoundBurned = 0;
        LastRoundDurationSeconds = 0;

        if (completedRounds > 0)
        {
            foreach (var player in _activePlayers)
            {
                _playerStatistics[player][completedRounds] =
                    previousRoundStats.TryGetValue(player, out var seededStats)
                        ? ClonePlayerStats(seededStats)
                        : new PlayerStats();
            }
        }

        LastStrongestLinkName = ResolveSeedStrongestLinkName(previousRoundStats, lastStrongestLinkName);
        LastActionText = $"DEBUG: подготовлено состояние перед раундом {completedRounds + 1}.";
        RaiseBankChanged();
    }

    public void SetLastStrongestLink(string playerName)
    {
        LastStrongestLinkName = playerName;
    }

    public void TransitionTo(GameState next)
    {
        if (CurrentState == next)
        {
            return;
        }

        if (!IsTransitionAllowed(CurrentState, next))
        {
            throw new InvalidOperationException($"Недопустимый переход {CurrentState} -> {next}.");
        }

        var previous = CurrentState;
        CurrentState = next;
        UpdateStatusTexts();
        StateChanged?.Invoke(this, new StateChangedEventArgs(previous, next));
    }

    public void PrepareNewRound()
    {
        if (_activePlayers.Count < 2)
        {
            throw new InvalidOperationException("Недостаточно игроков для нового раунда.");
        }

        CurrentRound++;
        CurrentChainIndex = 0;
        RoundBank = 0;
        SavedRoundBank = 0;
        RoundBurned = 0;
        LastRoundDurationSeconds = 0;

        foreach (var player in _activePlayers)
        {
            _playerStatistics[player][CurrentRound] = new PlayerStats();
        }

        var startingPlayer = GetStartingPlayerForRound(CurrentRound);
        _currentPlayerIndex = _activePlayers.FindIndex(player =>
            player.Equals(startingPlayer, StringComparison.OrdinalIgnoreCase));

        if (_currentPlayerIndex < 0)
        {
            _currentPlayerIndex = 0;
        }

        LastActionText = "—";
        TransitionTo(GameState.RoundReady);
        RaiseBankChanged();
    }

    public int GetRoundDuration() =>
        Math.Max(60, BaseRoundSeconds - (Math.Max(CurrentRound, 1) - 1) * 10);

    public string GetStartingPlayerForRound(int round)
    {
        if (round <= 1)
        {
            return _activePlayers
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .First();
        }

        var previousRound = round - 1;
        var rankedPlayers = _activePlayers
            .Select(player => new
            {
                Name = player,
                Stats = GetStatsForRound(player, previousRound)
            })
            .OrderByDescending(player => player.Stats.CorrectAnswers)
            .ThenByDescending(player => player.Stats.BankedMoney)
            .ThenByDescending(player => player.Stats.SuccessPercentage)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return rankedPlayers.First().Name;
    }

    public PlayerStats GetStatsForRound(string playerName, int round)
    {
        if (!_playerStatistics.TryGetValue(playerName, out var rounds))
        {
            return new PlayerStats();
        }

        return rounds.TryGetValue(round, out var stats)
            ? stats
            : new PlayerStats();
    }

    public void CorrectAnswer()
    {
        EnsureState(GameState.Playing);

        var currentPlayer = CurrentPlayer ?? throw new InvalidOperationException("Нет текущего игрока.");
        var stats = GetMutableCurrentPlayerStats();
        stats.CorrectAnswers++;
        CurrentChainIndex = Math.Min(CurrentChainIndex + 1, BankChain.Count);
        LastActionText = $"{currentPlayer} отвечает верно.";

        if (CurrentChainIndex >= BankChain.Count)
        {
            RoundBank += MaxRoundBank;
            SavedRoundBank = RoundBank;
            CurrentChainIndex = 0;
            LastActionText = $"{currentPlayer} замыкает цепочку.";
            if (RoundBank >= MaxRoundBank)
            {
                RoundBank = MaxRoundBank;
                SavedRoundBank = RoundBank;
                MaxBankReached?.Invoke(this, EventArgs.Empty);
            }
        }

        MoveToNextPlayer();
        RaiseBankChanged();
    }

    public void WrongAnswer()
    {
        EnsureState(GameState.Playing);

        var currentPlayer = CurrentPlayer ?? throw new InvalidOperationException("Нет текущего игрока.");
        var stats = GetMutableCurrentPlayerStats();
        var dropped = GetCurrentChainValue();

        stats.IncorrectAnswers++;
        stats.BurnedByWrongAnswers += dropped;
        stats.ExactDroppedMoney += dropped;
        RoundBurned += dropped;
        CurrentChainIndex = 0;
        LastActionText = $"{currentPlayer} отвечает неверно.";

        MoveToNextPlayer();
        RaiseBankChanged();
    }

    public void Pass()
    {
        WrongAnswer();
    }

    public void Bank()
    {
        EnsureState(GameState.Playing);

        var currentPlayer = CurrentPlayer ?? throw new InvalidOperationException("Нет текущего игрока.");
        var value = GetCurrentChainValue();
        if (value <= 0)
        {
            return;
        }

        var stats = GetMutableCurrentPlayerStats();
        stats.BankedMoney += value;
        stats.BankPressCount++;
        RoundBank += value;
        SavedRoundBank = RoundBank;
        CurrentChainIndex = 0;
        LastActionText = $"{currentPlayer} берет банк.";

        if (RoundBank >= MaxRoundBank)
        {
            RoundBank = MaxRoundBank;
            SavedRoundBank = RoundBank;
            MaxBankReached?.Invoke(this, EventArgs.Empty);
        }

        RaiseBankChanged();
    }

    public int ApplyRoundBankToTotal()
    {
        var amount = RoundBank;
        if (_activePlayers.Count == 2 && FinalMultiplier > 1)
        {
            amount *= FinalMultiplier;
        }

        TotalBank += amount;
        SavedRoundBank = RoundBank;
        RaiseBankChanged();
        return amount;
    }

    public void CompleteRound(int elapsedSeconds)
    {
        EnsureState(GameState.Playing);
        SavedRoundBank = RoundBank;
        LastRoundDurationSeconds = elapsedSeconds;
        ApplyRoundBankToTotal();
        LastActionText = $"Раунд {CurrentRound} завершен.";
        TransitionTo(GameState.RoundSummary);
    }

    public void EliminatePlayer(string playerName)
    {
        if (!_activePlayers.Remove(playerName))
        {
            return;
        }

        if (_currentPlayerIndex >= _activePlayers.Count)
        {
            _currentPlayerIndex = Math.Max(0, _activePlayers.Count - 1);
        }

        LastActionText = $"Игрок {playerName} выбывает.";
        RaiseBankChanged();
    }

    public void StartFinalDuel(string? startingPlayer = null)
    {
        if (_activePlayers.Count != 2)
        {
            throw new InvalidOperationException("Финальная дуэль возможна только при двух игроках.");
        }

        _finalDuelResults.Clear();
        foreach (var player in _activePlayers)
        {
            _finalDuelResults[player] = [null, null, null, null, null];
        }

        _regularFinalTurnsTaken = 0;
        _suddenDeathTurnsInPair = 0;
        IsSuddenDeath = false;
        FinalDuelCurrentPlayer = ResolveInitialFinalist(startingPlayer);
        LastActionText = $"Финальную дуэль начинает {FinalDuelCurrentPlayer}.";
        TransitionTo(GameState.FinalDuel);
    }

    public void SubmitFinalDuelAnswer(bool isCorrect)
    {
        EnsureState(GameState.FinalDuel);

        if (FinalDuelCurrentPlayer is null)
        {
            throw new InvalidOperationException("Не определен текущий игрок финальной дуэли.");
        }

        if (!IsSuddenDeath)
        {
            var slot = _regularFinalTurnsTaken / 2;
            _finalDuelResults[FinalDuelCurrentPlayer][slot] = isCorrect;
            _regularFinalTurnsTaken++;

            if (TryResolveFinalDuelWinner(out var winner))
            {
                FinishFinalDuel(winner);
                return;
            }

            if (_regularFinalTurnsTaken >= 10)
            {
                IsSuddenDeath = true;
                _suddenDeathTurnsInPair = 0;
            }
        }
        else
        {
            _finalDuelResults[FinalDuelCurrentPlayer].Add(isCorrect);
            _suddenDeathTurnsInPair++;

            if (_suddenDeathTurnsInPair >= 2)
            {
                _suddenDeathTurnsInPair = 0;
                if (TryResolveSuddenDeathWinner(out var winner))
                {
                    FinishFinalDuel(winner);
                    return;
                }
            }
        }

        FinalDuelCurrentPlayer = GetNextFinalDuelPlayer(FinalDuelCurrentPlayer);
    }

    public IReadOnlyList<bool?> GetFinalDuelResults(string playerName) =>
        _finalDuelResults.TryGetValue(playerName, out var results)
            ? results
            : Array.Empty<bool?>();

    private void FinishFinalDuel(string winner)
    {
        LastActionText = $"{winner} выигрывает финал.";
        FinalDuelCurrentPlayer = null;
        FinalDuelEnded?.Invoke(this, new FinalDuelEndedEventArgs
        {
            WinnerName = winner,
            Winnings = TotalBank
        });
        TransitionTo(GameState.Idle);
    }

    private bool TryResolveFinalDuelWinner(out string winner)
    {
        var finalists = Finalists.ToList();
        var score1 = CountCorrect(finalists[0]);
        var score2 = CountCorrect(finalists[1]);
        var answered1 = CountAnswered(finalists[0]);
        var answered2 = CountAnswered(finalists[1]);
        var remaining1 = 5 - answered1;
        var remaining2 = 5 - answered2;

        if (score1 > score2 + remaining2)
        {
            winner = finalists[0];
            return true;
        }

        if (score2 > score1 + remaining1)
        {
            winner = finalists[1];
            return true;
        }

        if (answered1 == 5 && answered2 == 5 && score1 != score2)
        {
            winner = score1 > score2 ? finalists[0] : finalists[1];
            return true;
        }

        winner = string.Empty;
        return false;
    }

    private bool TryResolveSuddenDeathWinner(out string winner)
    {
        var finalists = Finalists.ToList();
        var last1 = _finalDuelResults[finalists[0]][^1];
        var last2 = _finalDuelResults[finalists[1]][^1];

        if (last1 == last2)
        {
            winner = string.Empty;
            return false;
        }

        winner = last1 == true ? finalists[0] : finalists[1];
        return true;
    }

    private int CountCorrect(string playerName) =>
        _finalDuelResults[playerName].Count(result => result == true);

    private int CountAnswered(string playerName) =>
        _finalDuelResults[playerName].Count(result => result.HasValue);

    private string ResolveInitialFinalist(string? startingPlayer)
    {
        if (!string.IsNullOrWhiteSpace(startingPlayer))
        {
            var selectedFinalist = _activePlayers.FirstOrDefault(player =>
                player.Equals(startingPlayer, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(selectedFinalist))
            {
                return selectedFinalist;
            }

            throw new InvalidOperationException("Выбранный первый финалист отсутствует среди активных игроков.");
        }

        if (!string.IsNullOrWhiteSpace(LastStrongestLinkName) &&
            _activePlayers.Any(player => player.Equals(LastStrongestLinkName, StringComparison.OrdinalIgnoreCase)))
        {
            return _activePlayers.First(player =>
                player.Equals(LastStrongestLinkName, StringComparison.OrdinalIgnoreCase));
        }

        return _activePlayers[0];
    }

    private string GetNextFinalDuelPlayer(string currentPlayer)
    {
        var finalists = Finalists.ToList();
        return finalists[0].Equals(currentPlayer, StringComparison.OrdinalIgnoreCase)
            ? finalists[1]
            : finalists[0];
    }

    private int GetCurrentChainValue() =>
        CurrentChainIndex <= 0 ? 0 : BankChain[CurrentChainIndex - 1];

    private string ResolveSeedStrongestLinkName(
        IReadOnlyDictionary<string, PlayerStats> previousRoundStats,
        string? providedStrongestLinkName)
    {
        if (!string.IsNullOrWhiteSpace(providedStrongestLinkName))
        {
            var matchedPlayer = _activePlayers.FirstOrDefault(player =>
                player.Equals(providedStrongestLinkName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(matchedPlayer))
            {
                return matchedPlayer;
            }
        }

        if (_activePlayers.Count == 0)
        {
            return string.Empty;
        }

        return _activePlayers
            .Select(player => new
            {
                Name = player,
                Stats = previousRoundStats.TryGetValue(player, out var stats)
                    ? stats
                    : new PlayerStats()
            })
            .OrderByDescending(player => player.Stats.CorrectAnswers)
            .ThenByDescending(player => player.Stats.BankedMoney)
            .ThenByDescending(player => player.Stats.SuccessPercentage)
            .ThenBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
            .First()
            .Name;
    }

    private static PlayerStats ClonePlayerStats(PlayerStats source) =>
        new()
        {
            CorrectAnswers = source.CorrectAnswers,
            IncorrectAnswers = source.IncorrectAnswers,
            Passes = source.Passes,
            BankedMoney = source.BankedMoney,
            BankPressCount = source.BankPressCount,
            BurnedByWrongAnswers = source.BurnedByWrongAnswers,
            ExactDroppedMoney = source.ExactDroppedMoney
        };

    private PlayerStats GetMutableCurrentPlayerStats()
    {
        var currentPlayer = CurrentPlayer ?? throw new InvalidOperationException("Нет текущего игрока.");

        if (!_playerStatistics.TryGetValue(currentPlayer, out var rounds))
        {
            rounds = new Dictionary<int, PlayerStats>();
            _playerStatistics[currentPlayer] = rounds;
        }

        if (!rounds.TryGetValue(CurrentRound, out var stats))
        {
            stats = new PlayerStats();
            rounds[CurrentRound] = stats;
        }

        return stats;
    }

    private void MoveToNextPlayer()
    {
        if (_activePlayers.Count == 0)
        {
            return;
        }

        _currentPlayerIndex = (_currentPlayerIndex + 1) % _activePlayers.Count;
    }

    private void EnsureState(GameState expected)
    {
        if (CurrentState != expected)
        {
            throw new InvalidOperationException($"Операция допустима только в состоянии {expected}.");
        }
    }

    private static bool IsTransitionAllowed(GameState current, GameState next) =>
        current switch
        {
            GameState.Idle => next is
                GameState.IntroOpening or
                GameState.IntroNarrative or
                GameState.PlayerIntro or
                GameState.RulesExplanation or
                GameState.RoundReady or
                GameState.FinalDuel,
            GameState.IntroOpening => next is GameState.IntroNarrative or GameState.PlayerIntro or GameState.RulesExplanation or GameState.Idle,
            GameState.IntroNarrative => next is GameState.PlayerIntro or GameState.RulesExplanation or GameState.Idle,
            GameState.PlayerIntro => next is GameState.RulesExplanation or GameState.RoundReady or GameState.Idle,
            GameState.RulesExplanation => next is GameState.RoundReady or GameState.Idle,
            GameState.RoundReady => next is GameState.Playing or GameState.Idle,
            GameState.Playing => next is GameState.RoundSummary or GameState.Voting or GameState.Idle,
            GameState.RoundSummary => next is GameState.Voting or GameState.RoundReady or GameState.Idle,
            GameState.Voting => next is GameState.Discussion or GameState.Reveal or GameState.Elimination or GameState.Idle,
            GameState.Discussion => next is GameState.Reveal or GameState.Elimination or GameState.Idle,
            GameState.Reveal => next is GameState.Discussion or GameState.Elimination or GameState.Idle,
            GameState.Elimination => next is GameState.RoundReady or GameState.FinalDuel or GameState.Idle,
            GameState.FinalDuel => next is GameState.Idle,
            _ => false
        };

    private void UpdateStatusTexts()
    {
        (StatusDescription, InstructionText) = CurrentState switch
        {
            GameState.Idle => ("Ожидание", "Соберите состав и подготовьте эфир."),
            GameState.IntroOpening => ("Открытие шоу", "Дайте логотип и основную тему."),
            GameState.IntroNarrative => ("Интро", "Подведите ведущего к игрокам."),
            GameState.PlayerIntro => ("Представление игроков", "Покажите карточки состава."),
            GameState.RulesExplanation => ("Правила", "Озвучьте механику раунда и банка."),
            GameState.RoundReady => ("Готовность", "Нажмите START O'CLOCK для запуска."),
            GameState.Playing => ("Идет раунд", "Ведите вопрос, цепочку и ответы."),
            GameState.RoundSummary => ("Сводка раунда", "Подведите итоги перед голосованием."),
            GameState.Voting => ("Голосование", "Соберите голоса и держите таймер."),
            GameState.Discussion => ("Обсуждение", "Дайте ведущему обсудить результаты."),
            GameState.Reveal => ("Вскрытие", "Покажите голоса и причину."),
            GameState.Elimination => ("Выбывание", "Подтвердите, кто покидает игру."),
            GameState.FinalDuel => ("Финальная дуэль", "Следите за серией 5 вопросов и sudden death."),
            _ => ("Ожидание", "Готово.")
        };
    }

    private void RaiseBankChanged()
    {
        BankChanged?.Invoke(this, new BankChangedEventArgs
        {
            CurrentChainIndex = CurrentChainIndex,
            RoundBank = RoundBank,
            TotalBank = TotalBank,
            RoundBurned = RoundBurned,
            CurrentRound = CurrentRound,
            ActivePlayers = _activePlayers.ToArray(),
            CurrentPlayer = CurrentPlayer
        });
    }
}
