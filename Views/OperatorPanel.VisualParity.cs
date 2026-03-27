using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WeakestLink.Core;

namespace WeakestLink.Views;

public partial class OperatorPanel
{
    private static readonly double TimerRingDashUnits = 2 * Math.PI * 38d / 8d;

    private void RefreshGameplayVisualChrome(GameState state, bool isReady, bool isPlaying, bool isFinalDuel)
    {
        RefreshGameplayShellChrome(state);
        RefreshTimerChrome(state);
        RefreshStartActionState(state, isReady, isPlaying, isFinalDuel);
        RefreshLastActionChrome();
        UpdateGameplayFocusZones(state);
    }

    private void RefreshGameplayShellChrome(GameState state)
    {
        var accentBrush = ResolveTimerAccentBrush(state);
        var isFinalDuel = state == GameState.FinalDuel;

        PlayLeftRailBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(62, 54, 30)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(30, 50, 50)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(36, 46, 66)),
            _ => new SolidColorBrush(Color.FromRgb(42, 42, 46))
        };
        PlayLeftRailBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(22, 20, 14)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(14, 22, 22)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(16, 18, 26)),
            _ => new SolidColorBrush(Color.FromRgb(20, 20, 22))
        };
        PlayLeftRailBorder.Opacity = _sessionStarted ? 1 : 0.9;
        PlayLeftRailBorder.Visibility = isFinalDuel ? Visibility.Collapsed : Visibility.Visible;
        PlayLeftRailColumn.Width = isFinalDuel
            ? new GridLength(0)
            : new GridLength(212);
        PlayMainStageGrid.Margin = isFinalDuel
            ? new Thickness(0)
            : new Thickness(16, 0, 0, 0);
        PlayQuestionHeaderGapColumn.Width = isFinalDuel
            ? new GridLength(0)
            : new GridLength(18);
        PlayQuestionHeaderActionColumn.Width = isFinalDuel
            ? new GridLength(0)
            : new GridLength(344);

        PlayTimerCardBorder.BorderBrush = accentBrush;
        PlayTimerCardBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(24, 22, 14)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(30, 14, 16)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(14, 20, 20)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(14, 16, 26)),
            _ => new SolidColorBrush(Color.FromRgb(18, 18, 20))
        };

        TimerIconBadge.BorderBrush = accentBrush;
        TimerIconBadge.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(34, 30, 16)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(40, 18, 20)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(16, 28, 28)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(18, 22, 36)),
            _ => new SolidColorBrush(Color.FromRgb(22, 22, 26))
        };

        PlayQuestionHeaderBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(100, 82, 36)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(30, 58, 58)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(40, 52, 80)),
            _ => new SolidColorBrush(Color.FromRgb(42, 42, 46))
        };
        PlayQuestionHeaderBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(22, 20, 14)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(16, 22, 22)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(16, 18, 26)),
            _ => new SolidColorBrush(Color.FromRgb(22, 22, 24))
        };

        PlayLastActionBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(94, 78, 36)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(28, 52, 52)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(36, 48, 72)),
            _ => new SolidColorBrush(Color.FromRgb(38, 38, 42))
        };
        PlayLastActionBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(22, 20, 14)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(14, 20, 20)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(14, 16, 24)),
            _ => new SolidColorBrush(Color.FromRgb(20, 20, 22))
        };
        PlayLastActionBorder.Visibility = isFinalDuel
            ? Visibility.Collapsed
            : Visibility.Visible;

        PlayBoardBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(140, 110, 46)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(150, 56, 62)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(34, 72, 72)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(46, 60, 96)),
            _ => new SolidColorBrush(Color.FromRgb(42, 42, 46))
        };
        PlayBoardBorder.Opacity = _sessionStarted ? 1 : 0.94;
        PlayBoardBorder.Padding = isFinalDuel
            ? new Thickness(24, 22, 24, 22)
            : new Thickness(30);

        PlayFinalDuelPanel.Height = isFinalDuel ? 170 : 208;
        PlayFinalDuelPanel.Margin = isFinalDuel
            ? new Thickness(0, 0, 0, 10)
            : new Thickness(0, 0, 0, 12);

        PlayQuestionCardBorder.MinHeight = isFinalDuel ? 176 : 198;
        PlayQuestionCardBorder.Padding = isFinalDuel
            ? new Thickness(20, 14, 20, 14)
            : new Thickness(24, 20, 24, 18);
        PlayRoundScenarioBorder.Visibility = isFinalDuel
            ? Visibility.Collapsed
            : Visibility.Visible;
        PlayActionButtonsGrid.Margin = isFinalDuel
            ? new Thickness(0)
            : new Thickness(0, 12, 0, 0);
        PlayActionGapOneColumn.Width = isFinalDuel
            ? new GridLength(16)
            : new GridLength(12);
        PlayActionBankColumn.Width = isFinalDuel
            ? new GridLength(0)
            : new GridLength(1, GridUnitType.Star);
        PlayActionGapTwoColumn.Width = isFinalDuel
            ? new GridLength(0)
            : new GridLength(12);
        BtnBank.Visibility = isFinalDuel
            ? Visibility.Collapsed
            : Visibility.Visible;

        TxtQuestion.FontSize = isFinalDuel ? 27 : 32;
        TxtQuestion.LineHeight = isFinalDuel ? 34 : 40;
        TxtQuestion.Margin = isFinalDuel
            ? new Thickness(20, 4, 20, 18)
            : new Thickness(24, 6, 24, 24);

        TxtAnswer.FontSize = isFinalDuel ? 24 : 30;
        TxtAnswer.Margin = isFinalDuel
            ? new Thickness(0, 8, 0, 0)
            : new Thickness(0, 10, 0, 0);
    }

    private void RefreshTimerChrome(GameState state)
    {
        var accentBrush = ResolveTimerAccentBrush(state);
        TxtTimer.Foreground = accentBrush;
        TimerProgressRing.Stroke = accentBrush;
        TimerProgressRing.Opacity = _sessionStarted ? 1 : 0.55;
        TxtTimerState.Visibility = Visibility.Collapsed;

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
        if (_awaitingFinalTransition)
        {
            TxtStartClockLabel.Text = "ФИНАЛ";
            TxtStartClockSubLabel.Text = "переход к дуэли";
            TxtRoundActionHint.Text = "Префинальный раунд закрыт. Нажмите «ПЕРЕЙТИ К ФИНАЛУ», затем зафиксируйте выбор первого отвечающего.";
            TxtStartClockSubLabel.Visibility = Visibility.Visible;
            return;
        }

        if (_isFinalPreparationActive)
        {
            TxtStartClockLabel.Text = "ПРИМЕНИТЬ";
            TxtStartClockSubLabel.Text = "ждём решения студии";
            TxtRoundActionHint.Text = "Сильное звено 7-го раунда выбирает, кто начинает финальную дуэль. Подтвердите выбор кнопкой «ПРИМЕНИТЬ».";
            TxtStartClockSubLabel.Visibility = Visibility.Visible;
            return;
        }

        (TxtStartClockLabel.Text, TxtStartClockSubLabel.Text, TxtRoundActionHint.Text) = state switch
        {
            GameState.RoundReady when IsPrefinalRound => (
                "▶ START",
                "prefinal round",
                "Префинальный 7-й раунд готов. Голосование отключено, а заработанный банк автоматически удвоится."),
            GameState.RoundReady => (
                "▶ START",
                "start the clock",
                "Раунд готов. Нажмите START O'CLOCK для запуска таймера."),
            GameState.Playing => (
                "STARTED ✔",
                "clock is running",
                "Раунд уже в эфире. Активны НЕВЕРНО, БАНК и ВЕРНО."),
            GameState.FinalDuel => (
                "DUEL",
                "timer not used",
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

        TxtStartClockSubLabel.Visibility = state is GameState.RoundReady or GameState.Playing
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void RefreshLastActionChrome()
    {
        var tone = ResolveLastActionTone(TxtLastAction.Text);
        LastActionIconBadge.Background = new SolidColorBrush(tone.Fill);
        LastActionIconBadge.BorderBrush = new SolidColorBrush(tone.Border);
        TxtLastActionGlyph.Foreground = new SolidColorBrush(tone.Text);
        TxtLastActionGlyph.Text = tone.Glyph;
        TxtLastAction.Foreground = new SolidColorBrush(tone.Text);
    }

    private static (string Glyph, Color Fill, Color Border, Color Text) ResolveLastActionTone(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text == "—")
        {
            return ("—", Color.FromRgb(26, 26, 30), Color.FromRgb(42, 42, 46), Color.FromRgb(142, 142, 150));
        }

        if (text.Contains("неверно", StringComparison.OrdinalIgnoreCase))
        {
            return ("✕", Color.FromRgb(50, 16, 20), Color.FromRgb(248, 113, 113), Color.FromRgb(254, 202, 202));
        }

        if (text.Contains("верно", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("замыкает цепочку", StringComparison.OrdinalIgnoreCase))
        {
            return ("✓", Color.FromRgb(14, 40, 28), Color.FromRgb(52, 211, 153), Color.FromRgb(209, 250, 229));
        }

        if (text.Contains("банк", StringComparison.OrdinalIgnoreCase))
        {
            return ("₽", Color.FromRgb(30, 24, 14), Color.FromRgb(251, 191, 36), Color.FromRgb(254, 243, 199));
        }

        if (text.Contains("дуэль", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("финал", StringComparison.OrdinalIgnoreCase))
        {
            return ("◆", Color.FromRgb(26, 26, 30), Color.FromRgb(96, 165, 250), Color.FromRgb(219, 234, 254));
        }

        if (text.Contains("выбывает", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("голос", StringComparison.OrdinalIgnoreCase))
        {
            return ("!", Color.FromRgb(40, 28, 14), Color.FromRgb(251, 146, 60), Color.FromRgb(254, 215, 170));
        }

        return ("•", Color.FromRgb(26, 26, 30), Color.FromRgb(90, 90, 98), Color.FromRgb(176, 176, 184));
    }

    private void UpdateGameplayFocusZones(GameState state)
    {
        var dimLeft = _awaitingFinalTransition || _isFinalPreparationActive;
        var dimRight = _awaitingFinalTransition ||
            _isFinalPreparationActive ||
            state is GameState.IntroOpening or
            GameState.IntroNarrative or
            GameState.PlayerIntro or
            GameState.RulesExplanation;

        DimGameplayLeftScrim.Visibility = dimLeft ? Visibility.Visible : Visibility.Collapsed;
        DimGameplayRightScrim.Visibility = dimRight ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshTopShellVisualChrome()
    {
        var remoteAvailable = !string.IsNullOrWhiteSpace(_remoteUrl);
        var qrIsActive = QrPopup.IsOpen;

        BtnShowQr.Background = qrIsActive
            ? new SolidColorBrush(Color.FromRgb(42, 42, 46))
            : new SolidColorBrush(Color.FromRgb(26, 26, 30));
        BtnShowQr.BorderBrush = qrIsActive
            ? new SolidColorBrush(Color.FromRgb(90, 90, 96))
            : new SolidColorBrush(Color.FromRgb(42, 42, 46));
        BtnShowQr.Foreground = qrIsActive || remoteAvailable
            ? new SolidColorBrush(Color.FromRgb(240, 240, 242))
            : new SolidColorBrush(Color.FromRgb(142, 142, 150));
        BtnShowQr.Opacity = remoteAvailable ? 1 : 0.82;
        BtnShowQr.ToolTip = !remoteAvailable
            ? "Веб-пульт не запущен"
            : _webRemote.IsLocalhostOnly
                ? "QR доступен, но адрес виден только локально"
                : "Показать QR веб-пульта";

        TxtQuestionCounter.Opacity = _sessionStarted ? 1 : 0.72;
        ModeIndicatorBadge.Opacity = _sessionStarted ? 0.84 : 1;
        BroadcastIndicatorBadge.Opacity = _sessionStarted ? 1 : 0.84;
    }

    private void RefreshAnalyticsVisualChrome(bool showVotingPanel)
    {
        var hasSnapshot = _analyticsSnapshot is not null;
        var votingAccent = !string.IsNullOrWhiteSpace(_filmTieMessage)
            ? Color.FromRgb(251, 146, 60)
            : _filmVotesAccepted
                ? Color.FromRgb(45, 212, 191)
                : showVotingPanel
                    ? Color.FromRgb(96, 165, 250)
                    : Color.FromRgb(58, 58, 62);

        PredictionCardBorder.BorderBrush = new SolidColorBrush(votingAccent);
        PredictionCardBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(20, 20, 24))
            : new SolidColorBrush(Color.FromRgb(18, 18, 22));
        PredictionCardBorder.Opacity = hasSnapshot || showVotingPanel ? 1 : 0.82;
        TxtPrediction.Foreground = new SolidColorBrush(votingAccent);
        TxtPredictionValue.Foreground = !string.IsNullOrWhiteSpace(_filmTieMessage)
            ? new SolidColorBrush(Color.FromRgb(254, 215, 170))
            : showVotingPanel
                ? new SolidColorBrush(Color.FromRgb(219, 234, 254))
                : new SolidColorBrush(Color.FromRgb(176, 176, 184));

        KpiRoundCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiAverageBankCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiStrongestCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiDurationCard.Opacity = hasSnapshot ? 1 : 0.72;

        AnalyticsDataPanelBorder.BorderBrush = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(35, 35, 40))
            : new SolidColorBrush(Color.FromRgb(30, 30, 34));
        AnalyticsDataPanelBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(16, 16, 20))
            : new SolidColorBrush(Color.FromRgb(16, 16, 20));

        var filmAccent = (_filmVotingStage == 0 ? 1 : _filmVotingStage) switch
        {
            1 => Color.FromRgb(42, 42, 50),
            2 => Color.FromRgb(30, 50, 50),
            3 => Color.FromRgb(50, 44, 30),
            4 => Color.FromRgb(50, 36, 38),
            _ => Color.FromRgb(36, 36, 40)
        };

        FilmVotingDetailBorder.BorderBrush = new SolidColorBrush(showVotingPanel
            ? filmAccent
            : Color.FromRgb(30, 30, 34));
        FilmVotingDetailBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(14, 14, 18))
            : new SolidColorBrush(Color.FromRgb(16, 16, 20));

        BtnExportCsv.IsEnabled = true;
        BtnExportHtml.IsEnabled = true;
        BtnExportCsv.IsHitTestVisible = hasSnapshot;
        BtnExportHtml.IsHitTestVisible = hasSnapshot;
        BtnExportCsv.Opacity = hasSnapshot ? 1 : 0.82;
        BtnExportHtml.Opacity = hasSnapshot ? 1 : 0.82;
    }

    private void RefreshDirectorSectionChrome(GameState currentState, int launchedScreens, bool introAvailable)
    {
        var cardBackground = Color.FromRgb(18, 18, 22);
        var defaultBorder = Color.FromRgb(30, 30, 34);
        var activeBorder = Color.FromRgb(58, 58, 66);
        var activeView = _currentDirectorPanelView;

        ApplyCardChrome(
            DirectorRoundSectionBorder,
            cardBackground,
            activeView == DirectorPanelViewRound ? activeBorder : defaultBorder);
        ApplyCardChrome(
            DirectorScreensSectionBorder,
            cardBackground,
            activeView == DirectorPanelViewScreens ? activeBorder : defaultBorder);
        ApplyCardChrome(
            DirectorGraphicsSectionBorder,
            cardBackground,
            activeView == DirectorPanelViewGraphics ? activeBorder : defaultBorder);
        ApplyCardChrome(
            DirectorIntroSectionBorder,
            cardBackground,
            activeView == DirectorPanelViewShow ? activeBorder : defaultBorder);
        ApplyCardChrome(
            DirectorServiceSectionBorder,
            cardBackground,
            activeView == DirectorPanelViewShow ? activeBorder : defaultBorder);

        DirectorGraphicsLogoBorder.Background = new SolidColorBrush(Color.FromRgb(14, 14, 18));
        DirectorGraphicsLogoBorder.BorderBrush = new SolidColorBrush(activeView == DirectorPanelViewGraphics
            ? Color.FromRgb(50, 50, 58)
            : Color.FromRgb(30, 30, 34));
        DirectorSidebarBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(35, 35, 40));
    }

    private void RefreshFooterChrome()
    {
        var (label, fill, border, text) = _sessionStarted
            ? _engine.CurrentState switch
            {
                GameState.FinalDuel => ("DUEL", Color.FromRgb(30, 24, 14), Color.FromRgb(251, 191, 36), Color.FromRgb(254, 243, 199)),
                GameState.Voting or GameState.Reveal or GameState.Discussion => ("VOTE", Color.FromRgb(14, 20, 40), Color.FromRgb(96, 165, 250), Color.FromRgb(219, 234, 254)),
                GameState.RoundReady => ("READY", Color.FromRgb(14, 18, 38), Color.FromRgb(96, 165, 250), Color.FromRgb(219, 234, 254)),
                GameState.Playing => ("LIVE", Color.FromRgb(14, 30, 22), Color.FromRgb(52, 211, 153), Color.FromRgb(209, 250, 229)),
                _ => ("LIVE", Color.FromRgb(14, 30, 22), Color.FromRgb(52, 211, 153), Color.FromRgb(209, 250, 229))
            }
            : ("STBY", Color.FromRgb(26, 26, 30), Color.FromRgb(58, 58, 62), Color.FromRgb(142, 142, 150));

        var statusTextColor = _isLogPanelOpen
            ? Color.FromRgb(240, 240, 242)
            : Color.FromRgb(176, 176, 184);

        if (_footerNoticeOverride is FooterNoticeState notice)
        {
            label = notice.Label;
            fill = notice.Fill;
            border = notice.Border;
            text = notice.Text;
            statusTextColor = notice.Status;
        }

        FooterLiveBadge.Background = new SolidColorBrush(fill);
        FooterLiveBadge.BorderBrush = new SolidColorBrush(border);
        TxtFooterMode.Text = label;
        TxtFooterMode.Foreground = new SolidColorBrush(text);

        FooterBarBorder.Background = _isLogPanelOpen
            ? new SolidColorBrush(Color.FromRgb(14, 14, 18))
            : new SolidColorBrush(Color.FromRgb(12, 12, 14));
        FooterBarBorder.BorderBrush = new SolidColorBrush(_isLogPanelOpen
            ? Color.FromRgb(42, 42, 50)
            : Color.FromRgb(30, 30, 34));
        TxtFooterStatus.Foreground = new SolidColorBrush(statusTextColor);

        TxtLogPanelTitle.Text = _engine.CurrentState switch
        {
            GameState.FinalDuel => "ЛОГ ФИНАЛЬНОЙ ДУЭЛИ",
            GameState.Voting or GameState.Reveal or GameState.Discussion => "ЛОГ ГОЛОСОВАНИЯ",
            _ => "ЛОГ СОБЫТИЙ"
        };
        TxtLogPanelTitle.Foreground = new SolidColorBrush(text);
        LogPanelBorder.BorderBrush = new SolidColorBrush(border);
        LogPanelBorder.Background = _isLogPanelOpen
            ? new SolidColorBrush(Color.FromRgb(10, 10, 14))
            : new SolidColorBrush(Color.FromRgb(12, 12, 14));
    }

    private static void ApplyCardChrome(Border border, Color background, Color borderColor)
    {
        border.Background = new SolidColorBrush(background);
        border.BorderBrush = new SolidColorBrush(borderColor);
    }
}
