using System.Text.Json.Serialization;

namespace WeakestLink.Core.Models;

public sealed class QuestionData
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("answer")]
    public string Answer { get; init; } = string.Empty;

    [JsonPropertyName("acceptableAnswers")]
    public string AcceptableAnswers { get; init; } = string.Empty;

    [JsonPropertyName("round")]
    public int? Round { get; init; }

    [JsonIgnore]
    public int UsageCount { get; set; }

    public IReadOnlyList<string> GetAcceptedAnswers()
    {
        var values = new List<string>();

        if (!string.IsNullOrWhiteSpace(Answer))
        {
            values.Add(Answer.Trim());
        }

        if (!string.IsNullOrWhiteSpace(AcceptableAnswers))
        {
            values.AddRange(
                AcceptableAnswers
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(item => !string.IsNullOrWhiteSpace(item)));
        }

        return values
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public bool MatchesAnswer(string answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return false;
        }

        return GetAcceptedAnswers().Contains(answer.Trim(), StringComparer.OrdinalIgnoreCase);
    }
}
