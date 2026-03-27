using System.IO;
using System.Net;
using System.Text;
using System.Windows;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private sealed record SessionReportRow(
        int Slot,
        string Outcome,
        string Name,
        string FullName,
        string City,
        string Occupation,
        int Age,
        int PlayedRounds,
        int CorrectAnswers,
        int IncorrectAnswers,
        int Passes,
        int BankedMoney,
        int TotalLosses,
        string FinalScore,
        string FinalSeries);

    private void BtnSessionReportTable_Click(object sender, RoutedEventArgs e)
    {
        TryExportCompletedSessionReport(ExportCompletedSessionReportCsv, "ТАБЛИЦА");
    }

    private void BtnSessionReportHtml_Click(object sender, RoutedEventArgs e)
    {
        TryExportCompletedSessionReport(ExportCompletedSessionReportHtml, "HTML");
    }

    private void TryExportCompletedSessionReport(Func<string> exporter, string label)
    {
        TryExportCompletedSessionReportCore(exporter, label);
    }

    private bool TryExportCompletedSessionReportCore(Func<string> exporter, string label)
    {
        if (string.IsNullOrWhiteSpace(_completedSessionWinnerName))
        {
            ShowFooterWarning("Рапорт появится после завершения игры.", "РЕПОРТ");
            return false;
        }

        try
        {
            var exportPath = exporter();
            var fileName = Path.GetFileName(exportPath);
            _completedSessionReportExported = true;
            AppendLog($"Рапорт {label}: {fileName}");
            ShowFooterSuccess($"Рапорт {label} сохранён: {fileName}", "РЕПОРТ");
            return true;
        }
        catch (Exception ex)
        {
            AppendLog($"Рапорт {label}: ошибка сохранения — {ex.Message}");
            ShowFooterWarning($"Не удалось сохранить рапорт {label.ToLowerInvariant()}: {ex.Message}", "РЕПОРТ");
            return false;
        }
    }

    private string ExportCompletedSessionReportCsv()
    {
        var generatedAt = DateTime.Now;
        var reportRows = BuildCompletedSessionReportRows();
        var (winnerName, runnerUpName, winnerScore, runnerUpScore) = ResolveCompletedSessionSummary();
        var exportPath = Path.Combine(
            ResolveArtifactFolder("Reports"),
            $"session_report_{generatedAt:yyyyMMdd_HHmmss}.csv");

        var builder = new StringBuilder();
        builder.AppendLine("Параметр;Значение");
        builder.AppendLine($"Дата;{CsvEscape(generatedAt.ToString("dd.MM.yyyy HH:mm:ss"))}");
        builder.AppendLine($"Пресет;{CsvEscape(_activePreset?.Name ?? "—")}");
        builder.AppendLine($"Победитель;{CsvEscape(winnerName)}");
        builder.AppendLine($"Финалист 2;{CsvEscape(runnerUpName)}");
        builder.AppendLine($"Счёт в финале;{CsvEscape($"{winnerScore} : {runnerUpScore}")}");
        builder.AppendLine($"Выигрыш;{CsvEscape(FormatCurrency(_completedSessionWinnings))}");
        builder.AppendLine($"Общий банк;{CsvEscape(FormatCurrency(_engine.TotalBank))}");
        builder.AppendLine($"Раундов сыграно;{_engine.CurrentRound}");
        builder.AppendLine($"Игроков в составе;{reportRows.Count}");
        builder.AppendLine();
        builder.AppendLine("Слот;Статус;Игровое имя;ФИО;Город;Профессия;Возраст;Раундов;Верно;Неверно;Пассы;Банк;Потери;Финал;Серия финала");

        foreach (var row in reportRows)
        {
            builder.AppendLine(string.Join(";",
                row.Slot,
                CsvEscape(row.Outcome),
                CsvEscape(row.Name),
                CsvEscape(row.FullName),
                CsvEscape(row.City),
                CsvEscape(row.Occupation),
                row.Age == 0 ? string.Empty : row.Age.ToString(),
                row.PlayedRounds,
                row.CorrectAnswers,
                row.IncorrectAnswers,
                row.Passes,
                row.BankedMoney,
                row.TotalLosses,
                CsvEscape(row.FinalScore),
                CsvEscape(row.FinalSeries)));
        }

        File.WriteAllText(exportPath, builder.ToString(), Encoding.UTF8);
        return exportPath;
    }

    private string ExportCompletedSessionReportHtml()
    {
        var generatedAt = DateTime.Now;
        var reportRows = BuildCompletedSessionReportRows();
        var (winnerName, runnerUpName, winnerScore, runnerUpScore) = ResolveCompletedSessionSummary();
        var exportPath = Path.Combine(
            ResolveArtifactFolder("Reports"),
            $"session_report_{generatedAt:yyyyMMdd_HHmmss}.html");

        var builder = new StringBuilder();
        builder.AppendLine("<!doctype html>");
        builder.AppendLine("<html lang=\"ru\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        builder.AppendLine("<title>Weakest Link — рапорт игры</title>");
        builder.AppendLine("<style>");
        builder.AppendLine("body{margin:0;background:#0c1118;color:#eef3ff;font-family:'Segoe UI',sans-serif;padding:28px}");
        builder.AppendLine(".shell{max-width:1400px;margin:0 auto}");
        builder.AppendLine(".muted{color:#93a3c0}");
        builder.AppendLine(".top{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:16px;margin:22px 0 28px}");
        builder.AppendLine(".card{background:#101824;border:1px solid #2b3d5b;border-radius:18px;padding:18px 20px}");
        builder.AppendLine(".eyebrow{font-size:12px;font-weight:700;color:#86a5d8;text-transform:uppercase;letter-spacing:.04em}");
        builder.AppendLine(".value{margin-top:10px;font-size:34px;font-weight:800}");
        builder.AppendLine(".sub{margin-top:8px;font-size:14px;color:#9db1d4}");
        builder.AppendLine(".winner{color:#f7d667}");
        builder.AppendLine("table{width:100%;border-collapse:separate;border-spacing:0 8px}");
        builder.AppendLine("thead th{font-size:12px;color:#8ea3c6;text-transform:uppercase;letter-spacing:.04em;padding:0 12px 10px;text-align:left}");
        builder.AppendLine("tbody td{background:#101824;border-top:1px solid #22314a;border-bottom:1px solid #22314a;padding:12px}");
        builder.AppendLine("tbody td:first-child{border-left:1px solid #22314a;border-radius:12px 0 0 12px}");
        builder.AppendLine("tbody td:last-child{border-right:1px solid #22314a;border-radius:0 12px 12px 0}");
        builder.AppendLine("tbody tr.winner td{border-color:#5e5130;background:#151a22}");
        builder.AppendLine("tbody tr.finalist td{border-color:#31528f}");
        builder.AppendLine(".right{text-align:right}");
        builder.AppendLine("</style></head><body><div class=\"shell\">");
        builder.AppendLine("<h1>Рапорт игры</h1>");
        builder.AppendLine($"<div class=\"muted\">Сформирован {WebUtility.HtmlEncode(generatedAt.ToString("dd.MM.yyyy HH:mm:ss"))}</div>");
        builder.AppendLine("<div class=\"top\">");
        builder.AppendLine(RenderSummaryCard("Победитель", winnerName, "winner"));
        builder.AppendLine(RenderSummaryCard("Финалист 2", runnerUpName));
        builder.AppendLine(RenderSummaryCard("Счёт в финале", $"{winnerScore} : {runnerUpScore}"));
        builder.AppendLine(RenderSummaryCard("Выигрыш", FormatCurrency(_completedSessionWinnings), "winner"));
        builder.AppendLine("</div>");
        builder.AppendLine("<div class=\"top\">");
        builder.AppendLine(RenderSummaryCard("Общий банк", FormatCurrency(_engine.TotalBank)));
        builder.AppendLine(RenderSummaryCard("Раундов сыграно", _engine.CurrentRound.ToString()));
        builder.AppendLine(RenderSummaryCard("Игроков в составе", reportRows.Count.ToString()));
        builder.AppendLine(RenderSummaryCard("Пресет", _activePreset?.Name ?? "—"));
        builder.AppendLine("</div>");
        builder.AppendLine("<h2>Игроки</h2>");
        builder.AppendLine("<table><thead><tr>");
        builder.AppendLine("<th>Слот</th><th>Статус</th><th>Игрок</th><th>Город / профессия</th><th>Раундов</th><th>Верно</th><th>Неверно</th><th>Пассы</th><th>Банк</th><th>Потери</th><th>Финал</th><th>Серия</th>");
        builder.AppendLine("</tr></thead><tbody>");

        foreach (var row in reportRows)
        {
            var rowClass = row.Outcome == "Победитель"
                ? "winner"
                : row.Outcome == "Финалист"
                    ? "finalist"
                    : string.Empty;
            builder.AppendLine($"<tr class=\"{rowClass}\">");
            builder.AppendLine($"<td>{row.Slot}</td>");
            builder.AppendLine($"<td>{WebUtility.HtmlEncode(row.Outcome)}</td>");
            builder.AppendLine($"<td><strong>{WebUtility.HtmlEncode(row.Name)}</strong>{RenderOptionalHtmlLine(row.FullName)}</td>");
            builder.AppendLine($"<td>{WebUtility.HtmlEncode(ComposePlayerMeta(row.City, row.Occupation, row.Age))}</td>");
            builder.AppendLine($"<td>{row.PlayedRounds}</td>");
            builder.AppendLine($"<td>{row.CorrectAnswers}</td>");
            builder.AppendLine($"<td>{row.IncorrectAnswers}</td>");
            builder.AppendLine($"<td>{row.Passes}</td>");
            builder.AppendLine($"<td class=\"right\">{WebUtility.HtmlEncode(FormatCurrency(row.BankedMoney))}</td>");
            builder.AppendLine($"<td class=\"right\">{WebUtility.HtmlEncode(FormatCurrency(row.TotalLosses))}</td>");
            builder.AppendLine($"<td>{WebUtility.HtmlEncode(row.FinalScore)}</td>");
            builder.AppendLine($"<td>{WebUtility.HtmlEncode(row.FinalSeries)}</td>");
            builder.AppendLine("</tr>");
        }

        builder.AppendLine("</tbody></table>");
        builder.AppendLine("</div></body></html>");

        File.WriteAllText(exportPath, builder.ToString(), Encoding.UTF8);
        return exportPath;
    }

    private IReadOnlyList<SessionReportRow> BuildCompletedSessionReportRows()
    {
        var rows = new List<SessionReportRow>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var winnerName = _completedSessionWinnerName ?? string.Empty;
        var finalists = _engine.Finalists.ToArray();

        foreach (var card in _playerCards
                     .Where(card => !card.IsEmpty)
                     .OrderBy(card => card.SlotNumber))
        {
            rows.Add(CreateCompletedSessionReportRow(
                slot: card.SlotNumber,
                name: card.Name.Trim(),
                fullName: card.FullName,
                city: card.City,
                occupation: card.Occupation,
                age: card.Age,
                winnerName,
                finalists));
            seen.Add(card.Name.Trim());
        }

        foreach (var playerName in _engine.PlayerStatistics.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Contains(playerName))
            {
                continue;
            }

            rows.Add(CreateCompletedSessionReportRow(
                slot: rows.Count + 1,
                name: playerName,
                fullName: string.Empty,
                city: string.Empty,
                occupation: string.Empty,
                age: 0,
                winnerName,
                finalists));
        }

        return rows;
    }

    private SessionReportRow CreateCompletedSessionReportRow(
        int slot,
        string name,
        string fullName,
        string city,
        string occupation,
        int age,
        string winnerName,
        IReadOnlyList<string> finalists)
    {
        _engine.PlayerStatistics.TryGetValue(name, out var rounds);
        var roundStats = rounds?.Values.ToArray() ?? [];
        var playedRounds = rounds?.Count ?? 0;
        var isWinner = !string.IsNullOrWhiteSpace(winnerName) && name.Equals(winnerName, StringComparison.OrdinalIgnoreCase);
        var isFinalist = finalists.Any(finalist => finalist.Equals(name, StringComparison.OrdinalIgnoreCase));
        var finalResults = _engine.GetFinalDuelResults(name);

        return new SessionReportRow(
            Slot: slot,
            Outcome: isWinner ? "Победитель" : isFinalist ? "Финалист" : "Участник",
            Name: name,
            FullName: fullName.Trim(),
            City: city.Trim(),
            Occupation: occupation.Trim(),
            Age: age,
            PlayedRounds: playedRounds,
            CorrectAnswers: roundStats.Sum(stats => stats.CorrectAnswers),
            IncorrectAnswers: roundStats.Sum(stats => stats.IncorrectAnswers),
            Passes: roundStats.Sum(stats => stats.Passes),
            BankedMoney: roundStats.Sum(stats => stats.BankedMoney),
            TotalLosses: roundStats.Sum(stats => stats.TotalLosses),
            FinalScore: isFinalist ? $"{CountCorrectAnswers(name)} / {finalResults.Count(result => result.HasValue)}" : "—",
            FinalSeries: isFinalist ? FormatFinalSeries(finalResults) : "—");
    }

    private (string WinnerName, string RunnerUpName, int WinnerScore, int RunnerUpScore) ResolveCompletedSessionSummary()
    {
        var winnerName = _completedSessionWinnerName ?? "—";
        var finalists = _engine.Finalists.ToArray();
        var runnerUpName = finalists.FirstOrDefault(name =>
            !name.Equals(winnerName, StringComparison.OrdinalIgnoreCase)) ?? "—";
        return (
            winnerName,
            runnerUpName,
            CountCorrectAnswers(winnerName),
            CountCorrectAnswers(runnerUpName));
    }

    private static string CsvEscape(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var needsQuotes = value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        if (!needsQuotes)
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static string FormatFinalSeries(IReadOnlyList<bool?> results)
    {
        if (results.Count == 0)
        {
            return "—";
        }

        return string.Join(" ", results.Select(result => result switch
        {
            true => "✓",
            false => "✗",
            null => "·"
        }));
    }

    private static string ComposePlayerMeta(string city, string occupation, int age)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(city))
        {
            parts.Add(city.Trim());
        }

        if (!string.IsNullOrWhiteSpace(occupation))
        {
            parts.Add(occupation.Trim());
        }

        if (age > 0)
        {
            parts.Add($"{age} лет");
        }

        return parts.Count == 0 ? "—" : string.Join(" • ", parts);
    }

    private static string RenderSummaryCard(string title, string value, string valueClass = "")
    {
        var classAttribute = string.IsNullOrWhiteSpace(valueClass) ? string.Empty : $" {valueClass}";
        return
            $"<div class=\"card\"><div class=\"eyebrow\">{WebUtility.HtmlEncode(title)}</div><div class=\"value{classAttribute}\">{WebUtility.HtmlEncode(value)}</div></div>";
    }

    private static string RenderOptionalHtmlLine(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : $"<div class=\"sub\">{WebUtility.HtmlEncode(value)}</div>";
    }
}
