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
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(58, 68, 84)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(46, 57, 74)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(52, 64, 86)),
            _ => new SolidColorBrush(Color.FromRgb(41, 49, 68))
        };
        PlayLeftRailBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(25, 24, 17)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(22, 28, 42)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(24, 31, 46)),
            _ => new SolidColorBrush(Color.FromRgb(26, 29, 39))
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
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(26, 23, 16)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(42, 18, 22)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(13, 25, 35)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(16, 25, 40)),
            _ => new SolidColorBrush(Color.FromRgb(13, 21, 34))
        };

        TimerIconBadge.BorderBrush = accentBrush;
        TimerIconBadge.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(41, 33, 18)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(54, 23, 28)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(16, 35, 46)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(22, 38, 58)),
            _ => new SolidColorBrush(Color.FromRgb(13, 23, 38))
        };

        PlayQuestionHeaderBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(103, 82, 39)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(36, 65, 74)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(54, 77, 122)),
            _ => new SolidColorBrush(Color.FromRgb(35, 42, 57))
        };
        PlayQuestionHeaderBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(28, 24, 18)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(22, 29, 36)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(22, 29, 42)),
            _ => new SolidColorBrush(Color.FromRgb(22, 26, 37))
        };

        PlayLastActionBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(98, 79, 39)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(38, 63, 71)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(49, 67, 103)),
            _ => new SolidColorBrush(Color.FromRgb(40, 50, 72))
        };
        PlayLastActionBorder.Background = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(28, 23, 16)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(18, 28, 35)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(19, 27, 38)),
            _ => new SolidColorBrush(Color.FromRgb(20, 25, 35))
        };
        PlayLastActionBorder.Visibility = isFinalDuel
            ? Visibility.Collapsed
            : Visibility.Visible;

        PlayBoardBorder.BorderBrush = state switch
        {
            GameState.FinalDuel => new SolidColorBrush(Color.FromRgb(141, 111, 49)),
            GameState.Playing when _roundSecondsRemaining <= 10 => new SolidColorBrush(Color.FromRgb(152, 57, 66)),
            GameState.Playing => new SolidColorBrush(Color.FromRgb(39, 83, 94)),
            GameState.RoundReady => new SolidColorBrush(Color.FromRgb(57, 84, 133)),
            _ => new SolidColorBrush(Color.FromRgb(34, 48, 76))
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
            return ("—", Color.FromRgb(24, 28, 38), Color.FromRgb(47, 56, 77), Color.FromRgb(167, 177, 198));
        }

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
            return ("◆", Color.FromRgb(27, 35, 46), Color.FromRgb(102, 122, 149), Color.FromRgb(228, 236, 247));
        }

        if (text.Contains("выбывает", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("голос", StringComparison.OrdinalIgnoreCase))
        {
            return ("!", Color.FromRgb(53, 31, 17), Color.FromRgb(201, 127, 62), Color.FromRgb(255, 187, 119));
        }

        return ("•", Color.FromRgb(30, 35, 44), Color.FromRgb(92, 106, 126), Color.FromRgb(222, 230, 240));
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
            ? new SolidColorBrush(Color.FromRgb(60, 111, 168))
            : remoteAvailable
                ? new SolidColorBrush(Color.FromRgb(41, 80, 137))
                : new SolidColorBrush(Color.FromRgb(29, 48, 71));
        BtnShowQr.BorderBrush = qrIsActive
            ? new SolidColorBrush(Color.FromRgb(211, 224, 235))
            : _webRemote.IsLocalhostOnly
                ? new SolidColorBrush(Color.FromRgb(219, 181, 116))
                : remoteAvailable
                    ? new SolidColorBrush(Color.FromRgb(122, 167, 209))
                    : new SolidColorBrush(Color.FromRgb(86, 125, 173));
        BtnShowQr.Foreground = qrIsActive || remoteAvailable
            ? new SolidColorBrush(Color.FromRgb(239, 245, 250))
            : new SolidColorBrush(Color.FromRgb(188, 202, 221));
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
            ? Color.FromRgb(219, 142, 68)
            : _filmVotesAccepted
                ? Color.FromRgb(67, 193, 168)
                : showVotingPanel
                    ? Color.FromRgb(101, 149, 255)
                    : Color.FromRgb(69, 86, 114);

        PredictionCardBorder.BorderBrush = new SolidColorBrush(votingAccent);
        PredictionCardBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(22, 31, 44))
            : new SolidColorBrush(Color.FromRgb(20, 27, 38));
        PredictionCardBorder.Opacity = hasSnapshot || showVotingPanel ? 1 : 0.82;
        TxtPrediction.Foreground = new SolidColorBrush(votingAccent);
        TxtPredictionValue.Foreground = !string.IsNullOrWhiteSpace(_filmTieMessage)
            ? new SolidColorBrush(Color.FromRgb(255, 226, 186))
            : showVotingPanel
                ? new SolidColorBrush(Color.FromRgb(232, 239, 252))
                : new SolidColorBrush(Color.FromRgb(211, 219, 235));

        KpiRoundCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiAverageBankCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiStrongestCard.Opacity = hasSnapshot ? 1 : 0.72;
        KpiDurationCard.Opacity = hasSnapshot ? 1 : 0.72;

        AnalyticsDataPanelBorder.BorderBrush = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(34, 44, 58))
            : new SolidColorBrush(Color.FromRgb(32, 40, 53));
        AnalyticsDataPanelBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(18, 24, 35))
            : new SolidColorBrush(Color.FromRgb(18, 24, 35));

        var filmAccent = (_filmVotingStage == 0 ? 1 : _filmVotingStage) switch
        {
            1 => Color.FromRgb(50, 64, 86),
            2 => Color.FromRgb(49, 75, 79),
            3 => Color.FromRgb(84, 76, 52),
            4 => Color.FromRgb(79, 65, 68),
            _ => Color.FromRgb(39, 47, 60)
        };

        FilmVotingDetailBorder.BorderBrush = new SolidColorBrush(showVotingPanel
            ? filmAccent
            : Color.FromRgb(33, 41, 56));
        FilmVotingDetailBorder.Background = showVotingPanel
            ? new SolidColorBrush(Color.FromRgb(17, 24, 35))
            : new SolidColorBrush(Color.FromRgb(18, 24, 35));

        BtnExportCsv.IsEnabled = true;
        BtnExportHtml.IsEnabled = true;
        BtnExportCsv.IsHitTestVisible = hasSnapshot;
        BtnExportHtml.IsHitTestVisible = hasSnapshot;
        BtnExportCsv.Opacity = hasSnapshot ? 1 : 0.82;
        BtnExportHtml.Opacity = hasSnapshot ? 1 : 0.82;
    }

    private void RefreshDirectorSectionChrome(GameState currentState, int launchedScreens, bool introAvailable)
    {
        var cardBackground = Color.FromRgb(16, 23, 33);
        var defaultBorder = Color.FromRgb(30, 42, 57);
        var activeBorder = Color.FromRgb(67, 95, 131);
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

        DirectorGraphicsLogoBorder.Background = new SolidColorBrush(Color.FromRgb(14, 21, 31));
        DirectorGraphicsLogoBorder.BorderBrush = new SolidColorBrush(activeView == DirectorPanelViewGraphics
            ? Color.FromRgb(58, 84, 117)
            : Color.FromRgb(35, 45, 60));
        DirectorSidebarBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(37, 42, 54));
    }

    private void RefreshFooterChrome()
    {
        var (label, fill, border, text) = _sessionStarted
            ? _engine.CurrentState switch
            {
                GameState.FinalDuel => ("DUEL", Color.FromRgb(27, 35, 46), Color.FromRgb(102, 122, 149), Color.FromRgb(228, 236, 247)),
                GameState.Voting or GameState.Reveal or GameState.Discussion => ("VOTE", Color.FromRgb(22, 37, 67), Color.FromRgb(76, 118, 214), Color.FromRgb(180, 209, 255)),
                GameState.RoundReady => ("READY", Color.FromRgb(22, 35, 62), Color.FromRgb(78, 122, 222), Color.FromRgb(195, 215, 255)),
                GameState.Playing => ("LIVE", Color.FromRgb(20, 55, 40), Color.FromRgb(44, 132, 98), Color.FromRgb(138, 255, 201)),
                _ => ("LIVE", Color.FromRgb(20, 55, 40), Color.FromRgb(44, 132, 98), Color.FromRgb(138, 255, 201))
            }
            : ("STBY", Color.FromRgb(40, 44, 54), Color.FromRgb(86, 95, 115), Color.FromRgb(202, 210, 226));

        var statusTextColor = _isLogPanelOpen
            ? Color.FromRgb(233, 240, 253)
            : Color.FromRgb(216, 226, 242);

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
            ? new SolidColorBrush(Color.FromRgb(14, 21, 31))
            : new SolidColorBrush(Color.FromRgb(12, 17, 24));
        FooterBarBorder.BorderBrush = new SolidColorBrush(_isLogPanelOpen
            ? Color.FromRgb(42, 61, 94)
            : Color.FromRgb(32, 40, 56));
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
            ? new SolidColorBrush(Color.FromRgb(10, 15, 24))
            : new SolidColorBrush(Color.FromRgb(12, 16, 23));
    }

    private static void ApplyCardChrome(Border border, Color background, Color borderColor)
    {
        border.Background = new SolidColorBrush(background);
        border.BorderBrush = new SolidColorBrush(borderColor);
    }
}
