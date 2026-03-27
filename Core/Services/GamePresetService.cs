using System.IO;
using Microsoft.Data.Sqlite;
using WeakestLink.Core.Models;

namespace WeakestLink.Core.Services;

public sealed class GamePresetService
{
    public GamePresetService(string? rootPath = null)
    {
        RootPath = rootPath ?? AppContext.BaseDirectory;
        DatabasePath = Path.Combine(RootPath, Constants.DatabaseFile);
        DatabaseService.Initialize(DatabasePath);
    }

    public string RootPath { get; }

    public string DatabasePath { get; }

    public IReadOnlyList<GamePreset> GetAll()
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Channel, BankChain, RoundCount, PlayerCount,
                   RoundSeconds, FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn
            FROM GamePresets
            ORDER BY IsDefault DESC, Id ASC;
            """;

        using var reader = command.ExecuteReader();
        var presets = new List<GamePreset>();
        while (reader.Read())
        {
            presets.Add(ReadPreset(reader));
        }

        return presets;
    }

    public GamePreset? GetDefault()
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Channel, BankChain, RoundCount, PlayerCount,
                   RoundSeconds, FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn
            FROM GamePresets
            ORDER BY IsDefault DESC, Id ASC
            LIMIT 1;
            """;

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadPreset(reader) : null;
    }

    public GamePreset? GetById(int id)
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Channel, BankChain, RoundCount, PlayerCount,
                   RoundSeconds, FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn
            FROM GamePresets
            WHERE Id = @id;
            """;
        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadPreset(reader) : null;
    }

    public int Insert(GamePreset preset)
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO GamePresets (
                Name, Channel, BankChain, ChainSteps, RoundCount, PlayerCount,
                RoundSeconds, FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn)
            VALUES (
                @name, @channel, @bankChain, @chainSteps, @roundCount, @playerCount,
                @roundSeconds, @finalMultiplier, @maxPrize, @isDefault, @isBuiltIn);
            SELECT last_insert_rowid();
            """;
        BindPreset(command, preset);
        return Convert.ToInt32((long)command.ExecuteScalar()!);
    }

    public void Update(GamePreset preset)
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE GamePresets
            SET Name = @name,
                Channel = @channel,
                BankChain = @bankChain,
                ChainSteps = @chainSteps,
                RoundCount = @roundCount,
                PlayerCount = @playerCount,
                RoundSeconds = @roundSeconds,
                FinalMultiplier = @finalMultiplier,
                MaxPrize = @maxPrize,
                IsDefault = @isDefault,
                IsBuiltIn = @isBuiltIn
            WHERE Id = @id;
            """;
        BindPreset(command, preset);
        command.Parameters.AddWithValue("@id", preset.Id);
        command.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM GamePresets WHERE Id = @id AND IsBuiltIn = 0;";
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public void SetDefault(int id)
    {
        using var connection = DatabaseService.CreateOpenConnection(DatabasePath);
        using var transaction = connection.BeginTransaction();

        using (var resetCommand = connection.CreateCommand())
        {
            resetCommand.Transaction = transaction;
            resetCommand.CommandText = "UPDATE GamePresets SET IsDefault = 0;";
            resetCommand.ExecuteNonQuery();
        }

        using (var applyCommand = connection.CreateCommand())
        {
            applyCommand.Transaction = transaction;
            applyCommand.CommandText = "UPDATE GamePresets SET IsDefault = 1 WHERE Id = @id;";
            applyCommand.Parameters.AddWithValue("@id", id);
            applyCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private static GamePreset ReadPreset(SqliteDataReader reader) =>
        new()
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Channel = reader.GetString(2),
            BankChainRaw = reader.GetString(3),
            RoundCount = reader.GetInt32(4),
            PlayerCount = reader.GetInt32(5),
            RoundSeconds = reader.GetInt32(6),
            FinalMultiplier = reader.GetInt32(7),
            MaxPrize = reader.GetInt32(8),
            IsDefault = reader.GetInt32(9) == 1,
            IsBuiltIn = reader.GetInt32(10) == 1
        };

    private static void BindPreset(SqliteCommand command, GamePreset preset)
    {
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
    }
}
