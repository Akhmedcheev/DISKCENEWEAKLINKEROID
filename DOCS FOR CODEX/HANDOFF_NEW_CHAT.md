# HANDOFF — Weakest Link Operator Panel UI/UX

## Проект
WPF-приложение "Слабое Звено" — панель оператора/ведущего для игрового шоу.
Workspace: `I:\WEAKEST LINK SOPFTWARE AI TESTERING FINALE REFACTORED`

## Состояние сборки
✅ **ЧИСТАЯ** — 0 ошибок, 0 предупреждений (`dotnet build`)

---

## Ключевые файлы

| Файл | Роль |
|------|------|
| `Views/OperatorPanel.xaml` | Главный UI — весь лейаут (~3076 строк) |
| `Views/Styles/ObsidianStyles.xaml` | Все стили кнопок, тем, цветов |
| `Views/Styles/UIConstants.xaml` | Ресурсы: цвета, размеры шрифтов, константы |
| `Views/OperatorPanel.Shell.UI.cs` | Лог, строки статуса, аналитика grid |
| `Views/OperatorPanel.Voting.Film.cs` | Логика "Съёмочного голосования" |
| `Views/OperatorPanel.Session.cs` | FreezeRoster, старт сессии |
| `Views/OperatorPanel.Settings.cs` | OpenRoundAnalytics, переход к аналитике |

---

## Дизайн-система (Bento Box / Obsidian Dark)

### Цветовая палитра
- Фон приложения: `#0D0F13`
- Карточки/секции: `#16191F`
- Глубокий фон: `#0F1115`
- Граница: `#252A36`
- Текст основной: `White`
- Текст вторичный: `#747A8A`
- Акцент синий: `#0A84FF`
- Акцент жёлтый/оранжевый: `#E67E22`
- Красный/удаление: `#E54D4D`
- Зелёный (минимально): `#238636`

### Стили кнопок (ObsidianStyles.xaml)
- `AccentButton` — синий `#0A84FF` (основное действие)
- `WarningButton` — жёлтый/оранжевый `#E67E22` (START SESSION)
- `GhostButton` — прозрачный с рамкой (вторичные действия)
- `RedButton` — красный (удаление, исключение)
- `SuccessButton` — зелёный (добавить)
- `FlatButton` — без рамки (утилиты)

---

## Структура OperatorPanel.xaml

### Навигация (Activity Bar)
Узкая левая панель с иконками:
- `BtnNavSetup` — ЛОББИ (участники)
- `BtnNavPlay` — ИГРА
- `BtnNavStats` — АНАЛИТИКА
- `BtnNavEditor` — РЕДАКТОР вопросов
- `BtnNavSettings` — НАСТРОЙКИ

### Контексты (центральная область)
```
SetupContext    → Карточки участников + футер УТВЕРДИТЬ/START SESSION
PlayContext     → Игровой процесс (вопросы, банк, таймер)
AnalyticsContext → Аналитика + голосование (описание ниже)
EditorContext   → Редактор вопросов
SettingsContext → Настройки
TransitionOverlay → Экран перехода между раундами
```

---

## ANALYTICS CONTEXT — подробная структура

```
AnalyticsContext (Grid, 4 строки):
├── Row 0 (Auto): Заголовок "ANALYTICS" + фильтр раундов R1..R7 + "ПРОГНОЗ ВЫБЫВАНИЯ"
├── Row 1 (Auto): UniformGrid — 4 Bento-карты (ИГРЫ / СР.БАНК / СИЛЬНОЕ ЗВЕНО / ВРЕМЯ РАУНДА)
├── Row 2 (*): StackPanel:
│   ├── Grid (3 колонки):
│   │   ├── Col 0: DataGrid AnalyticsPlayersGrid (ИГРОК/ВЕРНО/НЕВЕРНО/ПОТЕРИ/БАНК/ПРОГНОЗ)
│   │   ├── Col 1: spacer 16px
│   │   └── Col 2: VotePanelBorder — "ГОЛОСУЕТ ЗА" + VoteEntriesPanel + BtnAcceptVotes
│   └── FilmVotingPanel (Collapsed по умолчанию, появляется ПОД таблицей при голосовании)
└── Row 3 (Auto): Decision Hub Footer (всегда виден):
    ├── ExpressVotingPanel: таймер + кнопки ① VOTE ② END ③ REVEAL ④ VERDICT
    ├── FullVotingPanel (Collapsed)
    ├── RevealProgressPanel (Collapsed)
    ├── VotingBorder — исключение + EliminationComboBox + BtnEliminate
    ├── MUSIC CONTROL (Collapsed)
    ├── BtnToFinal (Collapsed)
    └── BtnCloseRoundFromAnalytics
```

### FilmVotingPanel — "Съёмочное голосование"
Появляется АВТОМАТИЧЕСКИ при открытии аналитики через `OpenRoundAnalytics()`.
Находится в `Row 2` (StackPanel), прямо под таблицей — **объединён с таблицей** визуально.

Stepper-кнопки (IsEnabled управляется из `OperatorPanel.Voting.Film.cs`):
```
① ОТБИВКА → ② МОТОР → ③ ТАБЛИЧКИ → ④ ОБСУЖДЕНИЕ
```
Шаги: `ШАГ 1/4` → `2/4` → `3/4` → `4/4 (Завершение)`

Внутри панели (фиксированная высота MinHeight="180"):
- `FilmVoteCollectionPanel` — "заполните голоса" (Collapsed/Visible)
- `FilmVoteResultsPanel` — итоги голосования (TxtFilmVoteResults, TxtFilmVoteTally)
- `FilmTieInfoPanel` — ничья (оранжевый, Collapsed)
- `FilmEliminatePanel` — ВЫБЫВАЕТ + BtnFilmEliminate (RedButton)

---

## SETUP CONTEXT — Лобби

### Карточки участников (LstPlayers ItemTemplate)
- Ширина: `106px`, Margin: `4`, CornerRadius: `8`
- Фото-зона: `Height="80"`, фон `#0F1115`
- Неймплейт: имя `FontSize="12" FontWeight="Bold"`, город `FontSize="9" Foreground="#8A91A6"`
- Номерной бейдж: `20x20`, `CornerRadius="0,0,8,0"`, синий `#0A84FF`

### Футер лобби
- `BtnRosterConfirm` → Style=`AccentButton` (синий), MinWidth=160, "✓ УТВЕРДИТЬ"
- `BtnStartSession` → Style=`WarningButton` (жёлтый), MinWidth=200, "▶ START SESSION"
- `TxtRosterConfirmedBadge` — бейдж "✓ УТВЕРЖДЁН": фон `#1C212A`, рамка `#0A84FF`, текст `#0A84FF`

---

## Панель "ГОЛОСУЕТ ЗА" (VotePanelBorder)

```
Width: 220px (Col 2 Analytics)
Padding: 12,8
Каждая строка VoteEntriesPanel: Height=22, Margin=0,0.5
  TextBlock: FontSize=11, имя игрока
  ComboBox: Height=20, FontSize=10, Width=100
BtnAcceptVotes: Height=28, Style=AccentButton, "✓ ПРИНЯТЬ ГОЛОСА"
```

---

## Ключевые решения и ограничения

1. **Пас как отдельная сущность снят:** отдельной кнопки на пульте нет; **НЕВЕРНО** (`BtnWrong_Click` → `WrongAnswer()`) — единственный игровой сброс цепочки «не в банк». Команды веб-пульта **`WRONG` и `PASS`** в столе ведут в тот же обработчик. **Отдельная статистика по пасам не ведётся и не показывается:** в `StatsAnalyzer` любые остаточные `PlayerStats.Passes` при расчёте раунда **сливаются в «неверно»**, поле пасов в `PlayerRoundStats` обнуляется (`Passes = 0`). В `GameEngine` метод `Pass()` и поле `Passes` остаются лишь наследием/тестами — приложение их в нормальном сценарии не использует.
2. **Нет зелёного цвета** — пользователь против. Используй синий `#0A84FF` вместо зелёного для подтверждений.
3. **FilmVotingPanel** находится в Row 2 Analytics (StackPanel, под таблицей), НЕ в Row 3. Row 3 — только Decision Hub Footer.
4. **Stepper-кнопки Film** управляются через `IsEnabled`, не через `Visibility.Collapsed` — чтобы не прыгал layout.
5. **VotePanelBorder** — `VerticalAlignment="Top"` (не Stretch), чтобы не растягиваться и не обрезать имена.
6. **TxtRosterConfirmedBadge** — показывается/скрывается через `Visibility`, не через текст кнопки.

---

## Недавние изменения (последняя сессия)

1. Уменьшены строки `VoteEntriesPanel`: 22→20px высота, Margin=0,0.5
2. `VotePanelBorder` переключён на `VerticalAlignment="Top"`
3. `BtnAcceptVotes` уменьшен: Height 32→28, Margin 0,12→0,4
4. `FilmVotingPanel` перемещён из Decision Hub Footer в Row 2 (StackPanel под таблицей)
5. Удалён дублирующий `FilmVotingPanel` из секции Footer (вызывал CS0102)
6. Итоговая структура: Film Voting Panel визуально объединён с таблицей аналитики

---

## Что хотел пользователь, но ещё не сделано

- Просмотр шаблонов из `I:\TEMPLATES UI UX PART 4` — пользователь упомянул, что сохранил новые референсы
- Возможно, дальнейшие правки VoteEntriesPanel (обрезание имён)
- Возможные улучшения FilmVotingPanel после объединения с таблицей

---

## Важные пожелания пользователя (зафиксировать!)

- **Никаких ярких/токсичных цветов** — всё должно быть "премиальным"
- **Нет scrollbar** в панелях с именами — лучше уменьшить элементы
- **Нет прыгающего layout** — использовать MinHeight/IsEnabled вместо Visibility
- **"Bento Box" стиль** — карточки с тенью, скруглёнными углами, пространство между элементами
- **Синий — для подтверждений**, жёлтый — для "запустить"
- **Зелёный — минимально**, только там где неизбежно

---

## Транскрипт предыдущих сессий
- `C:\Users\Timontiy\.cursor\projects\i-WEAKEST-LINK-SOPFTWARE-AI-TESTERING-FINALE-REFACTORED/agent-transcripts/8c50cf9d-392b-4737-912c-15d93ded6198/8c50cf9d-392b-4737-912c-15d93ded6198.jsonl`
