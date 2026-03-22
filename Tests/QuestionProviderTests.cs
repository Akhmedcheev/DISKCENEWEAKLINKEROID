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

            Assert.Equal(first.Id, afterReload.Id);
        }
        finally
        {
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

            Assert.Equal(first.Id, afterReload.Id);
        }
        finally
        {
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
        var json = JsonSerializer.Serialize(questions);
        File.WriteAllText(Path.Combine(directory, "questions.json"), json);
        File.WriteAllText(Path.Combine(directory, "final_questions.json"), json);
    }

    private sealed class AlwaysFirstRandom : Random
    {
        public override int Next(int maxValue)
        {
            return 0;
        }
    }
}
