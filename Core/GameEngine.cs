namespace WeakestLink.Core;

public sealed class GameEngine
{
    private readonly List<string> _activePlayers = [];
    private readonly Dictionary<string, Dictionary<int, PlayerStats>> _playerStatistics =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<bool?>> _finalDuelResults =
        new(StringComparer.OrdinalIgnoreCase);

    private int _currentPlayerIndex;
    private int _regularFinalTurnsTaken;
    private int _suddenDeathTurnsInPair;

    public GameEngine()
    {
        BankChain = [1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000];
        CurrentState = GameState.Idle;
        UpdateStatusTexts();
    }

    public event EventHandler<StateChangedEventArgs>? StateChanged;

    public event EventHandler<BankChangedEventArgs>? BankChanged;

    public event EventHandler? MaxBankReached;

    public event EventHandler<FinalDuelEndedEventArgs>? FinalDuelEnded;

    public IReadOnlyList<int> BankChain { get; }

    public int MaxRoundBank => 50000;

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

        LastActionText = $"Раунд {CurrentRound} подготовлен.";
        TransitionTo(GameState.RoundReady);
        RaiseBankChanged();
    }

    public int GetRoundDuration() =>
        CurrentRound switch
        {
            1 => 150,
            2 => 140,
            3 => 130,
            4 => 120,
            5 => 110,
            6 => 100,
            _ when _activePlayers.Count == 2 => 90,
            _ => 150
        };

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
            RoundBank += BankChain[^1];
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
        if (_activePlayers.Count == 2)
        {
            amount *= 2;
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

    public void StartFinalDuel()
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
        FinalDuelCurrentPlayer = ResolveInitialFinalist();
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

    private string ResolveInitialFinalist()
    {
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
