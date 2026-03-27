using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WeakestLink.Core.Models;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private const int QuestionEditorPageSize = 8;
    private const double QuestionEditorHeaderHeight = 44;
    private const double QuestionEditorRowHeight = 42;
    private int _questionEditorPageIndex;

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

        ApplyQuestionFilter(preserveId, preserveIsFinal);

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
        => ApplyQuestionFilter(null, null, resetPage: false);

    private void ApplyQuestionFilter(int? focusId, bool? focusIsFinal, bool resetPage = false)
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
                    row.AcceptableAnswers.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    row.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    row.RoundDisplay.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (row.IsFinal && "финал".Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        var orderedRows = rows
            .OrderBy(row => row.IsFinal ? 1 : 0)
            .ThenBy(row => row.RoundNumber ?? 99)
            .ThenBy(row => row.Id)
            .ToList();

        if (resetPage)
        {
            _questionEditorPageIndex = 0;
        }

        if (focusId.HasValue)
        {
            var focusIndex = orderedRows.FindIndex(
                row => row.Id == focusId.Value &&
                    row.IsFinal == (focusIsFinal ?? false));
            if (focusIndex >= 0)
            {
                _questionEditorPageIndex = focusIndex / QuestionEditorPageSize;
            }
        }

        var pageCount = Math.Max(1, (int)Math.Ceiling(orderedRows.Count / (double)QuestionEditorPageSize));
        _questionEditorPageIndex = Math.Clamp(_questionEditorPageIndex, 0, pageCount - 1);
        var pageStart = _questionEditorPageIndex * QuestionEditorPageSize;
        var pageRows = orderedRows
            .Skip(pageStart)
            .Take(QuestionEditorPageSize)
            .ToList();

        _filteredQuestionRows.Clear();
        for (var index = 0; index < pageRows.Count; index++)
        {
            pageRows[index].DisplayIndex = pageStart + index + 1;
            _filteredQuestionRows.Add(pageRows[index]);
        }

        TxtQuestionDatabaseCount.Text = string.IsNullOrWhiteSpace(search)
            ? $"{_questionRows.Count} вопросов"
            : $"{orderedRows.Count} из {_questionRows.Count} вопросов";

        BtnQuestionDelete.IsEnabled = _selectedQuestionRow is not null &&
            _filteredQuestionRows.Contains(_selectedQuestionRow);

        UpdateQuestionSearchClearButtonState();
        UpdateQuestionFilterButtons();
        RefreshQuestionPagination(pageCount, orderedRows.Count);
    }

    private void RefreshQuestionPagination(int pageCount, int totalRows)
    {
        QuestionsEditorDataGrid.Height = double.NaN;
        TxtQuestionPageInfo.Text = totalRows == 0
            ? "Стр. 0/0"
            : $"Стр. {_questionEditorPageIndex + 1}/{pageCount}";

        var hasPreviousPage = _questionEditorPageIndex > 0;
        var hasNextPage = _questionEditorPageIndex < pageCount - 1;
        BtnQuestionPagePrevious.IsEnabled = hasPreviousPage;
        BtnQuestionPagePrevious.IsHitTestVisible = hasPreviousPage;
        BtnQuestionPagePrevious.Opacity = hasPreviousPage ? 1 : 0.82;
        BtnQuestionPageNext.IsEnabled = hasNextPage;
        BtnQuestionPageNext.IsHitTestVisible = hasNextPage;
        BtnQuestionPageNext.Opacity = hasNextPage ? 1 : 0.82;
    }

    private void UpdateQuestionFilterButtons()
    {
        var activeStyle = (Style)FindResource("QuestionEditorFilterPillActive");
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
            normalized.Equals("Ф", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("8", StringComparison.OrdinalIgnoreCase) ||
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
        var usedIds = _questionRows
            .Select(row => row.Id)
            .ToHashSet();

        var candidate = isFinal
            ? Math.Max(
                1001,
                _questionRows
                    .Where(row => row.IsFinal)
                    .Select(row => row.Id)
                    .DefaultIfEmpty(1000)
                    .Max() + 1)
            : Math.Max(
                1,
                _questionRows
                    .Where(row => !row.IsFinal)
                    .Select(row => row.Id)
                    .DefaultIfEmpty(0)
                    .Max() + 1);

        while (usedIds.Contains(candidate))
        {
            candidate++;
        }

        return candidate;
    }

    private static string NormalizeQuestionIdentity(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(
            ' ',
            value
                .Trim()
                .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
    }

    private static IReadOnlyList<string> SplitAcceptableAnswers(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Replace("\r", string.Empty)
            .Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .ToArray();
    }

    private static string NormalizeAcceptableAnswers(string answer, string acceptableAnswers)
    {
        var values = new List<string>();

        if (!string.IsNullOrWhiteSpace(answer))
        {
            values.Add(answer.Trim());
        }

        values.AddRange(SplitAcceptableAnswers(acceptableAnswers));

        return string.Join(
            ',',
            values.Distinct(StringComparer.OrdinalIgnoreCase));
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

        foreach (var row in _questionRows.OrderBy(row => row.Id))
        {
            if (string.IsNullOrWhiteSpace(row.QuestionText))
            {
                warnings.Add($"Вопрос #{row.Id}: пустой текст вопроса.");
            }

            if (string.IsNullOrWhiteSpace(row.Answer))
            {
                warnings.Add($"Вопрос #{row.Id}: пустой ответ.");
            }

            if (!row.IsFinal && row.RoundNumber is not >= 1 and <= 7)
            {
                warnings.Add($"Вопрос #{row.Id}: указан некорректный раунд.");
            }

            var rawAcceptedAnswers = SplitAcceptableAnswers(row.AcceptableAnswers);
            var uniqueAcceptedAnswers = rawAcceptedAnswers
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            if (rawAcceptedAnswers.Count != uniqueAcceptedAnswers)
            {
                warnings.Add($"Вопрос #{row.Id}: в допущениях есть дубликаты.");
            }

            if (string.IsNullOrWhiteSpace(NormalizeAcceptableAnswers(row.Answer, row.AcceptableAnswers)))
            {
                warnings.Add($"Вопрос #{row.Id}: не удалось собрать допустимые ответы.");
            }
        }

        foreach (var duplicateIdGroup in _questionRows
                     .GroupBy(row => row.Id)
                     .Where(group => group.Count() > 1)
                     .OrderBy(group => group.Key))
        {
            warnings.Add(
                $"Повторяющийся ID {duplicateIdGroup.Key}: {string.Join(", ", duplicateIdGroup.Select(row => row.RoundDisplay))}.");
        }

        foreach (var duplicateQuestionGroup in _questionRows
                     .Where(row =>
                         !string.IsNullOrWhiteSpace(row.QuestionText) &&
                         !string.IsNullOrWhiteSpace(row.Answer))
                     .GroupBy(row => new
                     {
                         row.IsFinal,
                         row.RoundNumber,
                         Question = NormalizeQuestionIdentity(row.QuestionText),
                         Answer = NormalizeQuestionIdentity(row.Answer)
                     })
                     .Where(group => group.Count() > 1)
                     .OrderBy(group => group.Key.IsFinal ? 1 : 0)
                     .ThenBy(group => group.Key.RoundNumber ?? 99)
                     .ThenBy(group => group.Key.Question, StringComparer.OrdinalIgnoreCase))
        {
            var scope = duplicateQuestionGroup.Key.IsFinal
                ? "Финал"
                : $"Раунд {duplicateQuestionGroup.Key.RoundNumber}";
            warnings.Add(
                $"{scope}: найден дубликат вопросов ({string.Join(", ", duplicateQuestionGroup.Select(row => $"#{row.Id}"))}).");
        }

        return warnings;
    }

    private bool HandleQuestionEditorHotkeys(KeyEventArgs e)
    {
        if (!string.Equals(_currentView, "Editor", StringComparison.Ordinal))
        {
            return false;
        }

        var isTextInputFocused = Keyboard.FocusedElement is TextBox;
        var modifiers = Keyboard.Modifiers;

        if (modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            TxtQuestionSearch.Focus();
            TxtQuestionSearch.SelectAll();
            return true;
        }

        if (modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            BtnQuestionAdd_Click(BtnQuestionAdd, new RoutedEventArgs());
            return true;
        }

        if (modifiers == ModifierKeys.Control && e.Key == Key.S)
        {
            BtnQuestionSave_Click(BtnQuestionSave, new RoutedEventArgs());
            return true;
        }

        if (modifiers == ModifierKeys.None && e.Key == Key.F5)
        {
            BtnQuestionReload_Click(BtnQuestionReload, new RoutedEventArgs());
            return true;
        }

        if (modifiers == ModifierKeys.None && e.Key == Key.PageUp && BtnQuestionPagePrevious.IsEnabled)
        {
            BtnQuestionPagePrevious_Click(BtnQuestionPagePrevious, new RoutedEventArgs());
            return true;
        }

        if (modifiers == ModifierKeys.None && e.Key == Key.PageDown && BtnQuestionPageNext.IsEnabled)
        {
            BtnQuestionPageNext_Click(BtnQuestionPageNext, new RoutedEventArgs());
            return true;
        }

        if (modifiers == ModifierKeys.None && e.Key == Key.Escape && !isTextInputFocused)
        {
            QuestionsEditorDataGrid.UnselectAll();
            ClearQuestionForm();
            TxtQuestionInput.Focus();
            return true;
        }

        if (modifiers == ModifierKeys.None &&
            e.Key == Key.Delete &&
            !isTextInputFocused &&
            _selectedQuestionRow is not null)
        {
            BtnQuestionDelete_Click(BtnQuestionDelete, new RoutedEventArgs());
            return true;
        }

        return false;
    }

    private void BtnFilterAllQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "All";
        ApplyQuestionFilter(null, null, resetPage: true);
    }

    private void BtnFilterRoundsQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "Rounds";
        ApplyQuestionFilter(null, null, resetPage: true);
    }

    private void BtnFilterFinalQuestions_Click(object sender, RoutedEventArgs e)
    {
        _editorFilter = "Final";
        ApplyQuestionFilter(null, null, resetPage: true);
    }

    private void TxtQuestionSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyQuestionFilter(null, null, resetPage: true);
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
        BtnQuestionSearchClear.Opacity = hasSearch ? 1 : 0.82;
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
            ObsidianMessageBox.Show(this, "Сначала выберите запись в таблице.", "Редактор вопросов");
            return;
        }

        var deleteQuestionText = _selectedQuestionRow.QuestionText.Length > 80
            ? $"{_selectedQuestionRow.QuestionText[..77]}..."
            : _selectedQuestionRow.QuestionText;
        if (!ObsidianMessageBox.Confirm(
                this,
                $"Удалить вопрос #{_selectedQuestionRow.Id}?\n\n{deleteQuestionText}",
                "Редактор вопросов"))
        {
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
        _questionEditorPageIndex = 0;
        LoadEditorRows();
        AppendLog("База вопросов перечитана с диска.");
    }

    private void BtnQuestionPagePrevious_Click(object sender, RoutedEventArgs e)
    {
        if (_questionEditorPageIndex <= 0)
        {
            return;
        }

        _questionEditorPageIndex--;
        ApplyQuestionFilter();
        QuestionsEditorDataGrid.UnselectAll();
    }

    private void BtnQuestionPageNext_Click(object sender, RoutedEventArgs e)
    {
        _questionEditorPageIndex++;
        ApplyQuestionFilter();
        QuestionsEditorDataGrid.UnselectAll();
    }

    private void BtnQuestionValidate_Click(object sender, RoutedEventArgs e)
    {
        var warnings = BuildQuestionWarnings();
        if (warnings.Count == 0)
        {
            ObsidianMessageBox.Show(this, "База вопросов выглядит корректно.", "Проверка базы");
            AppendLog("Проверка базы вопросов: замечаний нет.");
            return;
        }

        ObsidianMessageBox.Warn(this, string.Join(Environment.NewLine, warnings), "Проверка базы");
        AppendLog($"Проверка базы вопросов: {warnings.Count} замечаний.");
    }

    private void BtnQuestionSave_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtQuestionInput.Text) ||
            string.IsNullOrWhiteSpace(TxtAnswerInput.Text))
        {
            ObsidianMessageBox.Show(this, "Заполните вопрос и ответ.", "Редактор вопросов");
            return;
        }

        if (!TryParseQuestionRound(TxtRoundInput.Text, out var isFinal, out var roundNumber))
        {
            ObsidianMessageBox.Show(this, "Укажите раунд от 1 до 7 или F для финала.", "Редактор вопросов");
            return;
        }

        var questionText = TxtQuestionInput.Text.Trim();
        var answer = TxtAnswerInput.Text.Trim();
        var acceptableAnswers = NormalizeAcceptableAnswers(answer, TxtAcceptableAnswersInput.Text);
        TxtAcceptableAnswersInput.Text = acceptableAnswers;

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
