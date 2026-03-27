using System.IO;
using Microsoft.Data.Sqlite;
using WeakestLink.Core.Models;

namespace WeakestLink.Core.Services;

public static class DatabaseService
{
    private static readonly object SyncRoot = new();
    private static readonly HashSet<string> InitializedPaths = new(StringComparer.OrdinalIgnoreCase);

    public static void Initialize(string databasePath)
    {
        var normalizedPath = Path.GetFullPath(databasePath);

        lock (SyncRoot)
        {
            if (InitializedPaths.Contains(normalizedPath))
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(normalizedPath) ?? AppContext.BaseDirectory);

            using var connection = OpenConnectionCore(normalizedPath);
            EnsureSchema(connection);
            SyncQuestionPacks(connection);
            SyncBuiltInPresets(connection);
            FixFinalQuestionsRound(connection);

            InitializedPaths.Add(normalizedPath);
        }
    }

    public static SqliteConnection CreateOpenConnection(string databasePath)
    {
        Initialize(databasePath);
        return OpenConnectionCore(Path.GetFullPath(databasePath));
    }

    public static void Close()
    {
        lock (SyncRoot)
        {
            InitializedPaths.Clear();
        }

        SqliteConnection.ClearAllPools();
    }

    private static SqliteConnection OpenConnectionCore(string databasePath)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Default,
            Pooling = false
        };

        var connection = new SqliteConnection(builder.ToString());
        connection.Open();

        using var pragmaCommand = connection.CreateCommand();
        pragmaCommand.CommandText = """
            PRAGMA foreign_keys = ON;
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            """;
        pragmaCommand.ExecuteNonQuery();

        return connection;
    }

    private static void EnsureSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS QuestionPacks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Language TEXT NOT NULL,
                IsDefault INTEGER NOT NULL DEFAULT 0
            );

            CREATE UNIQUE INDEX IF NOT EXISTS idx_pack_name_language
                ON QuestionPacks(Name, Language);

            CREATE TABLE IF NOT EXISTS Questions (
                Id INTEGER PRIMARY KEY,
                PackId INTEGER NOT NULL,
                Round INTEGER NULL,
                QuestionText TEXT NOT NULL,
                AnswerText TEXT NOT NULL,
                AcceptableAnswers TEXT NOT NULL,
                Category TEXT NULL,
                Language TEXT NOT NULL,
                UsageCount INTEGER NOT NULL DEFAULT 0,
                LastUsedAt TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY(PackId) REFERENCES QuestionPacks(Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS idx_questions_pack_round
                ON Questions(PackId, Round, IsActive);

            CREATE TABLE IF NOT EXISTS GamePresets (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Channel TEXT NOT NULL,
                BankChain TEXT NOT NULL,
                ChainSteps INTEGER NOT NULL,
                RoundCount INTEGER NOT NULL,
                PlayerCount INTEGER NOT NULL,
                RoundSeconds INTEGER NOT NULL,
                FinalMultiplier INTEGER NOT NULL,
                MaxPrize INTEGER NOT NULL,
                IsDefault INTEGER NOT NULL DEFAULT 0,
                IsBuiltIn INTEGER NOT NULL DEFAULT 0
            );

            CREATE UNIQUE INDEX IF NOT EXISTS idx_preset_name
                ON GamePresets(Name);
            """;
        command.ExecuteNonQuery();
    }

    private static void SyncQuestionPacks(SqliteConnection connection)
    {
        foreach (var (name, language, isDefault) in new[]
        {
            ("Основная RU", "RU", true),
            ("Финал RU", "RU", false),
            ("Основная EN", "EN", false),
            ("Финал EN", "EN", false)
        })
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO QuestionPacks (Name, Language, IsDefault)
                VALUES (@name, @language, @isDefault)
                ON CONFLICT(Name, Language) DO UPDATE SET
                    IsDefault = excluded.IsDefault;
                """;
            command.Parameters.AddWithValue("@name", name);
            command.Parameters.AddWithValue("@language", language);
            command.Parameters.AddWithValue("@isDefault", isDefault ? 1 : 0);
            command.ExecuteNonQuery();
        }
    }

    private static void SyncBuiltInPresets(SqliteConnection connection)
    {
        foreach (var preset in BuildBuiltInPresets())
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO GamePresets (
                    Name, Channel, BankChain, ChainSteps, RoundCount, PlayerCount,
                    RoundSeconds, FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn)
                VALUES (
                    @name, @channel, @bankChain, @chainSteps, @roundCount, @playerCount,
                    @roundSeconds, @finalMultiplier, @maxPrize, @isDefault, @isBuiltIn)
                ON CONFLICT(Name) DO UPDATE SET
                    Channel = excluded.Channel,
                    BankChain = excluded.BankChain,
                    ChainSteps = excluded.ChainSteps,
                    RoundCount = excluded.RoundCount,
                    PlayerCount = excluded.PlayerCount,
                    RoundSeconds = excluded.RoundSeconds,
                    FinalMultiplier = excluded.FinalMultiplier,
                    MaxPrize = excluded.MaxPrize,
                    IsBuiltIn = excluded.IsBuiltIn,
                    IsDefault = excluded.IsDefault;
                """;
            command.Parameters.AddWithValue("@name", preset.Name);
            command.Parameters.AddWithValue("@channel", preset.Channel);
            command.Parameters.AddWithValue("@bankChain", preset.BankChainRaw);
            command.Parameters.AddWithValue("@chainSteps", preset.ChainSteps);
            command.Parameters.AddWithValue("@roundCount", preset.RoundCount);
            command.Parameters.AddWithValue("@playerCount", preset.PlayerCount);
            command.Parameters.AddWithValue("@roundSeconds", preset.RoundSeconds);
            command.Parameters.AddWithValue("@finalMultiplier", preset.FinalMultiplier);
            command.Parameters.AddWithValue("@maxPrize", preset.MaxPrize);
            command.Parameters.AddWithValue("@isDefault", preset.IsDefault ? 1 : 0);
            command.Parameters.AddWithValue("@isBuiltIn", preset.IsBuiltIn ? 1 : 0);
            command.ExecuteNonQuery();
        }
    }

    private static void FixFinalQuestionsRound(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Questions
            SET Round = 8
            WHERE (Round IS NULL OR Round = 0)
              AND PackId IN (
                  SELECT Id
                  FROM QuestionPacks
                  WHERE Name LIKE 'Финал%'
              );
            """;
        command.ExecuteNonQuery();
    }

    private static IReadOnlyList<GamePreset> BuildBuiltInPresets() =>
    [
        new()
        {
            Name = "Осень 2001 (ОРТ)",
            Channel = "ОРТ",
            BankChainRaw = "500,1000,2500,5000,10000,15000,20000,30000",
            RoundCount = 8,
            PlayerCount = 9,
            RoundSeconds = 180,
            FinalMultiplier = 3,
            MaxPrize = 300000,
            IsBuiltIn = true
        },
        new()
        {
            Name = "2001–2005 (Первый)",
            Channel = "Первый канал",
            BankChainRaw = "1000,2000,5000,10000,20000,30000,40000,50000",
            RoundCount = 7,
            PlayerCount = 8,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 400000,
            IsDefault = true,
            IsBuiltIn = true
        },
        new()
        {
            Name = "Спецвыпуски 2001–2004 (Первый, 1 млн)",
            Channel = "Первый канал",
            BankChainRaw = "3000,6000,12000,25000,50000,75000,100000,125000",
            RoundCount = 7,
            PlayerCount = 8,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 1000000,
            IsBuiltIn = true
        },
        new()
        {
            Name = "2007–2008 (Пятый канал)",
            Channel = "Пятый канал",
            BankChainRaw = "1000,2000,5000,10000,20000,30000,40000,50000",
            RoundCount = 6,
            PlayerCount = 7,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 350000,
            IsBuiltIn = true
        },
        new()
        {
            Name = "Февраль–ноябрь 2020 (Мир)",
            Channel = "Телеканал Мир",
            BankChainRaw = "1000,2000,5000,10000,15000,20000,30000,40000",
            RoundCount = 7,
            PlayerCount = 8,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 320000,
            IsBuiltIn = true
        },
        new()
        {
            Name = "2020–2023 (Телеканал Мир)",
            Channel = "Телеканал Мир",
            BankChainRaw = "1000,2000,5000,10000,20000,30000,40000,50000",
            RoundCount = 7,
            PlayerCount = 8,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 400000,
            IsBuiltIn = true
        },
        new()
        {
            Name = "2023 «На выход!» (СТС)",
            Channel = "СТС",
            BankChainRaw = "1000,2000,5000,10000,20000,30000,40000,50000",
            RoundCount = 7,
            PlayerCount = 8,
            RoundSeconds = 150,
            FinalMultiplier = 2,
            MaxPrize = 400000,
            IsBuiltIn = true
        }
    ];
}
