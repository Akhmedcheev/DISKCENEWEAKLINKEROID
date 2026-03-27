using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private readonly ObservableCollection<SessionArchiveEntryViewModel> _sessionArchiveEntries = [];
    private readonly ObservableCollection<SessionArchivePlayerRowViewModel> _sessionArchivePlayerRows = [];
    private SessionArchiveEntryViewModel? _selectedSessionArchiveEntry;

    private sealed record SessionArchivePlayerRowViewModel(
        int Slot,
        string Outcome,
        string Name,
        string Meta,
        int PlayedRounds,
        int CorrectAnswers,
        int IncorrectAnswers,
        int Passes,
        string BankedMoney,
        string TotalLosses,
        string FinalScore,
        string FinalSeries);

    private sealed record SessionArchiveReportData(
        DateTime? GeneratedAt,
        string GeneratedAtText,
        string WinnerName,
        string RunnerUpName,
        string FinalScore,
        string Winnings,
        string Preset,
        int RoundsPlayed,
        int PlayerCount,
        IReadOnlyList<SessionArchivePlayerRowViewModel> PlayerRows);

    private sealed record SessionArchiveEntryViewModel(
        string Key,
        string DisplayTitle,
        string DisplaySubtitle,
        string GeneratedAtLabel,
        string FormatLabel,
        string PrimaryFilePath,
        string FolderPath,
        string? HtmlPath,
        string? CsvPath,
        DateTime SortAt,
        SessionArchiveReportData? ReportData,
        string ErrorText);

    private void InitializeSessionArchiveView()
    {
        SessionArchiveList.ItemsSource = _sessionArchiveEntries;
        SessionArchivePlayersDataGrid.ItemsSource = _sessionArchivePlayerRows;
        RefreshSessionArchiveState();
    }

    private void BtnNavSessions_Click(object sender, RoutedEventArgs e)
    {
        RefreshSessionArchiveState();
        OpenView("Sessions");
    }

    private void BtnRefreshSessionArchive_Click(object sender, RoutedEventArgs e)
    {
        RefreshSessionArchiveState();
        ShowFooterSuccess("Архив сессий обновлён.", "АРХИВ");
    }

    private void BtnOpenSessionReportsFolder_Click(object sender, RoutedEventArgs e)
    {
        OpenPathInExplorer(ResolvePrimarySessionArchiveFolder());
    }

    private void BtnOpenSelectedSessionFile_Click(object sender, RoutedEventArgs e)
    {
        var path = _selectedSessionArchiveEntry?.HtmlPath
            ?? _selectedSessionArchiveEntry?.CsvPath
            ?? _selectedSessionArchiveEntry?.PrimaryFilePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        OpenPathInShell(path);
    }

    private void BtnOpenSelectedSessionFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = _selectedSessionArchiveEntry?.PrimaryFilePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        RevealFileInExplorer(path);
    }

    private void SessionArchiveList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplySessionArchiveSelection(SessionArchiveList.SelectedItem as SessionArchiveEntryViewModel);
    }

    private void RefreshSessionArchiveState()
    {
        var previousKey = _selectedSessionArchiveEntry?.Key;
        var entries = LoadSessionArchiveEntries();

        _sessionArchiveEntries.Clear();
        foreach (var entry in entries)
        {
            _sessionArchiveEntries.Add(entry);
        }

        TxtSessionArchiveCountBadge.Text = entries.Count.ToString(CultureInfo.InvariantCulture);
        TxtSessionArchiveLead.Text = entries.Count == 0
            ? "Архив пока пуст. После сохранения HTML или таблицы по игре они появятся здесь."
            : $"Найдено {entries.Count} рапорт(ов). Выберите нужную игру, чтобы открыть таблицу игроков.";
        TxtSessionArchivePrimaryFolder.Text = ResolvePrimarySessionArchiveFolder();
        SessionArchiveListEmptyState.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SessionArchiveList.Visibility = entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        if (entries.Count == 0)
        {
            SessionArchiveList.SelectedItem = null;
            ApplySessionArchiveSelection(null);
            RefreshSessionArchiveSidebar();
            return;
        }

        var selectedEntry = entries.FirstOrDefault(entry => entry.Key == previousKey) ?? entries[0];
        SessionArchiveList.SelectedItem = selectedEntry;
        SessionArchiveList.ScrollIntoView(selectedEntry);
        ApplySessionArchiveSelection(selectedEntry);
        RefreshSessionArchiveSidebar();
    }

    private IReadOnlyList<SessionArchiveEntryViewModel> LoadSessionArchiveEntries()
    {
        var groupedReports = EnumerateSessionReportFiles()
            .GroupBy(path => $"{Path.GetDirectoryName(path)}|{Path.GetFileNameWithoutExtension(path)}", StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var entries = new List<SessionArchiveEntryViewModel>();
        foreach (var group in groupedReports)
        {
            var csvPath = group.FirstOrDefault(path => path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase));
            var htmlPath = group.FirstOrDefault(path => path.EndsWith(".html", StringComparison.OrdinalIgnoreCase));
            var primaryPath = csvPath ?? htmlPath ?? group.First();

            SessionArchiveReportData? reportData = null;
            var errorText = string.Empty;

            if (!string.IsNullOrWhiteSpace(csvPath))
            {
                TryLoadSessionArchiveCsv(csvPath, out reportData, out errorText);
            }

            if (reportData is null && !string.IsNullOrWhiteSpace(htmlPath))
            {
                TryLoadSessionArchiveHtml(htmlPath, out reportData, out errorText);
            }

            var sortAt = reportData?.GeneratedAt ?? group.Max(path => File.GetLastWriteTime(path));
            var displayTitle = !string.IsNullOrWhiteSpace(reportData?.WinnerName)
                ? reportData!.WinnerName
                : Path.GetFileNameWithoutExtension(primaryPath);

            var subtitleParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(reportData?.FinalScore) && reportData.FinalScore != "—")
            {
                subtitleParts.Add($"Финал {reportData.FinalScore}");
            }

            if (!string.IsNullOrWhiteSpace(reportData?.Winnings) && reportData.Winnings != "—")
            {
                subtitleParts.Add(reportData.Winnings);
            }

            if (!string.IsNullOrWhiteSpace(reportData?.RunnerUpName) && reportData.RunnerUpName != "—")
            {
                subtitleParts.Add($"vs {reportData.RunnerUpName}");
            }

            var displaySubtitle = subtitleParts.Count > 0
                ? string.Join(" • ", subtitleParts)
                : Path.GetFileName(primaryPath);

            entries.Add(new SessionArchiveEntryViewModel(
                Key: group.Key,
                DisplayTitle: displayTitle,
                DisplaySubtitle: displaySubtitle,
                GeneratedAtLabel: reportData?.GeneratedAtText ?? sortAt.ToString("dd.MM.yyyy HH:mm", RuCulture),
                FormatLabel: BuildSessionArchiveFormatLabel(csvPath, htmlPath),
                PrimaryFilePath: primaryPath,
                FolderPath: Path.GetDirectoryName(primaryPath) ?? ResolvePrimarySessionArchiveFolder(),
                HtmlPath: htmlPath,
                CsvPath: csvPath,
                SortAt: sortAt,
                ReportData: reportData,
                ErrorText: errorText));
        }

        return entries
            .OrderByDescending(entry => entry.SortAt)
            .ToArray();
    }

    private void ApplySessionArchiveSelection(SessionArchiveEntryViewModel? entry)
    {
        _selectedSessionArchiveEntry = entry;
        _sessionArchivePlayerRows.Clear();

        BtnOpenSelectedSessionFile.IsEnabled = entry is not null;
        BtnOpenSelectedSessionFile.IsHitTestVisible = entry is not null;
        BtnOpenSelectedSessionFile.Opacity = entry is not null ? 1 : 0.82;
        BtnOpenSelectedSessionFolder.IsEnabled = entry is not null;
        BtnOpenSelectedSessionFolder.IsHitTestVisible = entry is not null;
        BtnOpenSelectedSessionFolder.Opacity = entry is not null ? 1 : 0.82;

        if (entry?.ReportData is null)
        {
            TxtSessionArchiveSelectedTitle.Text = entry is null ? "Выберите рапорт" : entry.DisplayTitle;
            TxtSessionArchiveSelectedMeta.Text = entry is null
                ? "Слева появится список завершённых сессий."
                : $"{entry.GeneratedAtLabel} • {Path.GetFileName(entry.PrimaryFilePath)}";
            TxtSessionArchiveWinnerValue.Text = "—";
            TxtSessionArchiveRunnerUpValue.Text = "—";
            TxtSessionArchiveScoreValue.Text = "—";
            TxtSessionArchiveWinningsValue.Text = "—";
            TxtSessionArchivePresetValue.Text = "Пресет: —";
            TxtSessionArchiveRoundsValue.Text = "Раундов: —";
            TxtSessionArchivePlayersValue.Text = "Игроков: —";
            TxtSessionArchiveSourceValue.Text = $"Источник: {(entry?.FormatLabel ?? "—")}";
            TxtSessionArchivePreviewEmptyText.Text = entry is null
                ? "Выберите файл слева, и здесь откроется состав и статистика игроков."
                : string.IsNullOrWhiteSpace(entry.ErrorText)
                    ? "У этого рапорта не удалось прочитать табличные данные. Файл можно открыть напрямую."
                    : entry.ErrorText;
            SessionArchivePreviewEmptyState.Visibility = Visibility.Visible;
            SessionArchivePlayersDataGrid.Visibility = Visibility.Collapsed;
            RefreshSessionArchiveSidebar();
            return;
        }

        var report = entry.ReportData;
        TxtSessionArchiveSelectedTitle.Text = entry.DisplayTitle;
        TxtSessionArchiveSelectedMeta.Text = $"{report.GeneratedAtText} • {Path.GetFileName(entry.PrimaryFilePath)}";
        TxtSessionArchiveWinnerValue.Text = DisplayArchiveValue(report.WinnerName);
        TxtSessionArchiveRunnerUpValue.Text = DisplayArchiveValue(report.RunnerUpName);
        TxtSessionArchiveScoreValue.Text = DisplayArchiveValue(report.FinalScore);
        TxtSessionArchiveWinningsValue.Text = DisplayArchiveValue(report.Winnings);
        TxtSessionArchivePresetValue.Text = $"Пресет: {DisplayArchiveValue(report.Preset)}";
        TxtSessionArchiveRoundsValue.Text = $"Раундов: {report.RoundsPlayed}";
        TxtSessionArchivePlayersValue.Text = $"Игроков: {report.PlayerCount}";
        TxtSessionArchiveSourceValue.Text = $"Источник: {entry.FormatLabel}";
        SessionArchivePreviewEmptyState.Visibility = Visibility.Collapsed;
        SessionArchivePlayersDataGrid.Visibility = Visibility.Visible;

        foreach (var playerRow in report.PlayerRows)
        {
            _sessionArchivePlayerRows.Add(playerRow);
        }

        RefreshSessionArchiveSidebar();
    }

    private void RefreshSessionArchiveSidebar()
    {
        TxtArchiveSidebarCountValue.Text = _sessionArchiveEntries.Count.ToString(CultureInfo.InvariantCulture);
        TxtArchiveSidebarLatestValue.Text = _sessionArchiveEntries.FirstOrDefault()?.GeneratedAtLabel ?? "—";
        TxtArchiveSidebarSelectedValue.Text = _selectedSessionArchiveEntry?.DisplayTitle ?? "—";
        TxtArchiveSidebarFormats.Text = _selectedSessionArchiveEntry is null
            ? "Форматы: HTML и CSV рапорты."
            : $"Форматы: {_selectedSessionArchiveEntry.FormatLabel}.";
        TxtArchiveSidebarLead.Text = _sessionArchiveEntries.Count == 0
            ? "Сохранённых рапортов пока нет."
            : "Выберите завершённую игру, чтобы открыть состав и статистику игроков.";
    }

    private IEnumerable<string> EnumerateSessionReportFiles()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var reportsDir in EnumerateSessionReportDirectories())
        {
            foreach (var path in Directory.EnumerateFiles(reportsDir, "session_report_*.*", SearchOption.TopDirectoryOnly))
            {
                var extension = Path.GetExtension(path);
                if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) &&
                    !extension.Equals(".html", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (seen.Add(path))
                {
                    yield return path;
                }
            }
        }
    }

    private IEnumerable<string> EnumerateSessionReportDirectories()
    {
        var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddReportDirectoriesFromRoot(AppContext.BaseDirectory, directories);
        AddReportDirectoriesFromRoot(Environment.CurrentDirectory, directories);
        AddReportDirectoriesFromRoot(Directory.GetParent(AppContext.BaseDirectory)?.FullName, directories);
        AddReportDirectoriesFromRoot(Directory.GetParent(Environment.CurrentDirectory)?.FullName, directories);

        return directories;
    }

    private static void AddReportDirectoriesFromRoot(string? rootPath, ISet<string> target)
    {
        if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
        {
            return;
        }

        var directReports = Path.Combine(rootPath, "Reports");
        if (Directory.Exists(directReports))
        {
            target.Add(Path.GetFullPath(directReports));
        }

        var artifactsRoot = Path.Combine(rootPath, "artifacts");
        if (!Directory.Exists(artifactsRoot))
        {
            return;
        }

        foreach (var artifactDir in Directory.EnumerateDirectories(artifactsRoot, "*", SearchOption.TopDirectoryOnly))
        {
            var reportsDir = Path.Combine(artifactDir, "Reports");
            if (Directory.Exists(reportsDir))
            {
                target.Add(Path.GetFullPath(reportsDir));
            }
        }
    }

    private string ResolvePrimarySessionArchiveFolder()
    {
        return EnumerateSessionReportDirectories().FirstOrDefault()
            ?? ResolveArtifactFolder("Reports");
    }

    private bool TryLoadSessionArchiveCsv(string csvPath, out SessionArchiveReportData? reportData, out string errorText)
    {
        reportData = null;
        errorText = string.Empty;

        try
        {
            var lines = File.ReadAllLines(csvPath, Encoding.UTF8);
            var summary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var players = new List<SessionArchivePlayerRowViewModel>();
            var inPlayerTable = false;

            foreach (var rawLine in lines)
            {
                if (string.IsNullOrWhiteSpace(rawLine))
                {
                    continue;
                }

                var fields = ParseCsvSemicolonLine(rawLine);
                if (fields.Count == 0)
                {
                    continue;
                }

                fields[0] = fields[0].Trim('\uFEFF');
                if (fields[0].Equals("Параметр", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (fields[0].Equals("Слот", StringComparison.OrdinalIgnoreCase))
                {
                    inPlayerTable = true;
                    continue;
                }

                if (!inPlayerTable)
                {
                    if (fields.Count >= 2)
                    {
                        summary[fields[0]] = fields[1];
                    }

                    continue;
                }

                if (fields.Count < 15)
                {
                    continue;
                }

                var age = ParseArchiveInt(fields[6]);
                players.Add(new SessionArchivePlayerRowViewModel(
                    Slot: ParseArchiveInt(fields[0]),
                    Outcome: fields[1],
                    Name: fields[2],
                    Meta: ComposePlayerMeta(fields[4], fields[5], age),
                    PlayedRounds: ParseArchiveInt(fields[7]),
                    CorrectAnswers: ParseArchiveInt(fields[8]),
                    IncorrectAnswers: ParseArchiveInt(fields[9]),
                    Passes: ParseArchiveInt(fields[10]),
                    BankedMoney: FormatArchiveMoney(fields[11]),
                    TotalLosses: FormatArchiveMoney(fields[12]),
                    FinalScore: DisplayArchiveValue(fields[13]),
                    FinalSeries: DisplayArchiveValue(fields[14])));
            }

            reportData = new SessionArchiveReportData(
                GeneratedAt: ParseArchiveDate(summary.GetValueOrDefault("Дата")),
                GeneratedAtText: summary.GetValueOrDefault("Дата") ?? File.GetLastWriteTime(csvPath).ToString("dd.MM.yyyy HH:mm:ss", RuCulture),
                WinnerName: summary.GetValueOrDefault("Победитель") ?? "—",
                RunnerUpName: summary.GetValueOrDefault("Финалист 2") ?? "—",
                FinalScore: summary.GetValueOrDefault("Счёт в финале") ?? "—",
                Winnings: summary.GetValueOrDefault("Выигрыш") ?? "—",
                Preset: summary.GetValueOrDefault("Пресет") ?? "—",
                RoundsPlayed: ParseArchiveInt(summary.GetValueOrDefault("Раундов сыграно")),
                PlayerCount: ParseArchiveInt(summary.GetValueOrDefault("Игроков в составе"), players.Count),
                PlayerRows: players);
            return true;
        }
        catch (Exception ex)
        {
            errorText = $"Не удалось прочитать CSV-рапорт: {ex.Message}";
            return false;
        }
    }

    private bool TryLoadSessionArchiveHtml(string htmlPath, out SessionArchiveReportData? reportData, out string errorText)
    {
        reportData = null;
        errorText = string.Empty;

        try
        {
            var html = File.ReadAllText(htmlPath, Encoding.UTF8);
            var generatedAtMatch = Regex.Match(html, "<div class=\"muted\">Сформирован\\s+(.*?)</div>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            var summaryCards = Regex.Matches(
                html,
                "<div class=\"card\"><div class=\"eyebrow\">(.*?)</div><div class=\"value(?: [^\"]+)?\">(.*?)</div></div>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);

            var summary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match cardMatch in summaryCards)
            {
                if (!cardMatch.Success)
                {
                    continue;
                }

                summary[StripHtml(cardMatch.Groups[1].Value)] = StripHtml(cardMatch.Groups[2].Value);
            }

            var playerRows = new List<SessionArchivePlayerRowViewModel>();
            var rowMatches = Regex.Matches(html, "<tr class=\".*?\">(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            foreach (Match rowMatch in rowMatches)
            {
                var cellMatches = Regex.Matches(rowMatch.Groups[1].Value, "<td\\b[^>]*>(.*?)</td>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (cellMatches.Count < 12)
                {
                    continue;
                }

                var playerCell = cellMatches[2].Groups[1].Value;
                var nameMatch = Regex.Match(playerCell, "<strong>(.*?)</strong>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                var name = nameMatch.Success
                    ? StripHtml(nameMatch.Groups[1].Value)
                    : StripHtml(playerCell);

                playerRows.Add(new SessionArchivePlayerRowViewModel(
                    Slot: ParseArchiveInt(StripHtml(cellMatches[0].Groups[1].Value)),
                    Outcome: StripHtml(cellMatches[1].Groups[1].Value),
                    Name: name,
                    Meta: StripHtml(cellMatches[3].Groups[1].Value),
                    PlayedRounds: ParseArchiveInt(StripHtml(cellMatches[4].Groups[1].Value)),
                    CorrectAnswers: ParseArchiveInt(StripHtml(cellMatches[5].Groups[1].Value)),
                    IncorrectAnswers: ParseArchiveInt(StripHtml(cellMatches[6].Groups[1].Value)),
                    Passes: ParseArchiveInt(StripHtml(cellMatches[7].Groups[1].Value)),
                    BankedMoney: DisplayArchiveValue(StripHtml(cellMatches[8].Groups[1].Value)),
                    TotalLosses: DisplayArchiveValue(StripHtml(cellMatches[9].Groups[1].Value)),
                    FinalScore: DisplayArchiveValue(StripHtml(cellMatches[10].Groups[1].Value)),
                    FinalSeries: DisplayArchiveValue(StripHtml(cellMatches[11].Groups[1].Value))));
            }

            reportData = new SessionArchiveReportData(
                GeneratedAt: ParseArchiveDate(StripHtml(generatedAtMatch.Groups[1].Value)),
                GeneratedAtText: string.IsNullOrWhiteSpace(StripHtml(generatedAtMatch.Groups[1].Value))
                    ? File.GetLastWriteTime(htmlPath).ToString("dd.MM.yyyy HH:mm:ss", RuCulture)
                    : StripHtml(generatedAtMatch.Groups[1].Value),
                WinnerName: summary.GetValueOrDefault("Победитель") ?? "—",
                RunnerUpName: summary.GetValueOrDefault("Финалист 2") ?? "—",
                FinalScore: summary.GetValueOrDefault("Счёт в финале") ?? "—",
                Winnings: summary.GetValueOrDefault("Выигрыш") ?? "—",
                Preset: summary.GetValueOrDefault("Пресет") ?? "—",
                RoundsPlayed: ParseArchiveInt(summary.GetValueOrDefault("Раундов сыграно")),
                PlayerCount: ParseArchiveInt(summary.GetValueOrDefault("Игроков в составе"), playerRows.Count),
                PlayerRows: playerRows);
            return true;
        }
        catch (Exception ex)
        {
            errorText = $"Не удалось прочитать HTML-рапорт: {ex.Message}";
            return false;
        }
    }

    private static List<string> ParseCsvSemicolonLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var symbol = line[index];
            if (symbol == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (symbol == ';' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(symbol);
        }

        result.Add(current.ToString());
        return result;
    }

    private static int ParseArchiveInt(string? value, int fallback = 0)
    {
        return int.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
    }

    private static string FormatArchiveMoney(string? value)
    {
        var amount = ParseArchiveInt(value, int.MinValue);
        return amount == int.MinValue
            ? DisplayArchiveValue(value)
            : $"{amount:N0} ₽".Replace(",", " ");
    }

    private static DateTime? ParseArchiveDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParseExact(value.Trim(), "dd.MM.yyyy HH:mm:ss", RuCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    private static string StripHtml(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value
            .Replace("</strong>", "</strong> ", StringComparison.OrdinalIgnoreCase)
            .Replace("</div>", "</div> ", StringComparison.OrdinalIgnoreCase)
            .Replace("<br>", " ", StringComparison.OrdinalIgnoreCase)
            .Replace("<br/>", " ", StringComparison.OrdinalIgnoreCase)
            .Replace("<br />", " ", StringComparison.OrdinalIgnoreCase);
        normalized = Regex.Replace(normalized, "<.*?>", string.Empty, RegexOptions.Singleline);
        return WebUtility.HtmlDecode(normalized).Trim();
    }

    private static string BuildSessionArchiveFormatLabel(string? csvPath, string? htmlPath)
    {
        if (!string.IsNullOrWhiteSpace(csvPath) && !string.IsNullOrWhiteSpace(htmlPath))
        {
            return "CSV + HTML";
        }

        if (!string.IsNullOrWhiteSpace(csvPath))
        {
            return "CSV";
        }

        if (!string.IsNullOrWhiteSpace(htmlPath))
        {
            return "HTML";
        }

        return "ФАЙЛ";
    }

    private static string DisplayArchiveValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
    }

    private void OpenPathInShell(string path)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            AppendLog($"Архив: открыт файл {Path.GetFileName(path)}.");
        }
        catch (Exception ex)
        {
            AppendLog($"Архив: ошибка открытия файла — {ex.Message}");
            ShowFooterWarning($"Не удалось открыть файл: {ex.Message}", "АРХИВ");
        }
    }

    private void OpenPathInExplorer(string folderPath)
    {
        try
        {
            Directory.CreateDirectory(folderPath);
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = folderPath,
                UseShellExecute = true
            });
            AppendLog($"Архив: открыта папка {folderPath}.");
        }
        catch (Exception ex)
        {
            AppendLog($"Архив: ошибка открытия папки — {ex.Message}");
            ShowFooterWarning($"Не удалось открыть папку: {ex.Message}", "АРХИВ");
        }
    }

    private void RevealFileInExplorer(string filePath)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{filePath}\"",
                UseShellExecute = true
            });
            AppendLog($"Архив: показан файл {Path.GetFileName(filePath)}.");
        }
        catch (Exception ex)
        {
            AppendLog($"Архив: ошибка показа файла — {ex.Message}");
            ShowFooterWarning($"Не удалось показать файл: {ex.Message}", "АРХИВ");
        }
    }

    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");
}
