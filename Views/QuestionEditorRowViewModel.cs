using WeakestLink.Core.Models;

namespace WeakestLink.Views;

public sealed class QuestionEditorRowViewModel : ObservableObject
{
    private int _displayIndex;
    private int _id;
    private int? _roundNumber;
    private bool _isFinal;
    private string _questionText = string.Empty;
    private string _answer = string.Empty;
    private string _acceptableAnswers = string.Empty;

    public int DisplayIndex
    {
        get => _displayIndex;
        set => SetProperty(ref _displayIndex, value);
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public int? RoundNumber
    {
        get => _roundNumber;
        set
        {
            if (SetProperty(ref _roundNumber, value))
            {
                OnPropertyChanged(nameof(RoundDisplay));
            }
        }
    }

    public bool IsFinal
    {
        get => _isFinal;
        set
        {
            if (SetProperty(ref _isFinal, value))
            {
                OnPropertyChanged(nameof(RoundDisplay));
            }
        }
    }

    public string QuestionText
    {
        get => _questionText;
        set => SetProperty(ref _questionText, value);
    }

    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }

    public string AcceptableAnswers
    {
        get => _acceptableAnswers;
        set => SetProperty(ref _acceptableAnswers, value);
    }

    public string RoundDisplay => IsFinal ? "F" : (RoundNumber?.ToString() ?? "—");

    public QuestionData ToQuestionData() =>
        new()
        {
            Id = Id,
            Round = IsFinal ? null : RoundNumber,
            Text = QuestionText.Trim(),
            Answer = Answer.Trim(),
            AcceptableAnswers = AcceptableAnswers.Trim()
        };
}
