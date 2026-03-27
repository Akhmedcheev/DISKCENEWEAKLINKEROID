using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using WeakestLink.Core.Models;

namespace WeakestLink.Core.Services;

public sealed class QuestionProvider
{
    private readonly Random _random;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly JsonSerializerOptions _writeJsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly HashSet<int> _usedQuestionIds = [];
    private readonly HashSet<int> _usedFinalQuestionIds = [];
    private readonly string _databasePath;

    private List<QuestionData> _questions = [];
    private List<QuestionData> _finalQuestions = [];
    private string _currentLanguage = "RU";

    public QuestionProvider(string? rootPath = null, Random? random = null)
    {
        RootPath = rootPath ?? AppContext.BaseDirectory;
        _random = random ?? Random.Shared;
        _databasePath = Path.Combine(RootPath, Constants.DatabaseFile);
        DatabaseService.Initialize(_databasePath);
        Reload();
    }

    public string RootPath { get; }

    public IReadOnlyList<QuestionData> Questions => _questions;

    public IReadOnlyList<QuestionData> FinalQuestions => _finalQuestions;

    public void Reload()
    {
        DatabaseService.Initialize(_databasePath);
        EnsureQuestionStorage();
        _questions = LoadQuestions(isFinal: false);
        _finalQuestions = LoadQuestions(isFinal: true);
        ResetSession();
    }

    public void ResetSession()
    {
        _usedQuestionIds.Clear();
        _usedFinalQuestionIds.Clear();
    }

    public void SaveQuestions(
        IEnumerable<QuestionData> questions,
        IEnumerable<QuestionData> finalQuestions)
    {
        var roundQuestions = questions
            .OrderBy(question => question.Round ?? int.MaxValue)
            .ThenBy(question => question.Id)
            .ToList();

        var duelQuestions = finalQuestions
            .OrderBy(question => question.Id)
            .ToList();

        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var transaction = connection.BeginTransaction();

        var regularPackId = ResolvePackId(connection, $"Основная {_currentLanguage}", _currentLanguage);
        var finalPackId = ResolvePackId(connection, $"Финал {_currentLanguage}", _currentLanguage);

        RewritePack(connection, transaction, regularPackId, roundQuestions, isFinal: false);
        RewritePack(connection, transaction, finalPackId, duelQuestions, isFinal: true);

        transaction.Commit();
        Reload();
        ExportJsonSnapshot(_questions, _finalQuestions);
    }

    public IReadOnlyList<string> ValidateDatabase()
    {
        var warnings = new List<string>();

        foreach (var round in Enumerable.Range(1, 7))
        {
            var count = _questions.Count(question => question.Round is null || question.Round == round);
            if (count < 5)
            {
                warnings.Add($"Раунд {round}: мало вопросов ({count}).");
            }
        }

        if (_finalQuestions.Count < 10)
        {
            warnings.Add($"Финал: мало вопросов ({_finalQuestions.Count}).");
        }

        return warnings;
    }

    public void SetLanguage(string language)
    {
        var normalized = string.IsNullOrWhiteSpace(language)
            ? "RU"
            : language.Trim().ToUpperInvariant();

        if (_currentLanguage == normalized)
        {
            return;
        }

        _currentLanguage = normalized;
        Reload();
    }

    public List<QuestionData> GetAllQuestions() =>
        _questions
            .Concat(_finalQuestions)
            .OrderBy(question => question.Round ?? 8)
            .ThenBy(question => question.Id)
            .ToList();

    public int InsertQuestion(QuestionData question)
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        var isFinal = IsFinalQuestion(question);
        var packId = ResolvePackId(connection, isFinal ? $"Финал {_currentLanguage}" : $"Основная {_currentLanguage}", _currentLanguage);

        using var command = connection.CreateCommand();
        if (question.Id > 0)
        {
            command.CommandText = """
                INSERT INTO Questions (
                    Id, PackId, Round, QuestionText, AnswerText, AcceptableAnswers,
                    Category, Language, UsageCount, LastUsedAt, IsActive)
                VALUES (
                    @id, @packId, @round, @questionText, @answerText, @acceptableAnswers,
                    @category, @language, 0, NULL, 1);
                SELECT @id;
                """;
            command.Parameters.AddWithValue("@id", question.Id);
        }
        else
        {
            command.CommandText = """
                INSERT INTO Questions (
                    PackId, Round, QuestionText, AnswerText, AcceptableAnswers,
                    Category, Language, UsageCount, LastUsedAt, IsActive)
                VALUES (
                    @packId, @round, @questionText, @answerText, @acceptableAnswers,
                    @category, @language, 0, NULL, 1);
                SELECT last_insert_rowid();
                """;
        }

        BindQuestion(command, question, packId, isFinal, _currentLanguage);
        var insertedId = Convert.ToInt32((long)command.ExecuteScalar()!);
        Reload();
        ExportJsonSnapshot(_questions, _finalQuestions);
        return insertedId;
    }

    public void UpdateQuestion(QuestionData question)
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        var isFinal = IsFinalQuestion(question);
        var packId = ResolvePackId(connection, isFinal ? $"Финал {_currentLanguage}" : $"Основная {_currentLanguage}", _currentLanguage);

        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Questions
            SET PackId = @packId,
                Round = @round,
                QuestionText = @questionText,
                AnswerText = @answerText,
                AcceptableAnswers = @acceptableAnswers,
                Category = @category,
                Language = @language,
                IsActive = 1
            WHERE Id = @id;
            """;
        command.Parameters.AddWithValue("@id", question.Id);
        BindQuestion(command, question, packId, isFinal, _currentLanguage);
        command.ExecuteNonQuery();

        Reload();
        ExportJsonSnapshot(_questions, _finalQuestions);
    }

    public void DeleteQuestion(int id)
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Questions SET IsActive = 0 WHERE Id = @id;";
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();

        Reload();
        ExportJsonSnapshot(_questions, _finalQuestions);
    }

    public QuestionData GetRandomQuestion(int currentRound)
    {
        var question = GetRandomUnusedQuestion(
            _questions,
            _usedQuestionIds,
            candidate => candidate.Round is null || candidate.Round == currentRound);

        if (question is null)
        {
            _usedQuestionIds.Clear();
            question = GetRandomUnusedQuestion(
                _questions,
                _usedQuestionIds,
                candidate => candidate.Round is null || candidate.Round == currentRound)
                ?? throw new InvalidOperationException("Не удалось получить вопрос для раунда.");
        }

        _usedQuestionIds.Add(question.Id);
        MarkQuestionUsed(question);
        return question;
    }

    public QuestionData GetRandomFinalQuestion()
    {
        var question = GetRandomUnusedQuestion(
            _finalQuestions,
            _usedFinalQuestionIds,
            _ => true);

        if (question is null)
        {
            _usedFinalQuestionIds.Clear();
            question = GetRandomUnusedQuestion(_finalQuestions, _usedFinalQuestionIds, _ => true)
                ?? throw new InvalidOperationException("Не удалось получить финальный вопрос.");
        }

        _usedFinalQuestionIds.Add(question.Id);
        MarkQuestionUsed(question);
        return question;
    }

    private QuestionData? GetRandomUnusedQuestion(
        IReadOnlyList<QuestionData> source,
        IReadOnlySet<int> usedIds,
        Func<QuestionData, bool> predicate)
    {
        var candidates = source
            .Where(predicate)
            .Where(question => !usedIds.Contains(question.Id))
            .OrderBy(question => question.UsageCount)
            .ThenBy(question => question.Id)
            .Take(200)
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[_random.Next(candidates.Count)];
    }

    private void EnsureQuestionStorage()
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM Questions WHERE IsActive = 1;";
        var count = Convert.ToInt32((long)command.ExecuteScalar()!);

        if (count == 0)
        {
            MigrateFromJson();
        }
    }

    private void MigrateFromJson()
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var transaction = connection.BeginTransaction();

        foreach (var import in BuildImportDefinitions())
        {
            var packId = ResolvePackId(connection, import.PackName, import.Language);
            var source = LoadQuestionsFromFile(import.Path, import.FallbackFactory());
            foreach (var question in source)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT OR REPLACE INTO Questions (
                        Id, PackId, Round, QuestionText, AnswerText, AcceptableAnswers,
                        Category, Language, UsageCount, LastUsedAt, IsActive)
                    VALUES (
                        @id, @packId, @round, @questionText, @answerText, @acceptableAnswers,
                        NULL, @language, 0, NULL, 1);
                    """;
                command.Parameters.AddWithValue("@id", question.Id);
                command.Parameters.AddWithValue("@packId", packId);
                command.Parameters.AddWithValue("@round", import.IsFinal ? 8 : (object?)question.Round ?? DBNull.Value);
                command.Parameters.AddWithValue("@questionText", question.Text);
                command.Parameters.AddWithValue("@answerText", question.Answer);
                command.Parameters.AddWithValue("@acceptableAnswers", string.IsNullOrWhiteSpace(question.AcceptableAnswers) ? question.Answer : question.AcceptableAnswers);
                command.Parameters.AddWithValue("@language", import.Language);
                command.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }

    private List<QuestionData> LoadQuestions(bool isFinal)
    {
        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = isFinal
            ? """
                SELECT q.Id, q.Round, q.QuestionText, q.AnswerText, q.AcceptableAnswers, q.UsageCount
                FROM Questions q
                INNER JOIN QuestionPacks p ON p.Id = q.PackId
                WHERE q.IsActive = 1
                  AND p.Language = @language
                  AND p.Name LIKE 'Финал%'
                ORDER BY q.Id;
                """
            : """
                SELECT q.Id, q.Round, q.QuestionText, q.AnswerText, q.AcceptableAnswers, q.UsageCount
                FROM Questions q
                INNER JOIN QuestionPacks p ON p.Id = q.PackId
                WHERE q.IsActive = 1
                  AND p.Language = @language
                  AND p.Name NOT LIKE 'Финал%'
                ORDER BY COALESCE(q.Round, 99), q.Id;
                """;
        command.Parameters.AddWithValue("@language", _currentLanguage);

        using var reader = command.ExecuteReader();
        var questions = new List<QuestionData>();
        while (reader.Read())
        {
            questions.Add(new QuestionData
            {
                Id = reader.GetInt32(0),
                Round = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                Text = reader.GetString(2),
                Answer = reader.GetString(3),
                AcceptableAnswers = reader.GetString(4),
                UsageCount = reader.GetInt32(5)
            });
        }

        return questions;
    }

    private List<QuestionData> LoadQuestionsFromFile(string path, List<QuestionData> fallback)
    {
        try
        {
            if (!File.Exists(path))
            {
                return fallback;
            }

            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return fallback;
            }

            var questions = JsonSerializer.Deserialize<List<QuestionData>>(json, _jsonOptions);
            return questions is { Count: > 0 } ? questions : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    private void MarkQuestionUsed(QuestionData question)
    {
        question.UsageCount++;

        using var connection = DatabaseService.CreateOpenConnection(_databasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Questions
            SET UsageCount = UsageCount + 1,
                LastUsedAt = @lastUsedAt
            WHERE Id = @id;
            """;
        command.Parameters.AddWithValue("@id", question.Id);
        command.Parameters.AddWithValue("@lastUsedAt", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    private static bool IsFinalQuestion(QuestionData question) =>
        question.Round is null or 8;

    private static void BindQuestion(SqliteCommand command, QuestionData question, int packId, bool isFinal, string language)
    {
        command.Parameters.AddWithValue("@packId", packId);
        command.Parameters.AddWithValue("@round", isFinal ? 8 : (object?)question.Round ?? DBNull.Value);
        command.Parameters.AddWithValue("@questionText", question.Text.Trim());
        command.Parameters.AddWithValue("@answerText", question.Answer.Trim());
        command.Parameters.AddWithValue("@acceptableAnswers", string.IsNullOrWhiteSpace(question.AcceptableAnswers)
            ? question.Answer.Trim()
            : question.AcceptableAnswers.Trim());
        command.Parameters.AddWithValue("@category", DBNull.Value);
        command.Parameters.AddWithValue("@language", language);
    }

    private static int ResolvePackId(SqliteConnection connection, string packName, string language)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id
            FROM QuestionPacks
            WHERE Name = @name AND Language = @language
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("@name", packName);
        command.Parameters.AddWithValue("@language", language);
        var result = command.ExecuteScalar();
        return result is long value
            ? Convert.ToInt32(value)
            : throw new InvalidOperationException($"Не найден пакет вопросов '{packName}'.");
    }

    private static void RewritePack(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int packId,
        IEnumerable<QuestionData> questions,
        bool isFinal)
    {
        using (var deleteCommand = connection.CreateCommand())
        {
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM Questions WHERE PackId = @packId;";
            deleteCommand.Parameters.AddWithValue("@packId", packId);
            deleteCommand.ExecuteNonQuery();
        }

        foreach (var question in questions)
        {
            using var insertCommand = connection.CreateCommand();
            insertCommand.Transaction = transaction;
            insertCommand.CommandText = """
                INSERT INTO Questions (
                    Id, PackId, Round, QuestionText, AnswerText, AcceptableAnswers,
                    Category, Language, UsageCount, LastUsedAt, IsActive)
                VALUES (
                    @id, @packId, @round, @questionText, @answerText, @acceptableAnswers,
                    NULL, @language, 0, NULL, 1);
                """;
            insertCommand.Parameters.AddWithValue("@id", question.Id);
            BindQuestion(insertCommand, question, packId, isFinal, "RU");
            insertCommand.ExecuteNonQuery();
        }
    }

    private void ExportJsonSnapshot(
        IReadOnlyList<QuestionData> roundQuestions,
        IReadOnlyList<QuestionData> finalQuestions)
    {
        Directory.CreateDirectory(RootPath);
        File.WriteAllText(
            Path.Combine(RootPath, Constants.QuestionsFile),
            JsonSerializer.Serialize(roundQuestions, _writeJsonOptions));
        File.WriteAllText(
            Path.Combine(RootPath, Constants.FinalQuestionsFile),
            JsonSerializer.Serialize(finalQuestions, _writeJsonOptions));
    }

    private IEnumerable<(string Path, string PackName, string Language, bool IsFinal, Func<List<QuestionData>> FallbackFactory)>
        BuildImportDefinitions()
    {
        yield return (Path.Combine(RootPath, Constants.QuestionsFile), "Основная RU", "RU", false, BuildDemoRoundQuestions);
        yield return (Path.Combine(RootPath, Constants.FinalQuestionsFile), "Финал RU", "RU", true, BuildDemoFinalQuestions);
    }

    private static List<QuestionData> BuildDemoRoundQuestions() =>
    [
        new() { Id = 1, Round = 1, Text = "Какая планета известна как Красная планета?", Answer = "Марс", AcceptableAnswers = "Марс" },
        new() { Id = 2, Round = 1, Text = "Сколько месяцев в году имеют 28 дней?", Answer = "Все", AcceptableAnswers = "Все,12" },
        new() { Id = 3, Round = 1, Text = "Столица Франции?", Answer = "Париж", AcceptableAnswers = "Париж" },
        new() { Id = 4, Round = 1, Text = "Какой газ нужен человеку для дыхания?", Answer = "Кислород", AcceptableAnswers = "Кислород" },
        new() { Id = 5, Round = 1, Text = "Как называется ближайшая к Земле звезда?", Answer = "Солнце", AcceptableAnswers = "Солнце" },
        new() { Id = 6, Round = 2, Text = "На каком континенте находится Амазонка?", Answer = "Южная Америка", AcceptableAnswers = "Южная Америка" },
        new() { Id = 7, Round = 2, Text = "Как зовут первого космонавта?", Answer = "Юрий Гагарин", AcceptableAnswers = "Юрий Гагарин,Гагарин" },
        new() { Id = 8, Round = 2, Text = "Какой океан самый большой?", Answer = "Тихий океан", AcceptableAnswers = "Тихий,Тихий океан" },
        new() { Id = 9, Round = 2, Text = "Как называется замерзшая вода?", Answer = "Лед", AcceptableAnswers = "Лед,Лёд" },
        new() { Id = 10, Round = 2, Text = "Сколько сторон у шестиугольника?", Answer = "Шесть", AcceptableAnswers = "Шесть,6" },
        new() { Id = 11, Round = 3, Text = "Какой музыкальный инструмент имеет 88 клавиш?", Answer = "Пианино", AcceptableAnswers = "Пианино,Фортепиано" },
        new() { Id = 12, Round = 3, Text = "Какая река протекает через Лондон?", Answer = "Темза", AcceptableAnswers = "Темза" },
        new() { Id = 13, Round = 3, Text = "Самая высокая гора мира?", Answer = "Эверест", AcceptableAnswers = "Эверест,Джомолунгма" },
        new() { Id = 14, Round = 3, Text = "Как называется наука о звездах?", Answer = "Астрономия", AcceptableAnswers = "Астрономия" },
        new() { Id = 15, Round = 3, Text = "Символ химического элемента золото?", Answer = "Au", AcceptableAnswers = "Au" },
        new() { Id = 16, Round = 4, Text = "Сколько континентов на Земле?", Answer = "Шесть", AcceptableAnswers = "Шесть,6" },
        new() { Id = 17, Round = 4, Text = "В каком виде спорта используется рапира?", Answer = "Фехтование", AcceptableAnswers = "Фехтование" },
        new() { Id = 18, Round = 4, Text = "Как зовут автора романа 'Война и мир'?", Answer = "Лев Толстой", AcceptableAnswers = "Лев Толстой,Толстой" },
        new() { Id = 19, Round = 4, Text = "Какой прибор измеряет температуру?", Answer = "Термометр", AcceptableAnswers = "Термометр" },
        new() { Id = 20, Round = 4, Text = "Как называется столица Японии?", Answer = "Токио", AcceptableAnswers = "Токио" },
        new() { Id = 21, Round = 5, Text = "Сколько клавиш у классического пианино?", Answer = "88", AcceptableAnswers = "88,Восемьдесят восемь" },
        new() { Id = 22, Round = 5, Text = "Как называется самая длинная кость человека?", Answer = "Бедренная кость", AcceptableAnswers = "Бедренная,Бедренная кость" },
        new() { Id = 23, Round = 5, Text = "Какой металл жидкий при комнатной температуре?", Answer = "Ртуть", AcceptableAnswers = "Ртуть" },
        new() { Id = 24, Round = 5, Text = "Какая страна подарила миру танго?", Answer = "Аргентина", AcceptableAnswers = "Аргентина" },
        new() { Id = 25, Round = 5, Text = "Какой цвет получится при смешении синего и красного?", Answer = "Фиолетовый", AcceptableAnswers = "Фиолетовый" },
        new() { Id = 26, Round = 6, Text = "Как называется прибор для измерения давления?", Answer = "Барометр", AcceptableAnswers = "Барометр" },
        new() { Id = 27, Round = 6, Text = "Сколько хромосом у человека?", Answer = "46", AcceptableAnswers = "46" },
        new() { Id = 28, Round = 6, Text = "Столица Канады?", Answer = "Оттава", AcceptableAnswers = "Оттава" },
        new() { Id = 29, Round = 6, Text = "Какая страна известна тюльпанами и каналами?", Answer = "Нидерланды", AcceptableAnswers = "Нидерланды,Голландия" },
        new() { Id = 30, Round = 6, Text = "Какая фигура имеет три стороны?", Answer = "Треугольник", AcceptableAnswers = "Треугольник" },
        new() { Id = 31, Round = 7, Text = "Какой вид спорта называют 'королем спорта'?", Answer = "Футбол", AcceptableAnswers = "Футбол" },
        new() { Id = 32, Round = 7, Text = "Какой химический элемент обозначается символом O?", Answer = "Кислород", AcceptableAnswers = "Кислород" },
        new() { Id = 33, Round = 7, Text = "Как называется столица Великобритании?", Answer = "Лондон", AcceptableAnswers = "Лондон" },
        new() { Id = 34, Round = 7, Text = "Сколько у человека легких?", Answer = "Два", AcceptableAnswers = "Два,2" },
        new() { Id = 35, Round = 7, Text = "Как называется ближайшая к Земле галактика-сосед?", Answer = "Андромеда", AcceptableAnswers = "Андромеда,Галактика Андромеды" }
    ];

    private static List<QuestionData> BuildDemoFinalQuestions() =>
    [
        new() { Id = 1001, Text = "Как называется главная площадь Москвы?", Answer = "Красная площадь", AcceptableAnswers = "Красная площадь" },
        new() { Id = 1002, Text = "Сколько часов в сутках?", Answer = "24", AcceptableAnswers = "24,Двадцать четыре" },
        new() { Id = 1003, Text = "Как называется самая длинная река мира?", Answer = "Нил", AcceptableAnswers = "Нил" },
        new() { Id = 1004, Text = "Какой язык является государственным в Бразилии?", Answer = "Португальский", AcceptableAnswers = "Португальский" },
        new() { Id = 1005, Text = "Как называется наука о землетрясениях?", Answer = "Сейсмология", AcceptableAnswers = "Сейсмология" },
        new() { Id = 1006, Text = "Столица Австралии?", Answer = "Канберра", AcceptableAnswers = "Канберра" },
        new() { Id = 1007, Text = "Сколько дней в високосном году?", Answer = "366", AcceptableAnswers = "366" },
        new() { Id = 1008, Text = "Какой океан омывает запад США?", Answer = "Тихий океан", AcceptableAnswers = "Тихий океан,Тихий" },
        new() { Id = 1009, Text = "Какой металл обозначается Fe?", Answer = "Железо", AcceptableAnswers = "Железо" },
        new() { Id = 1010, Text = "Как зовут героя, который сражался с ветряными мельницами?", Answer = "Дон Кихот", AcceptableAnswers = "Дон Кихот" }
    ];
}
