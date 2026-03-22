# Инвентаризация Button / ToggleButton в XAML

Автоматически собрано: **238** открывающих тегов (`Button` / `ToggleButton`) в `*.xaml` (без `bin/` и `obj/`).
Из них: **204** `Button`, **34** `ToggleButton`. Без явного `Style`: **54** строк.

**Важно:** в число входят теги внутри `ControlTemplate` и вложенных `ResourceDictionary` (кнопки шаблонов стилей), не только «живые» кнопки на экране.

Колонка **proposed_tier** — черновая привязка к модели из [BUTTON_REDESIGN_RESEARCH.md](BUTTON_REDESIGN_RESEARCH.md); строки с «уточнить» нужно разобрать вручную по контексту экрана.

Также доступен машиночитаемый файл: [BUTTON_INVENTORY_XAML.csv](BUTTON_INVENTORY_XAML.csv).

Повторная генерация: `python docs/_inventory_buttons.py` из корня репозитория.

## Сводка по стилям (топ)

### Style

| Значение | Кол-во |
|----------|--------|
| (не указан — implicit/default) | 54 |
| FlatButton | 50 |
| GhostButton | 22 |
| TitleBarBtn | 18 |
| SegmentedToggleStyle | 9 |
| SuccessButton | 7 |
| AccentButton | 7 |
| GhostToggleStyle | 7 |
| TitleBarCloseBtn | 6 |
| RedButton | 6 |
| MenuItemStyle | 6 |
| NavButtonStyle | 5 |
| ChromaColorButtonStyle | 4 |
| EmergencyMenuRowStyle | 4 |
| WindowControlButton | 4 |
| FilmStepperStepStyle | 4 |
| WindowCloseButton | 3 |
| GameplayChromeKeyButton | 3 |
| … | *(ещё 14)* |

### Файл

| Значение | Кол-во |
|----------|--------|
| Views/OperatorPanel.xaml | 128 |
| Views/SidePanel.xaml | 29 |
| Views/AdvancedSettingsView.xaml | 12 |
| files/MainWindow.xaml | 8 |
| MainWindow.xaml | 8 |
| Views/QuestionEditorWindow.xaml | 8 |
| Views/DarkMessageBox.xaml | 6 |
| Views/Styles/ObsidianStyles.xaml | 5 |
| Views/AudienceScreen.xaml | 4 |
| Views/BroadcastWindow.xaml | 4 |
| Views/HostScreen.xaml | 4 |
| Views/HostScreenModern.xaml | 4 |
| Views/HostScreenModernPremium.xaml | 4 |
| Views/HostScreenPremium.xaml | 4 |
| Views/RoundStatsWindow.xaml | 4 |
| Views/ServiceScreen.xaml | 2 |
| Views/StatsScreen.xaml | 2 |
| Views/WinWinner.xaml | 2 |

## Полная таблица

| Файл | Строка | Тип | x:Name | Style | proposed_tier |
|------|--------|-----|--------|-------|---------------|
| `files/MainWindow.xaml` | 26 | Button | `PrevLevelBtn` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 30 | Button | `NextLevelBtn` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 39 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 41 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 43 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 45 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 47 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `files/MainWindow.xaml` | 56 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 27 | Button | `PrevLevelBtn` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 31 | Button | `NextLevelBtn` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 40 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 42 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 44 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 46 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 48 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `MainWindow.xaml` | 57 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/AdvancedSettingsView.xaml` | 21 | Button | `BtnChromaGreen` | ChromaColorButtonStyle | Tier2–3 (спец. контрол) |
| `Views/AdvancedSettingsView.xaml` | 22 | Button | `BtnChromaBlue` | ChromaColorButtonStyle | Tier2–3 (спец. контрол) |
| `Views/AdvancedSettingsView.xaml` | 23 | Button | `BtnChromaMagenta` | ChromaColorButtonStyle | Tier2–3 (спец. контрол) |
| `Views/AdvancedSettingsView.xaml` | 24 | Button | `BtnChromaBlack` | ChromaColorButtonStyle | Tier2–3 (спец. контрол) |
| `Views/AdvancedSettingsView.xaml` | 27 | Button | `BtnSelfTest` | ToolsPanelSelfTestButton | Tier2 (настройки / диагностика) |
| `Views/AdvancedSettingsView.xaml` | 40 | ToggleButton | `HeaderBtn` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/AdvancedSettingsView.xaml` | 42 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/AdvancedSettingsView.xaml` | 84 | Button | `BtnQuickStart` | FlatButton | — уточнить по экрану |
| `Views/AdvancedSettingsView.xaml` | 87 | Button | `BtnFillRandom` | FlatButton | — уточнить по экрану |
| `Views/AdvancedSettingsView.xaml` | 90 | Button | `BtnDebugTestFinal` | FlatButton | — уточнить по экрану |
| `Views/AdvancedSettingsView.xaml` | 93 | Button | `BtnDebugTestRound7` | FlatButton | — уточнить по экрану |
| `Views/AdvancedSettingsView.xaml` | 99 | Button | `BtnTestTeam1` | FlatButton | — уточнить по экрану |
| `Views/AudienceScreen.xaml` | 212 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/AudienceScreen.xaml` | 214 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/AudienceScreen.xaml` | 215 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/AudienceScreen.xaml` | 216 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/BroadcastWindow.xaml` | 329 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/BroadcastWindow.xaml` | 331 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/BroadcastWindow.xaml` | 332 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/BroadcastWindow.xaml` | 333 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/DarkMessageBox.xaml` | 22 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/DarkMessageBox.xaml` | 26 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/DarkMessageBox.xaml` | 60 | Button | `BtnCancel` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/DarkMessageBox.xaml` | 65 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/DarkMessageBox.xaml` | 88 | Button | `BtnOk` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/DarkMessageBox.xaml` | 93 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/HostScreen.xaml` | 264 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreen.xaml` | 266 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreen.xaml` | 267 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreen.xaml` | 268 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/HostScreenModern.xaml` | 238 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModern.xaml` | 240 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModern.xaml` | 241 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModern.xaml` | 242 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/HostScreenModernPremium.xaml` | 300 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModernPremium.xaml` | 302 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModernPremium.xaml` | 303 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenModernPremium.xaml` | 304 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/HostScreenPremium.xaml` | 372 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenPremium.xaml` | 374 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenPremium.xaml` | 375 | Button | `` | TitleBarBtn | — уточнить по экрану |
| `Views/HostScreenPremium.xaml` | 376 | Button | `` | TitleBarCloseBtn | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 109 | ToggleButton | `ToggleButton` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 112 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 129 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 132 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 135 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 272 | Button | `btnServiceMenu` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 279 | Button | `BtnTitleQR` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 283 | Button | `BtnTakeSelfie` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 288 | Button | `BtnTitleSettings` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 293 | ToggleButton | `TglExtendedMode` | FlatToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 299 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 365 | Button | `BtnStopAudio` | EmergencyMenuRowStyle | Tier2 (меню / сервис) |
| `Views/OperatorPanel.xaml` | 368 | Button | `BtnRestartRound` | EmergencyMenuRowStyle | Tier2 (меню / сервис) |
| `Views/OperatorPanel.xaml` | 370 | Button | `BtnFilmResetVoting` | EmergencyMenuRowStyle | Tier2 (меню / сервис) |
| `Views/OperatorPanel.xaml` | 380 | Button | `BtnCloseSession` | EmergencyMenuRowStyle | Tier2 (меню / сервис) |
| `Views/OperatorPanel.xaml` | 384 | Button | `BtnCloseSessionSplit` | EmergencyMenuChevronStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 388 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 430 | Button | `BtnPanic` | RedButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 441 | Button | `BtnTitleMinimize` | WindowControlButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 447 | Button | `BtnTitleMaximize` | WindowControlButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 453 | Button | `BtnTitleClose` | WindowCloseButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 476 | Button | `BtnLangRU` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 477 | Button | `BtnLangEN` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 492 | Button | `NavBtnProfile` | NavButtonStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 494 | Button | `NavBtnSettings` | NavButtonStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 500 | Button | `NavBtnSetup` | NavButtonStyleActive | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 502 | Button | `NavBtnPlay` | NavButtonStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 504 | Button | `NavBtnStats` | NavButtonStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 507 | Button | `NavBtnEditor` | NavButtonStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 591 | Button | `BtnShowQr` | PillButtonCompact | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1194 | Button | `BtnRosterConfirm` | ObsidianCoreSecondaryButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1205 | Button | `BtnStartSession` | WarningButton | Tier1 (главный CTA сессии/шоу) |
| `Views/OperatorPanel.xaml` | 1532 | Button | `BtnGamePlayPlay` | GameCompactStartClockStyle | Tier0 (gameplay) |
| `Views/OperatorPanel.xaml` | 1547 | Button | `BtnWrong` | GameplayChromeKeyButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1559 | Button | `BtnBank` | GameplayChromeKeyButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1570 | Button | `BtnCorrect` | GameplayChromeKeyButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1631 | Button | `BtnApplyDuel` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1634 | Button | `BtnStartDuel` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1644 | Button | `BtnDuelCorrect` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1645 | Button | `BtnDuelWrong` | RedButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1666 | Button | `BtnEndShow` | AccentButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1708 | Button | `BtnCloseVotePopup` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1753 | Button | `BtnAcceptVotes` | PillButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 1794 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1795 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1796 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1797 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1798 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1799 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1800 | ToggleButton | `` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 1843 | Button | `BtnExportCSV2` | SidebarExportButtonStyle | Tier2–3 (спец. контрол) |
| `Views/OperatorPanel.xaml` | 1850 | Button | `BtnExportHTML2` | SidebarExportButtonStyle | Tier2–3 (спец. контрол) |
| `Views/OperatorPanel.xaml` | 2020 | Button | `BtnFilmSting` | FilmStepperStepStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2022 | Button | `BtnFilmMotor` | FilmStepperStepStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2024 | Button | `BtnFilmReveal` | FilmStepperStepStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2026 | Button | `BtnFilmDiscussion` | FilmStepperStepStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2121 | Button | `BtnFilmEliminate` | RedButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2173 | Button | `BtnStartVoting` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2176 | Button | `BtnEndVoting` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2179 | Button | `BtnReveal` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2182 | Button | `BtnHotDiscussion` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2199 | Button | `BtnConfirmVotes` | AccentButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2268 | Button | `BtnEliminate` | DangerGhostButton | Tier2 (опасное вторичное) |
| `Views/OperatorPanel.xaml` | 2289 | Button | `BtnMusicReveal` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2293 | Button | `BtnMusicVerdict` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2297 | Button | `BtnMusicGeneralBed` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2301 | Button | `BtnMusicAfterShame` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2305 | Button | `BtnMusicStop` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2317 | Button | `BtnToFinal` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2320 | Button | `BtnCloseRoundFromAnalytics` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2355 | Button | `BtnEditorNew` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2357 | Button | `BtnEditorDelete` | RedButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2359 | Button | `BtnEditorLoad` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2361 | Button | `BtnValidateJson` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2391 | Button | `BtnEditorSearchClear` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2406 | ToggleButton | `BtnEditorFilterAll` | EditorFilterTabToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2408 | ToggleButton | `BtnEditorFilterMain` | EditorFilterTabToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2410 | ToggleButton | `BtnEditorFilterFinal` | EditorFilterTabToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2575 | Button | `BtnEditorApply` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2609 | Button | `BtnSettingsLangRU` | SuccessButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2611 | Button | `BtnSettingsLangEN` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2642 | Button | `BtnVoteModeExpress` | AccentButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2645 | Button | `BtnVoteModeFull` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2743 | ToggleButton | `TglHostScreenVersionClassic` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2745 | ToggleButton | `TglHostScreenVersionPremium` | SegmentedToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2763 | Button | `BtnResetSettings` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2797 | Button | `BtnStartRound` | GhostButtonBroadcastReady | Tier1 (пульт Ready) |
| `Views/OperatorPanel.xaml` | 2802 | Button | `BtnPlay` | AccentButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2814 | Button | `BtnNextRound` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2817 | Button | `BtnDebugEndRoundTimer` | PurpleButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2831 | Button | `BtnScreenBroadcast` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2845 | Button | `BtnScreenAudience` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2859 | Button | `BtnScreenHost` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2875 | Button | `BtnAddSidePanel` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2892 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2897 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2902 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2907 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2912 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2917 | Button | `` | MenuItemStyle | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2952 | Button | `BtnLogo` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2962 | ToggleButton | `BtnStyleClassic` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2963 | ToggleButton | `BtnStyleNew` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2968 | ToggleButton | `TglBcTimer` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2969 | ToggleButton | `TglBcChain` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2970 | ToggleButton | `TglBcChainTimer` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2975 | ToggleButton | `TglBcBank` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2976 | ToggleButton | `TglBcDuel` | GhostToggleStyle | Tier2 (toggle/segmented) |
| `Views/OperatorPanel.xaml` | 2992 | Button | `BtnOpeningUI` | AccentButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2995 | Button | `BtnIntro1UI` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2996 | Button | `BtnIntro2UI` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 2997 | Button | `BtnRulesUI` | GhostButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 3022 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 3086 | Button | `BtnIntro1` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3086 | Button | `BtnIntro2` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3086 | Button | `BtnNextQuestion` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3087 | Button | `BtnOpening` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3087 | Button | `BtnIncorrect` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3087 | Button | `BtnRulesIntro` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3096 | Button | `BtnBotTurn` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3096 | ToggleButton | `TglAutoBot` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/OperatorPanel.xaml` | 3097 | Button | `BtnBotGameSemiAuto` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3097 | Button | `BtnBotGameAuto` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3216 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 3304 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 3308 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/OperatorPanel.xaml` | 3328 | Button | `BtnToggleLogs` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/OperatorPanel.xaml` | 3332 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit OperatorPanel — задать явный стиль) |
| `Views/QuestionEditorWindow.xaml` | 38 | Button | `` | WindowControlButton | — уточнить по экрану |
| `Views/QuestionEditorWindow.xaml` | 39 | Button | `` | WindowCloseButton | — уточнить по экрану |
| `Views/QuestionEditorWindow.xaml` | 55 | Button | `BtnLoad` | GhostButton | — уточнить по экрану |
| `Views/QuestionEditorWindow.xaml` | 56 | Button | `BtnSave` | GhostButton | — уточнить по экрану |
| `Views/QuestionEditorWindow.xaml` | 61 | Button | `BtnAdd` | GhostButton | — уточнить по экрану |
| `Views/QuestionEditorWindow.xaml` | 62 | Button | `BtnDelete` | DangerGhostButton | Tier2 (опасное вторичное) |
| `Views/QuestionEditorWindow.xaml` | 63 | Button | `BtnClear` | DangerGhostButton | Tier2 (опасное вторичное) |
| `Views/QuestionEditorWindow.xaml` | 181 | Button | `BtnApplyEdit` | AccentButton | — уточнить по экрану |
| `Views/RoundStatsWindow.xaml` | 36 | Button | `` | WindowControlButton | — уточнить по экрану |
| `Views/RoundStatsWindow.xaml` | 37 | Button | `` | WindowCloseButton | — уточнить по экрану |
| `Views/RoundStatsWindow.xaml` | 221 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/RoundStatsWindow.xaml` | 222 | Button | `` | RedButton | — уточнить по экрану |
| `Views/ServiceScreen.xaml` | 49 | Button | `BtnProgramPad` | AccentButton | — уточнить по экрану |
| `Views/ServiceScreen.xaml` | 57 | Button | `` | RedButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 53 | Button | `BtnSideScreenshot` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 57 | Button | `BtnMoveMonitor` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 61 | Button | `BtnMinimize` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 65 | Button | `BtnClose` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 171 | Button | `BtnNavDashboard` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 180 | Button | `BtnNavLive` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 189 | Button | `BtnNavAnalytics` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 198 | Button | `BtnNavPlayers` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 207 | Button | `BtnNavPreGame` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 216 | Button | `BtnNavSettings` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1199 | Button | `BtnSidePanelPrompterToggle` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1226 | Button | `BtnSendPrompter` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1232 | Button | `BtnClearPrompter` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1244 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1322 | Button | `BtnAnalyticsRAll` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1327 | Button | `BtnAnalyticsR1` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1331 | Button | `BtnAnalyticsR2` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1335 | Button | `BtnAnalyticsR3` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1339 | Button | `BtnAnalyticsR4` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1343 | Button | `BtnAnalyticsR5` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1347 | Button | `BtnAnalyticsR6` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1351 | Button | `BtnAnalyticsR7` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1885 | Button | `BtnApplyPreset` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1943 | Button | `BtnSettingsLangRU` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1946 | Button | `BtnSettingsLangEN` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1955 | Button | `BtnSettingsVoteExpress` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1958 | Button | `BtnSettingsVoteFull` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 1994 | Button | `` | FlatButton | — уточнить по экрану |
| `Views/SidePanel.xaml` | 2002 | Button | `BtnNetworkAccess` | FlatButton | — уточнить по экрану |
| `Views/StatsScreen.xaml` | 40 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/StatsScreen.xaml` | 42 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/Styles/ObsidianStyles.xaml` | 981 | ToggleButton | `ToggleButton` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/Styles/ObsidianStyles.xaml` | 984 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/Styles/ObsidianStyles.xaml` | 1000 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/Styles/ObsidianStyles.xaml` | 1003 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/Styles/ObsidianStyles.xaml` | 1006 | ToggleButton | `` | (не указан — implicit/default) | Tier2 (toggle) — уточнить |
| `Views/WinWinner.xaml` | 121 | Button | `BtnClose` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
| `Views/WinWinner.xaml` | 132 | Button | `` | (не указан — implicit/default) | Tier2–3 (implicit — задать явный стиль) |
