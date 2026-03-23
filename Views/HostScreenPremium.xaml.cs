using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Network;

namespace WeakestLink.Views;

public partial class HostScreenPremium : Window
{
    private readonly ObservableCollection<BankStepModel> _bankSteps = [];

    public HostScreenPremium()
    {
        InitializeComponent();
        BankChainItemsControl.ItemsSource = _bankSteps;

        foreach (var amount in new[] { 50000, 40000, 30000, 20000, 10000, 5000, 2000, 1000 })
        {
            _bankSteps.Add(new BankStepModel
            {
                Amount = amount
            });
        }

        RenderFinalDots(FinalistOneResults, Array.Empty<bool?>());
        RenderFinalDots(FinalistTwoResults, Array.Empty<bool?>());
    }

    public void HandleCommand(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => HandleCommand(message));
            return;
        }

        var parts = message.Split('|');
        if (parts.Length == 0)
        {
            return;
        }

        switch (parts[0])
        {
            case GameCommands.State:
            case GameCommands.SetState:
                if (parts.Length > 1)
                {
                    TxtState.Text = FormatStateLabel(parts[1]);
                    if (parts[1] is nameof(Core.GameState.Playing) or nameof(Core.GameState.FinalDuel))
                    {
                        HostMessageOverlay.Visibility = Visibility.Collapsed;
                    }
                }
                break;

            case GameCommands.UpdateBank:
                if (parts.Length > 2 &&
                    int.TryParse(parts[1], out var chainIndex) &&
                    int.TryParse(parts[2], out var bankValue))
                {
                    UpdateBankDisplay(chainIndex, bankValue);
                }
                break;

            case GameCommands.UpdateTimer:
                if (parts.Length > 1 && int.TryParse(parts[1], out var seconds))
                {
                    SetTimer(seconds);
                }
                break;

            case GameCommands.CurrentPlayer:
                TxtCurrentPlayer.Text = parts.Length > 1 ? parts[1] : "—";
                break;

            case GameCommands.Question:
                TxtQuestion.Text = parts.ElementAtOrDefault(1) ?? "—";
                TxtAnswer.Text = parts.ElementAtOrDefault(2) ?? "—";
                break;

            case GameCommands.ClearQuestion:
                TxtQuestion.Text = "Вопрос появится здесь";
                TxtAnswer.Text = "—";
                break;

            case GameCommands.HostMessage:
                if (parts.Length > 1 && parts[1].Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
                {
                    HostMessageOverlay.Visibility = Visibility.Collapsed;
                    break;
                }

                TxtHostMessage.Text = string.Join(" | ", parts.Skip(1));
                HostMessageOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.Eliminate:
                TxtElimination.Text = parts.ElementAtOrDefault(1) ?? "—";
                EliminationOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.ClearElimination:
                EliminationOverlay.Visibility = Visibility.Collapsed;
                break;

            case GameCommands.DuelUpdate:
                HandleDuelUpdate(parts);
                break;

            case GameCommands.Winner:
                TxtHostMessage.Text = string.Join(" ", parts.Skip(1));
                HostMessageOverlay.Visibility = Visibility.Visible;
                break;

            case GameCommands.Chromakey:
                if (parts.Length > 1)
                {
                    try
                    {
                        var color = (Color)ColorConverter.ConvertFromString(parts[1]);
                        Background = new SolidColorBrush(color);
                    }
                    catch { }
                }
                break;

            case GameCommands.Panic:
                TxtHostMessage.Text = "АВАРИЙНАЯ ОСТАНОВКА";
                HostMessageOverlay.Visibility = Visibility.Visible;
                FinalDuelPanel.Visibility = Visibility.Collapsed;
                EliminationOverlay.Visibility = Visibility.Collapsed;
                break;

            case GameCommands.ResetGame:
                TxtQuestion.Text = "Вопрос появится здесь";
                TxtAnswer.Text = "—";
                TxtCurrentPlayer.Text = "—";
                TxtBank.Text = "Банк: 0 ₽";
                TxtTimer.Text = "0:00";
                TxtState.Text = "Ожидание";
                HostMessageOverlay.Visibility = Visibility.Collapsed;
                EliminationOverlay.Visibility = Visibility.Collapsed;
                FinalDuelPanel.Visibility = Visibility.Collapsed;
                break;
        }
    }

    private void HandleDuelUpdate(IReadOnlyList<string> parts)
    {
        FinalDuelPanel.Visibility = Visibility.Visible;
        TxtFinalist1.Text = parts.ElementAtOrDefault(1) ?? "Финалист 1";
        TxtFinalist2.Text = parts.ElementAtOrDefault(2) ?? "Финалист 2";

        var scoreOne = ParseScore(parts.ElementAtOrDefault(3));
        var scoreTwo = ParseScore(parts.ElementAtOrDefault(4));

        RenderFinalDots(FinalistOneResults, scoreOne);
        RenderFinalDots(FinalistTwoResults, scoreTwo);
    }

    private static IReadOnlyList<bool?> ParseScore(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return Array.Empty<bool?>();
        }

        return serialized
            .Split(',', StringSplitOptions.TrimEntries)
            .Select(item => item switch
            {
                "1" => true,
                "0" => false,
                _ => (bool?)null
            })
            .ToArray();
    }

    private void RenderFinalDots(ItemsControl itemsControl, IReadOnlyList<bool?> values)
    {
        itemsControl.Items.Clear();
        var padded = values.Concat(Enumerable.Repeat<bool?>(null, Math.Max(0, 5 - values.Count))).Take(Math.Max(5, values.Count));

        foreach (var value in padded)
        {
            itemsControl.Items.Add(new Border
            {
                Width = 20,
                Height = 20,
                Margin = new Thickness(0, 0, 8, 0),
                CornerRadius = new CornerRadius(10),
                Background = value switch
                {
                    true => new SolidColorBrush(Color.FromRgb(31, 140, 77)),
                    false => new SolidColorBrush(Color.FromRgb(229, 72, 72)),
                    _ => new SolidColorBrush(Color.FromRgb(67, 76, 99))
                }
            });
        }
    }

    private void UpdateBankDisplay(int chainIndex, int bankValue)
    {
        TxtBank.Text = $"Банк: {bankValue:N0} ₽".Replace(",", " ");

        var effectiveLevel = Math.Max(1, chainIndex);
        var activeIndex = _bankSteps.Count - effectiveLevel;

        for (var index = 0; index < _bankSteps.Count; index++)
        {
            var model = _bankSteps[index];
            model.IsPassed = index > activeIndex && chainIndex > 0;
            model.IsActive = index == activeIndex;
        }
    }

    private void SetTimer(int seconds)
    {
        var clamped = Math.Max(seconds, 0);
        TxtTimer.Text = $"{clamped / 60}:{clamped % 60:00}";
        TxtTimer.Foreground = clamped <= 10
            ? new SolidColorBrush(Color.FromRgb(229, 72, 72))
            : (Brush)FindResource("PrimaryTextBrush");
    }

    private static string FormatStateLabel(string rawState) =>
        rawState switch
        {
            nameof(Core.GameState.Idle) => "Ожидание",
            nameof(Core.GameState.IntroOpening) => "Открытие шоу",
            nameof(Core.GameState.IntroNarrative) => "Intro 1",
            nameof(Core.GameState.PlayerIntro) => "Intro 2",
            nameof(Core.GameState.RulesExplanation) => "Правила",
            nameof(Core.GameState.RoundReady) => "Готовность",
            nameof(Core.GameState.Playing) => "Идёт раунд",
            nameof(Core.GameState.RoundSummary) => "Аналитика раунда",
            nameof(Core.GameState.Voting) => "Голосование",
            nameof(Core.GameState.Reveal) => "Reveal",
            nameof(Core.GameState.Discussion) => "Вердикт",
            nameof(Core.GameState.Elimination) => "Выбывание",
            nameof(Core.GameState.FinalDuel) => "Финальная дуэль",
            _ => rawState
        };
}
