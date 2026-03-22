using System.IO;
using System.Text.Json;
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

    private List<QuestionData> _questions = [];
    private List<QuestionData> _finalQuestions = [];

    public QuestionProvider(string? rootPath = null, Random? random = null)
    {
        RootPath = rootPath ?? AppContext.BaseDirectory;
        _random = random ?? Random.Shared;
        Reload();
    }

    public string RootPath { get; }

    public IReadOnlyList<QuestionData> Questions => _questions;

    public IReadOnlyList<QuestionData> FinalQuestions => _finalQuestions;

    public void Reload()
    {
        _questions = LoadQuestionsFromFile(
            Path.Combine(RootPath, "questions.json"),
            BuildDemoRoundQuestions());

        _finalQuestions = LoadQuestionsFromFile(
            Path.Combine(RootPath, "final_questions.json"),
            BuildDemoFinalQuestions());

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

        Directory.CreateDirectory(RootPath);
        File.WriteAllText(
            Path.Combine(RootPath, "questions.json"),
            JsonSerializer.Serialize(roundQuestions, _writeJsonOptions));
        File.WriteAllText(
            Path.Combine(RootPath, "final_questions.json"),
            JsonSerializer.Serialize(duelQuestions, _writeJsonOptions));

        _questions = roundQuestions;
        _finalQuestions = duelQuestions;
        ResetSession();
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
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[_random.Next(candidates.Count)];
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
