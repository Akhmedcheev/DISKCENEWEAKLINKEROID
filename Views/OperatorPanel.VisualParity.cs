using System.Windows;
using System.Windows.Media;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private static readonly double TimerRingDashUnits = 2 * Math.PI * 38d / 8d;

    private void RefreshGameplayVisualChrome(GameState state, bool isReady, bool isPlaying, bool isFinalDuel)
    {
        RefreshTimerChrome(state);
        RefreshStartActionState(state, isReady, isPlaying, isFinalDuel);
        RefreshLastActionChrome();
        UpdateGameplayFocusZones(state);
    }

    private void RefreshTimerChrome(GameState state)
    {
        var accentBrush = ResolveTimerAccentBrush(state);
        TxtTimer.Foreground = accentBrush;
        TimerProgressRing.Stroke = accentBrush;
        TimerProgressRing.Opacity = _sessionStarted ? 1 : 0.55;

        var progress = state == GameState.FinalDuel
            ? 1d
            : _roundTotalSeconds <= 0
                ? 0d
                : Math.Clamp((double)Math.Max(_roundSecondsRemaining, 0) / _roundTotalSeconds, 0d, 1d);

        TimerProgressRing.StrokeDashArray = new DoubleCollection
        {
            Math.Max(0.001, progress * TimerRingDashUnits),
            TimerRingDashUnits
        };

        TxtTimerState.Text = state switch
        {
            GameState.RoundReady => "Раунд готов к запуску",
            GameState.Playing when _roundSecondsRemaining <= 10 => "Финишная прямая",
            GameState.Playing => "Таймер в эфире",
            GameState.FinalDuel => "Финальная дуэль",
            _ when !_sessionStarted => "Сессия не начата",
            _ => "Ожидание команды"
        };

        TxtTimerState.Foreground = state == GameState.Playing && _roundSecondsRemaining <= 10
            ? (Brush)FindResource("AccentRedBrush")
            : (Brush)FindResource("SecondaryTextBrush");
    }

    private Brush ResolveTimerAccentBrush(GameState state) =>
        state switch
        {
            GameState.FinalDuel => (Brush)FindResource("AccentGoldBrush"),
            GameState.RoundReady => (Brush)FindResource("AccentBlueBrush"),
            GameState.Playing when _roundSecondsRemaining <= 10 => (Brush)FindResource("AccentRedBrush"),
            _ when _sessionStarted => (Brush)FindResource("AccentTealBrush"),
            _ => (Brush)FindResource("SecondaryTextBrush")
        };

    private void RefreshStartActionState(GameState state, bool isReady, bool isPlaying, bool isFinalDuel)
    {
        (TxtStartClockLabel.Text, TxtStartClockSubLabel.Text, TxtRoundActionHint.Text) = state switch
        {
            GameState.RoundReady => (
                "▶ СТАРТ",
                "запустить таймер",
                "Раунд собран и ждёт команды в эфир. Компоновка action-зоны остаётся фиксированной."),
            GameState.Playing => (
                "В ЭФИРЕ",
                "таймер уже идёт",
                "Активны НЕВЕРНО, БАНК и ВЕРНО. Кнопки остаются на своих местах до конца раунда."),
            GameState.FinalDuel => (
                "ФИНАЛ",
                "таймер не нужен",
                "Финальная дуэль идёт без банка: доступны только верный и неверный ответ."),
            _ when !_sessionStarted => (
                "СТАРТ",
                "сначала начните сессию",
                "Сначала утвердите состав и запустите сессию, затем подготовьте следующий раунд."),
            _ when !isReady && !isPlaying && !isFinalDuel => (
                "READY",
                "подготовьте раунд",
                "Нажмите READY в режиссёрской зоне, чтобы зафиксировать новый раунд перед запуском."),
            _ => (
                "СТАРТ",
                "ожидание ready",
                "Раундовая зона готова принять следующий сценарный шаг без перестроения интерфейса.")
        };
    }

    private void RefreshLastActionChrome()
    {
        var tone = ResolveLastActionTone(_engine.LastActionText);
        LastActionIconBadge.Background = new SolidColorBrush(tone.Fill);
        LastActionIconBadge.BorderBrush = new SolidColorBrush(tone.Border);
        TxtLastActionGlyph.Foreground = new SolidColorBrush(tone.Text);
        TxtLastActionGlyph.Text = tone.Glyph;
        TxtLastAction.Foreground = new SolidColorBrush(tone.Text);
    }

    private static (string Glyph, Color Fill, Color Border, Color Text) ResolveLastActionTone(string text)
    {
        if (text.Contains("неверно", StringComparison.OrdinalIgnoreCase))
        {
            return ("✕", Color.FromRgb(58, 18, 23), Color.FromRgb(179, 62, 73), Color.FromRgb(255, 135, 145));
        }

        if (text.Contains("верно", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("замыкает цепочку", StringComparison.OrdinalIgnoreCase))
        {
            return ("✓", Color.FromRgb(21, 56, 37), Color.FromRgb(61, 160, 101), Color.FromRgb(133, 232, 173));
        }

        if (text.Contains("банк", StringComparison.OrdinalIgnoreCase))
        {
            return ("₽", Color.FromRgb(18, 34, 64), Color.FromRgb(76, 118, 214), Color.FromRgb(168, 195, 255));
        }

        if (text.Contains("дуэль", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("финал", StringComparison.OrdinalIgnoreCase))
        {
            return ("◆", Color.FromRgb(57, 43, 18), Color.FromRgb(192, 149, 45), Color.FromRgb(255, 224, 140));
        }

        if (text.Contains("выбывает", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("голос", StringComparison.OrdinalIgnoreCase))
        {
            return ("!", Color.FromRgb(53, 31, 17), Color.FromRgb(201, 127, 62), Color.FromRgb(255, 187, 119));
        }

        return ("•", Color.FromRgb(48, 38, 23), Color.FromRgb(122, 94, 45), Color.FromRgb(255, 217, 138));
    }

    private void UpdateGameplayFocusZones(GameState state)
    {
        var dimLeft = state is GameState.Playing or GameState.FinalDuel;
        var dimRight = state is GameState.Idle or
            GameState.RoundReady or
            GameState.IntroOpening or
            GameState.IntroNarrative or
            GameState.PlayerIntro or
            GameState.RulesExplanation;

        DimGameplayLeftScrim.Visibility = dimLeft ? Visibility.Visible : Visibility.Collapsed;
        DimGameplayRightScrim.Visibility = dimRight ? Visibility.Visible : Visibility.Collapsed;
    }
}
