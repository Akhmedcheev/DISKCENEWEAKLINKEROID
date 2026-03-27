using System.Text.Json;
using WeakestLink.Core.Models;
using WeakestLink.Core.Services;

namespace WeakestLink.Tests;

public sealed class QuestionProviderTests
{
    [Fact]
    public void MissingFiles_FallsBackToDemoContent()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            var provider = new QuestionProvider(tempDirectory);

            Assert.NotEmpty(provider.Questions);
            Assert.NotEmpty(provider.FinalQuestions);
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void GetRandomQuestion_DoesNotRepeatInsideSession()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            WriteQuestions(tempDirectory, [
                new QuestionData { Id = 1, Round = 1, Text = "Q1", Answer = "A1", AcceptableAnswers = "A1" },
                new QuestionData { Id = 2, Round = 1, Text = "Q2", Answer = "A2", AcceptableAnswers = "A2" }
            ]);

            var provider = new QuestionProvider(tempDirectory, new Random(42));
            var first = provider.GetRandomQuestion(1);
            var second = provider.GetRandomQuestion(1);

            Assert.NotEqual(first.Id, second.Id);
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void ResetSession_AllowsQuestionsToRepeatAgain()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            WriteQuestions(tempDirectory, [
                new QuestionData { Id = 1, Round = 1, Text = "Q1", Answer = "A1", AcceptableAnswers = "A1" }
            ]);

            var provider = new QuestionProvider(tempDirectory, new Random(1));
            var first = provider.GetRandomQuestion(1);
            provider.ResetSession();
            var second = provider.GetRandomQuestion(1);

            Assert.Equal(first.Id, second.Id);
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void Reload_ResetsRoundQuestionUsageForCurrentSession()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            WriteQuestions(tempDirectory, [
                new QuestionData { Id = 1, Round = 1, Text = "Q1", Answer = "A1", AcceptableAnswers = "A1" },
                new QuestionData { Id = 2, Round = 1, Text = "Q2", Answer = "A2", AcceptableAnswers = "A2" }
            ]);

            var provider = new QuestionProvider(tempDirectory, new AlwaysFirstRandom());

            var first = provider.GetRandomQuestion(1);
            provider.Reload();
            var afterReload = provider.GetRandomQuestion(1);
            var secondAfterReload = provider.GetRandomQuestion(1);

            Assert.True(first.Id is 1 or 2);
            Assert.Equal(new[] { 1, 2 }, new[] { afterReload.Id, secondAfterReload.Id }.OrderBy(id => id));
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void Reload_ResetsFinalQuestionUsageForCurrentSession()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            WriteQuestions(tempDirectory, [
                new QuestionData { Id = 1001, Text = "F1", Answer = "A1", AcceptableAnswers = "A1" },
                new QuestionData { Id = 1002, Text = "F2", Answer = "A2", AcceptableAnswers = "A2" }
            ]);

            var provider = new QuestionProvider(tempDirectory, new AlwaysFirstRandom());

            var first = provider.GetRandomFinalQuestion();
            provider.Reload();
            var afterReload = provider.GetRandomFinalQuestion();
            var secondAfterReload = provider.GetRandomFinalQuestion();

            Assert.True(first.Id is 1001 or 1002);
            Assert.Equal(new[] { 1001, 1002 }, new[] { afterReload.Id, secondAfterReload.Id }.OrderBy(id => id));
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void BundledQuestionBank_HasExpandedCoverage()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var provider = new QuestionProvider(repoRoot);

        Assert.True(provider.Questions.Count >= 200, "Ожидается крупный банк обычных вопросов.");
        Assert.True(provider.FinalQuestions.Count >= 60, "Ожидается расширенный банк финальных вопросов.");
        Assert.Equal(provider.Questions.Count, provider.Questions.Select(question => question.Id).Distinct().Count());
        Assert.Equal(provider.FinalQuestions.Count, provider.FinalQuestions.Select(question => question.Id).Distinct().Count());
        Assert.Equal(provider.Questions.Count, provider.Questions.Select(question => question.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(provider.FinalQuestions.Count, provider.FinalQuestions.Select(question => question.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var question in provider.Questions)
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Text), $"Вопрос {question.Id} не должен быть пустым.");
            Assert.False(string.IsNullOrWhiteSpace(question.Answer), $"Ответ для вопроса {question.Id} не должен быть пустым.");
            Assert.False(string.IsNullOrWhiteSpace(question.AcceptableAnswers), $"acceptableAnswers для вопроса {question.Id} не должен быть пустым.");
            Assert.Contains(question.Answer, question.AcceptableAnswers, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var question in provider.FinalQuestions)
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Text), $"Финальный вопрос {question.Id} не должен быть пустым.");
            Assert.False(string.IsNullOrWhiteSpace(question.Answer), $"Ответ для финального вопроса {question.Id} не должен быть пустым.");
            Assert.False(string.IsNullOrWhiteSpace(question.AcceptableAnswers), $"acceptableAnswers для финального вопроса {question.Id} не должен быть пустым.");
            Assert.Contains(question.Answer, question.AcceptableAnswers, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var round in Enumerable.Range(1, 7))
        {
            var count = provider.Questions.Count(question => question.Round == round || question.Round is null);
            Assert.True(count >= 30, $"Раунд {round} должен иметь минимум 30 вопросов, сейчас {count}.");
        }
    }

    [Fact]
    public void Provider_InitializesSqliteDatabase()
    {
        var tempDirectory = CreateTempDirectory();

        try
        {
            _ = new QuestionProvider(tempDirectory);

            Assert.True(File.Exists(Path.Combine(tempDirectory, "weakestlink.db")));
        }
        finally
        {
            DatabaseService.Close();
            Directory.Delete(tempDirectory, true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void WriteQuestions(string directory, IReadOnlyList<QuestionData> questions)
    {
        var roundJson = JsonSerializer.Serialize(questions);
        var finalJson = JsonSerializer.Serialize(
            questions.Select(question => new QuestionData
            {
                Id = question.Id >= 1000 ? question.Id : question.Id + 1000,
                Text = question.Text,
                Answer = question.Answer,
                AcceptableAnswers = question.AcceptableAnswers
            }));
        File.WriteAllText(Path.Combine(directory, "questions.json"), roundJson);
        File.WriteAllText(Path.Combine(directory, "final_questions.json"), finalJson);
    }

    private sealed class AlwaysFirstRandom : Random
    {
        public override int Next(int maxValue)
        {
            return 0;
        }
    }
}
