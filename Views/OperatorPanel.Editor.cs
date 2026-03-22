using System.Windows;
using System.Windows.Controls;
using WeakestLink.Core.Models;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private void LoadEditorRows(int? preserveId = null, bool? preserveIsFinal = null)
    {
        _questionRows.Clear();

        foreach (var question in _questionProvider.Questions.OrderBy(question => question.Id))
        {
            _questionRows.Add(CreateQuestionRow(question, isFinal: false));
        }

        foreach (var question in _questionProvider.FinalQuestions.OrderBy(question => question.Id))
        {
            _questionRows.Add(CreateQuestionRow(question, isFinal: true));
        }

        ApplyQuestionFilter();

        if (preserveId.HasValue)
        {
            var match = _filteredQuestionRows.FirstOrDefault(
                row => row.Id == preserveId.Value &&
                    row.IsFinal == (preserveIsFinal ?? false));

            if (match is not null)
            {
                QuestionsEditorDataGrid.SelectedItem = match;
                QuestionsEditorDataGrid.ScrollIntoView(match);
                PopulateQuestionForm(match);
                return;
            }
        }

        ClearQuestionForm();
    }

    private static QuestionEditorRowViewModel CreateQuestionRow(QuestionData question, bool isFinal) =>
        new()
        {
            Id = question.Id,
            IsFinal = isFinal,
            RoundNumber = isFinal ? null : question.Round,
            QuestionText = question.Text,
            Answer = question.Answer,
            AcceptableAnswers = question.AcceptableAnswers
        };

    private void ApplyQuestionFilter()
    {
        IEnumerable<QuestionEditorRowViewModel> rows = _questionRows;

        rows = _editorFilter switch
        {
            "Rounds" => rows.Where(row => !row.IsFinal),
            "Final" => rows.Where(row => row.IsFinal),
            _ => rows
        };

        var search = TxtQuestionSearch?.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(search))
        {
            rows = rows.Where(
                row => row.QuestionText.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    row.Answer.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    row.AcceptableAnswers.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var orderedRows = rows
            .OrderBy(row => row.IsFinal ? 1 : 0)
            .ThenBy(row => row.RoundNumber ?? 99)
            .ThenBy(row => row.Id)
            .ToList();

        _filteredQuestionRows.Clear();
        for (var index = 0; index < orderedRows.Count; index++)
        {
            orderedRows[index].DisplayIndex = index + 1;
            _filteredQuestionRows.Add(orderedRows[index]);
        }

        TxtQuestionDatabaseCount.Text = string.IsNullOrWhiteSpace(search)
            ? $"{_questionRows.Count} вопросов"
            : $"{orderedRows.Count} из {_questionRows.Count} вопросов";

        BtnQuestionDelete.IsEnabled = _selectedQuestionRow is not null &&
            _filteredQuestionRows.Contains(_selectedQuestionRow);

        UpdateQuestionSearchClearButtonState();
        UpdateQuestionFilterButtons();
    }

    private void UpdateQuestionFilterButtons()
    {
        var activeStyle = (Style)FindResource("SmallPillButtonActive");
        var inactiveStyle = (Style)FindResource("SmallPillButton");

        BtnFilterAllQuestions.Style = _editorFilter == "All" ? activeStyle : inactiveStyle;
        BtnFilterRoundsQuestions.Style = _editorFilter == "Rounds" ? activeStyle : inactiveStyle;
        BtnFilterFinalQuestions.Style = _editorFilter == "Final" ? activeStyle : inactiveStyle;
    }

    private void PopulateQuestionForm(QuestionEditorRowViewModel row)
    {
        _selectedQuestionRow = row;
        TxtQuestionInput.Text = row.QuestionText;
        TxtAnswerInput.Text = row.Answer;
        TxtAcceptableAnswersInput.Text = row.AcceptableAnswers;
        TxtRoundInput.Text = row.IsFinal ? "F" : row.RoundNumber?.ToString() ?? string.Empty;
        TxtQuestionEditorMode.Text = $"Редактирование #{row.Id}";
        BtnQuestionDelete.IsEnabled = true;
    }

    private void ClearQuestionForm()
    {
        _selectedQuestionRow = null;
        TxtQuestionInput.Text = string.Empty;
        TxtAnswerInput.Text = string.Empty;
        TxtAcceptableAnswersInput.Text = string.Empty;
        TxtRoundInput.Text = _editorFilter == "Final" ? "F" : "1";
        TxtQuestionEditorMode.Text = "Новая запись";
        BtnQuestionDelete.IsEnabled = false;
    }

    private void PersistQuestionDatabase(int? preserveId = null, bool? preserveIsFinal = null)
    {
        var roundQuestions = _questionRows
            .Where(row => !row.IsFinal)
            .Select(row => row.ToQuestionData())
            .ToList();

        var finalQuestions = _questionRows
            .Where(row => row.IsFinal)
            .Select(row => row.ToQuestionData())
            .ToList();

        _questionProvider.SaveQuestions(roundQuestions, finalQuestions);
        RefreshChrome();
        LoadEditorRows(preserveId, preserveIsFinal);
    }

    private static bool TryParseQuestionRound(
        string? value,
        out bool isFinal,
        out int? roundNumber)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Equals("F", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("финал", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("final", StringComparison.OrdinalIgnoreCase))
        {
            isFinal = true;
            roundNumber = null;
            return true;
        }

        if (int.TryParse(normalized, out var parsedRound) &&
            parsedRound is >= 1 and <= 7)
        {
            isFinal = false;
            roundNumber = parsedRound;
            return true;
        }

        isFinal = false;
        roundNumber = null;
        return false;
    }

    private int GetNextQuestionId(bool isFinal)
    {
        var existingIds = _questionRows
            .Where(row => row.IsFinal == isFinal)
            .Select(row => row.Id);

        if (!existingIds.Any())
        {
            return isFinal ? 1001 : 1;
        }

        return existingIds.Max() + 1;
    }

    private IReadOnlyList<string> BuildQuestionWarnings()
    {
        var warnings = new List<string>();

        for (var round = 1; round <= 7; round++)
        {
            var count = _questionRows.Count(row => !row.IsFinal && row.RoundNumber == round);
            if (count < 5)
            {
                warnings.Add($"Раунд {round}: мало вопросов ({count}).");
            }
        }

        var finalCount = _questionRows.Count(row => row.IsFinal);
        if (finalCount < 10)
        {
            warnings.Add($"Финал: мало вопросов ({finalCount}).");
        }

        return warnings;
    }

    private void BtnFilterAllQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "All";
        ApplyQuestionFilter();
    }

    private void BtnFilterRoundsQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "Rounds";
        ApplyQuestionFilter();
    }

    private void BtnFilterFinalQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "Final";
        ApplyQuestionFilter();
    }

    private void TxtQuestionSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyQuestionFilter();
    }

    private void BtnQuestionSearchClear_Click(object sender, RoutedEventArgs e)
    {
        TxtQuestionSearch.Clear();
        TxtQuestionSearch.Focus();
    }

    private void UpdateQuestionSearchClearButtonState()
    {
        var hasSearch = !string.IsNullOrWhiteSpace(TxtQuestionSearch?.Text);
        BtnQuestionSearchClear.IsEnabled = hasSearch;
        BtnQuestionSearchClear.Opacity = hasSearch ? 1 : 0.45;
    }

    private void QuestionsEditorDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (QuestionsEditorDataGrid.SelectedItem is QuestionEditorRowViewModel row)
        {
            PopulateQuestionForm(row);
            return;
        }

        _selectedQuestionRow = null;
        TxtQuestionEditorMode.Text = "Новая запись";
        BtnQuestionDelete.IsEnabled = false;
    }

    private void BtnQuestionAdd_Click(object sender, RoutedEventArgs e)
    {
        QuestionsEditorDataGrid.UnselectAll();
        ClearQuestionForm();
        TxtQuestionInput.Focus();
    }

    private void BtnQuestionDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedQuestionRow is null)
        {
            MessageBox.Show(this, "Сначала выберите запись в таблице.", "Редактор вопросов", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var targetId = _selectedQuestionRow.Id;
        _questionRows.Remove(_selectedQuestionRow);
        PersistQuestionDatabase();
        AppendLog($"Удалён вопрос #{targetId}.");
    }

    private void BtnQuestionReload_Click(object sender, RoutedEventArgs e)
    {
        _questionProvider.Reload();
        LoadEditorRows();
        AppendLog("База вопросов перечитана с диска.");
    }

    private void BtnQuestionValidate_Click(object sender, RoutedEventArgs e)
    {
        var warnings = BuildQuestionWarnings();
        if (warnings.Count == 0)
        {
            MessageBox.Show(this, "База вопросов выглядит корректно.", "Проверка базы", MessageBoxButton.OK, MessageBoxImage.Information);
            AppendLog("Проверка базы вопросов: замечаний нет.");
            return;
        }

        MessageBox.Show(this, string.Join(Environment.NewLine, warnings), "Проверка базы", MessageBoxButton.OK, MessageBoxImage.Warning);
        AppendLog($"Проверка базы вопросов: {warnings.Count} замечаний.");
    }

    private void BtnQuestionSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtQuestionInput.Text) ||
            string.IsNullOrWhiteSpace(TxtAnswerInput.Text))
        {
            MessageBox.Show(this, "Заполните вопрос и ответ.", "Редактор вопросов", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!TryParseQuestionRound(TxtRoundInput.Text, out var isFinal, out var roundNumber))
        {
            MessageBox.Show(this, "Укажите раунд от 1 до 7 или F для финала.", "Редактор вопросов", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var questionText = TxtQuestionInput.Text.Trim();
        var answer = TxtAnswerInput.Text.Trim();
        var acceptableAnswers = TxtAcceptableAnswersInput.Text.Trim();

        if (_selectedQuestionRow is null)
        {
            _selectedQuestionRow = new QuestionEditorRowViewModel
            {
                Id = GetNextQuestionId(isFinal),
                IsFinal = isFinal,
                RoundNumber = roundNumber,
                QuestionText = questionText,
                Answer = answer,
                AcceptableAnswers = acceptableAnswers
            };

            _questionRows.Add(_selectedQuestionRow);
        }
        else
        {
            _selectedQuestionRow.IsFinal = isFinal;
            _selectedQuestionRow.RoundNumber = roundNumber;
            _selectedQuestionRow.QuestionText = questionText;
            _selectedQuestionRow.Answer = answer;
            _selectedQuestionRow.AcceptableAnswers = acceptableAnswers;
        }

        PersistQuestionDatabase(_selectedQuestionRow.Id, _selectedQuestionRow.IsFinal);
        AppendLog($"Сохранён вопрос #{_selectedQuestionRow.Id}.");
    }
}
