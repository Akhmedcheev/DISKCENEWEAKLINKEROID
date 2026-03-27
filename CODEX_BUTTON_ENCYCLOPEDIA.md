# Энциклопедия кнопок проекта для Codex

## Зачем нужен этот файл

Это внутренний рабочий reference по кнопкам проекта. Его цель:

- не путать **эфирные** кнопки с **debug/service** кнопками;
- не путать **текущий XAML/C#** с **историческими** названиями из старой документации;
- иметь один документ, куда можно быстро посмотреть перед правкой `OperatorPanel`, `SidePanel`, web remote и voting-flow.

---

## Приоритет источников

### Канонический docs-корпус

Самый верхний authority для этой системы:

- прямые пояснения пользователя;
- пользовательские скриншоты и фотоотчёты;
- пользовательские уточнения по драматургии, цветовой семантике и кнопочным сценариям.

Причина простая: пользователь сам придумал систему шоу, а код и документы местами пережили откаты, частичные переносы и исторические наслоения.

Если документ существует внутри проекта в папке
`I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs`,
то именно эта копия считается основной для работы.

Внешние дубликаты на диске, архивные копии и зеркала с другими путями считаются вспомогательными.

Папка `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files` тоже полезна, но имеет другой статус:

- это **подсистемные / standalone** справочники;
- чаще всего они описывают старый или отдельный слой `BroadcastScreen` / demo-компонентов;
- их можно использовать для архитектурного понимания, но не как главный authority по текущим кнопкам `OperatorPanel`.

Папка `I:\NEWEAKLINKEROID\DOCS FOR CODEX\ProgressDocs` тоже полезна, но имеет статус **исторических progress-snapshot отчётов**:

- она хорошо фиксирует, как система понималась и описывалась на 8 марта 2026;
- там полезно смотреть раннюю трактовку PRE-GAME, статус-бара, `NEXT ROUND`, tie-breaker и аудио-связок;
- но это не живая кнопочная матрица текущего проекта, а срез определённого этапа развития.

Папка `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS` тоже полезна, но имеет ещё более обзорный статус:

- это **энциклопедический / обзорный** слой;
- он помогает понять общую архитектуру, карту файлов, troubleshooting-паттерны и исторический масштаб проекта;
- но он часто фиксирует срез на 18 марта 2026 и местами описывает уже неактуальные слои, имена файлов, экранные наборы, порты и resource-карты;
- поэтому `GODDOCKS` нельзя использовать как главный authority по текущим кнопкам, текущему `OperatorPanel` и актуальному visual parity.

---

При конфликте использовать источники в таком порядке:

1. **Пояснения пользователя и его скриншоты**
   - сообщения пользователя в текущем проектном диалоге
   - пользовательские фотоотчёты состояний UI
   - пользовательские прямые уточнения по кнопкам, звукам, цветам и сценариям
2. **Живой код**
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.xaml`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Gameplay.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Session.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Voting.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Settings.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Broadcast.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Editor.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Shell.UI.cs`
   - `I:\NEWEAKLINKEROID\Views\OperatorPanel.xaml.cs`
   - `I:\NEWEAKLINKEROID\Views\SidePanel.xaml`
   - `I:\NEWEAKLINKEROID\Views\SidePanel.xaml.cs`
3. **Матрицы и edge cases**
   - `I:\NEWEAKLINKEROID\CODEX_X_BUTTON_SEQUENCE.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\OPERATORPANEL_CONTROL_MATRIX_RU.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\ROUND_FLOW_EDGE_CASES_RU.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\FIX-READY-ROUND-JUMP.md`
4. **Сессии обновлений 18 марта и позже**
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\UPDATED18MARCH_PHASE4.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\19MARCHUPDATES.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\CURRENT_UI_MAP_ORIGINAL_RU.md`
5. **Инвентаризация и research**
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\BUTTON_INVENTORY_XAML.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\BUTTON_REDESIGN_RESEARCH.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\BUTTON_REDESIGN_START_HERE.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\VISUAL_GUARDRAILS_21_MARCH.md`
6. **Подсистемные справочники из `files/`**
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\README.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\DOCUMENTATION.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\ARCHITECTURE.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\CHEATSHEET.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\EXAMPLES.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\QUICKSTART.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\VOTING_AND_STATS_SYSTEM.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\files\NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md`
7. **Progress-снимки проекта**
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\ProgressDocs\Project_Status_Report.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\ProgressDocs\Project_Progress_Detailed.md`
8. **Энциклопедический слой `GODDOCKS`**
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\README.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\PROJECT_ENCYCLOPEDIA.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\TECHNICAL_SPECIFICATIONS.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\COMPLETE_FILE_REFERENCE.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\TROUBLESHOOTING_GUIDE.md`
   - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\GODDOCKS\encyclopediaAAA.md`
9. **Исторические описания**
   - `I:\WEAKEST LINK SOPWARE AI TESTERING FINALE REFACTORED\docs\BUTTON_DESCRIPTIONS.md`

### Главное правило

**Нельзя трактовать основной игровой flow по debug-кнопкам.**

Если документ описывает «принудительное завершение», `FORCED END`, скрытые тестовые сценарии, быстрые прыжки между состояниями или сервисные аварийные действия, это **не авторитет** для эфирной логики `Ready -> Start -> RoundSummary -> Voting -> Elimination -> Next block`.

**Нельзя ставить энциклопедический обзор выше прямого пользовательского пояснения.**

Если обзорный документ, справочник файлов или troubleshooting-текст расходится с тем, что пользователь объяснил про систему, драматургию или цветовую семантику, сначала считать устаревшим именно документ.

---

## Базовые термины

| Термин | Смысл |
|--------|-------|
| **Эфирная кнопка** | Кнопка нормального сценария шоу, которой реально пользуется оператор |
| **Service / debug** | Сервисная, аварийная, тестовая или отладочная кнопка |
| **Round block** | Полный цикл: игровой раунд + пост-раунд + голосование + выбывание |
| **Legacy name** | Название кнопки из старой документации или старого XAML |
| **Current name** | Текущий `x:Name` в живом проекте |

---

## Канонический каркас состояний

На уровне состояния кнопки надо мыслить через:

`Idle -> IntroOpening -> IntroNarrative -> PlayerIntro -> RulesExplanation -> RoundReady -> Playing -> RoundSummary -> Voting -> Discussion -> Reveal -> Elimination -> ... -> FinalDuel`

Источники:

- `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\ROUND_FLOW_EDGE_CASES_RU.md`
- `I:\NEWEAKLINKEROID\Core\GameEngine.cs`

---

## Золотые правила трактовки кнопок

1. `Ready` это кнопка **подготовки раунда**, а не запуска таймера.
2. `▶ Запуск` это кнопка **старта таймера / перехода в Playing**.
3. `WRONG / BANK / CORRECT` это отдельный Tier0-контур, не смешивать его с режиссёрским CTA.
4. Голосование в актуальной версии живёт через **FilmVotingPanel + stepper**, а не через старые modal popup-окна.
5. Красные/аварийные/service-кнопки не должны подменять собой нормальный flow.
6. При конфликте старого документа и текущего кода сначала смотреть живой `Click`-обработчик.

### Жёсткое правило цветовой семантики

**Красный цвет в проекте зарезервирован только для двух семейств:**

1. `WRONG` и прямые последствия неверного ответа.
2. Аварийные / опасные кнопки: `ПАНИКА`, жёсткое удаление, emergency-действия.

Следствие:

- `Ready`, `Запуск`, переходы раунда, voting-flow, analytics-flow и обычные service-кнопки не должны получать красную трактовку.
- Если возникает желание сделать кнопку красной “для заметности”, это почти наверняка нарушение семантики проекта.

---

## Legacy -> Current bridge

| Legacy / старое имя | Current / текущее имя | Комментарий |
|---------------------|-----------------------|-------------|
| `BtnStartRound` | `BtnReadyRound` | Подготовка раунда |
| `BtnPlay` | `BtnStartClock` / `BtnStartClockMain` | Старт таймера |
| `BtnNextRound` | `BtnTransitionAction` или `BtnNextRoundFromAnalytics` | В старых docs перегружено; сейчас зависит от контекста |
| `BtnStartVoting` | `BtnStartVote_Click` через `BtnFilmSting` | Логическая команда осталась, visible-UI изменён |
| `BtnEndVoting` | `BtnAcceptVotes` | В текущем full/film-flow это принятие голосов |
| `BtnReveal` | `BtnFilmReveal` / `BtnRevealVotes_Click` | Вскрытие |
| `BtnHotDiscussion` | `BtnFilmDiscussion` / `BtnVerdict_Click` | Обсуждение / verdict |
| `BtnEliminate` | `BtnFilmEliminate` / `BtnEliminate_Click` | Исключить выбранного игрока |
| `BtnDebugEndRoundTimer` | debug-only | Не использовать для описания основного flow |

---

## Раздел 1. Navigation и chrome

### Левая навигация OperatorPanel

| Current name | Надпись / роль | Обработчик | Назначение |
|-------------|----------------|------------|------------|
| `BtnNavSetup` | Лобби / setup | `BtnNavSetup_Click` | Открывает экран подготовки состава |
| `BtnNavPlay` | Игра | `BtnNavPlay_Click` | Открывает play-экран |
| `BtnNavAnalytics` | Аналитика | `BtnNavAnalytics_Click` | Открывает analytics и обновляет данные |
| `BtnNavEditor` | Редактор | `BtnNavEditor_Click` | Открывает редактор вопросов |
| `BtnNavSettings` | Настройки | `BtnNavSettings_Click` | Открывает settings |

### Верхний chrome

| Current name | Роль | Обработчик | Примечание |
|-------------|------|------------|------------|
| `BtnTakeScreenshot` | Скриншот окна | `BtnTakeScreenshot_Click` | Сохраняет PNG и пытается положить в буфер |
| `BtnShowQr` | Показ QR веб-пульта | `BtnShowQr_Click` | Открывает `QrPopup` |
| оконные кнопки | Min / Max / Close | `BtnMinimize_Click`, `BtnMaximize_Click`, `BtnClose_Click` | Стандартный chrome |
| `BtnToggleLogPanel` | Показать/скрыть лог | `BtnToggleLogPanel_Click` | Управляет нижней log panel |

---

## Раздел 2. Setup / roster / session

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| `PlayerCard_Click` | карточка игрока | `PlayerCard_Click` | эфирная | Редактирует слот игрока до старта сессии |
| `BtnFillDemoRoster` | `Демо-состав` | `BtnFillDemoRoster_Click` | QA / helper | Автозаполняет тестовый состав |
| `BtnConfirmRoster` | `✓ Утвердить состав` | `BtnConfirmRoster_Click` | эфирная | Фиксирует состав после заполнения |
| `BtnStartSession` | `▶ Начать сессию` | `BtnStartSession_Click` | эфирная | Запускает игровую сессию |
| `BtnResetSession` | `⟳ Сбросить настройки` | `BtnResetSession_Click` | service | Сбрасывает UI-сессию в setup |

### Нюансы

- `BtnStartSession` требует утверждённый состав.
- После старта сессии `_sessionStarted = true`, вопросный счётчик сбрасывается в 0.
- `BtnFillDemoRoster` это допустимый QA-инструмент, но не часть эфирной драматургии.

---

## Раздел 3. Intro / pregame / show opening

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| `BtnOpening` | `Открытие шоу` | `BtnOpening_Click` | эфирная | Переводит в `IntroOpening`, шлёт логотип, запускает `main_theme_full.mp3` |
| `BtnIntro1` | `Intro 1` | `BtnIntro1_Click` | эфирная | Переводит в `IntroNarrative`, запускает `intro_track_1st.mp3` |
| `BtnIntro2` | `Intro 2` | `BtnIntro2_Click` | эфирная | Переводит в `PlayerIntro`, запускает `intro_track_2nd.mp3` |
| `BtnRules` | `Правила` | `BtnRules_Click` | эфирная | Переводит в `RulesExplanation`, запускает `intro_track_3rd.mp3`, при первом раунде может вызвать `PrepareRound()` |

### Важный нюанс

Блок `Intro / Rules` связан с аудио. Любая правка этих кнопок должна проверяться не только по состояниям, но и по музыкальным трекам.

---

## Раздел 4. Основное управление раундом

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| `BtnReadyRound` | `Ready` | `BtnReadyRound_Click` | эфирная | Подготавливает раунд |
| `BtnStartClock` | `▶ Запуск` | `BtnStartClock_Click` | эфирная | Запускает таймер и переводит в `Playing` |
| `BtnStartClockMain` | `▶ START` | `BtnStartClock_Click` | эфирная | Большой play-CTA на основном экране, дублирует старт таймера |
| `BtnTransitionAction` | `▶ СТАРТ РАУНДА` | `BtnTransitionAction_Click` | эфирная | В актуальном коде ведёт из `RoundSummary` в `Voting` / analytics flow |
| `BtnEndRound` | `Завершить блок` | `BtnEndRound_Click` | эфирная, но чувствительная | В текущем коде закрывает блок после `Elimination`; не путать с debug forced end |

### Что важно помнить

- `Ready` и `Start` это **разные** действия.
- `BtnEndRound` нельзя трактовать через старое описание «принудительно закончить Playing». Для этого исторически существовал отдельный debug-контур.
- Любые изменения вокруг `Ready` и `Elimination` нужно сверять с:
  - `I:\NEWEAKLINKEROID\Core\GameEngine.cs`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\FIX-READY-ROUND-JUMP.md`
  - аудио-связками в `OperatorPanel.Session.cs`, `OperatorPanel.Gameplay.cs`, `OperatorPanel.Voting.cs`

---

## Раздел 5. Gameplay / answering buttons

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| `BtnWrong` | `WRONG` | `BtnWrong_Click` | Tier0 gameplay | Неверный ответ, сжигает цепочку, играет `wrong.mp3` |
| `BtnBank` | `BANK` | `BtnBank_Click` | Tier0 gameplay | Сохраняет текущую ступень в банк раунда, играет `bank.mp3` |
| `BtnCorrect` | `CORRECT` | `BtnCorrect_Click` | Tier0 gameplay | Верный ответ, двигает цепочку вверх, играет `correct.mp3` |
| `BtnPass` | нет visible-кнопки | `BtnPass_Click` | logical alias | В коде завязан на `BtnWrong_Click`; отдельной кнопки в текущем XAML нет |

### Привязка по состояниям

- `WRONG / BANK / CORRECT` активны только в `Playing`.
- В `FinalDuel` работают только корректные соответствующие кнопки ответа.
- Это самый чувствительный блок по show-feel, цветам и таймингам.

---

## Раздел 6. Round summary, analytics и голосование

### Аналитика и KPI

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| Round chips | `R1 ... R7` | `BtnRoundChip_Click` | навигация / фильтр | В текущем коде просто обновляют analytics |
| `BtnExportCsv` | `Экспорт в CSV` | `BtnExportCsv_Click` | service/reporting | Экспортирует аналитику раунда |
| `BtnExportHtml` | `HTML` | `BtnExportHtml_Click` | service/reporting | Экспортирует HTML-версию отчёта |

### Voting flow: логические кнопки

| Current name / logical action | Текст | Обработчик | Тип | Смысл |
|-------------------------------|-------|------------|-----|-------|
| `BtnStartVote` (logical) | старт голосования | `BtnStartVote_Click` | эфирная | Переводит в `Voting`, запускает voting timer |
| `BtnAcceptVotes` | `✓ ПРИНЯТЬ ГОЛОСА` / `✓ ПРИНЯТО` | `BtnAcceptVotes_Click` | эфирная | Фиксирует список голосов |
| `BtnRevealVotes` (logical) | reveal | `BtnRevealVotes_Click` | эфирная | Переход в `Reveal`, играет `voting_reveal.mp3` |
| `BtnVerdict` (logical) | verdict / discussion | `BtnVerdict_Click` | эфирная | Переход в `Discussion`, играет `voting_discussion.mp3` |
| `BtnEliminate` (logical) | eliminate | `BtnEliminate_Click` | эфирная | Выбывание выбранного игрока, играет `walk_of_shame.mp3` |

### Film stepper: видимые voting-кнопки

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `BtnFilmSting` | `1. ОТБИВКА` | `BtnFilmSting_Click` | Открывает voting stage 1 |
| `BtnFilmMotor` | `2. МОТОР` | `BtnFilmMotor_Click` | Переводит в stage 2 без принятия голосов |
| `BtnFilmReveal` | `3. ТАБЛИЧКИ` | `BtnFilmReveal_Click` | Вскрытие |
| `BtnFilmDiscussion` | `4. ОБСУЖДЕНИЕ` | `BtnFilmDiscussion_Click` | Обсуждение / verdict |
| `BtnFilmEliminate` | `ИСКЛЮЧИТЬ` | `BtnFilmEliminate_Click` | Исключает выбранного игрока |
| `BtnNextRoundFromAnalytics` | `▶ ЗАВЕРШИТЬ БЛОК` | `BtnNextRoundFromAnalytics_Click` | Закрывает round block из analytics-контекста |
| `CmbEliminatePlayer` | комбобокс | — | Выбор кандидата на выбывание |

### Важные правила

- Текущий voting-flow не равен старому `Express/Full` один в один.
- Современный reference: `FilmVotingPanel` + `_filmVotingStage`.
- Ничья обрабатывается через сильное звено, см. `TryAcceptVotes()` в `OperatorPanel.Voting.cs`.

---

## Раздел 7. Screen launch и broadcast graphics

### Открытие экранов

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `BtnScreenBroadcast` | `Трансляция` | `BtnOpenBroadcast_Click` | Открывает/закрывает `BroadcastWindow` |
| `BtnScreenAudience` | `Зрители` | `BtnOpenAudience_Click` | Открывает/закрывает audience screen |
| `BtnLaunchHostScreen` | `Ведущий` | `BtnLaunchHostScreen_Click` | Открывает host screen |
| `BtnAddSidePanel` | `+ M2 [n]` | `BtnAddSidePanel_Click` | Открывает popup для нового `SidePanel` |

### Broadcast graphics

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `BtnBroadcastStyleClassic` | `Classic` | `BtnBroadcastStyleClassic_Click` | Broadcast visual style |
| `BtnBroadcastStylePremium` | `Premium` | `BtnBroadcastStylePremium_Click` | Broadcast visual style |
| `BtnBroadcastElementsTimer` | `Таймер` | `BtnBroadcastElementsTimer_Click` | Показывать только таймер |
| `BtnBroadcastElementsChain` | `Цепочка` | `BtnBroadcastElementsChain_Click` | Показывать только цепочку |
| `BtnBroadcastElementsBoth` | `Оба` | `BtnBroadcastElementsBoth_Click` | Показывать таймер и цепочку |
| `BtnBroadcastOverlayBank` | `Банк` | `BtnBroadcastOverlayBank_Click` | Тумблер оверлея банка |
| `BtnBroadcastOverlayDuel` | `Дуэль` | `BtnBroadcastOverlayDuel_Click` | Тумблер принудительного оверлея дуэли |

### Особый случай

`BtnBroadcastOverlayDuel` это **ручной override** графики и не должен использоваться как аргумент для изменения логики игры.

---

## Раздел 8. Settings / service / debug family

### Настройки и язык

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `BtnLangRu` | `RU` | `BtnLangRu_Click` | Язык интерфейса RU |
| `BtnLangEn` | `EN` | `BtnLangEn_Click` | Язык интерфейса EN |
| `BtnChromaGreen` / `BtnChromaBlue` / `BtnChromaPink` | цветовые swatch-кнопки | `BtnChromaKey_Click` | Хромакей для внешних экранов |
| `BtnResetPin` | `✏ СБРОСИТЬ` | `BtnResetPin_Click` | Сбрасывает PIN web remote на `0000` |

### Service / debug

| Current name | Текст | Обработчик | Тип | Смысл |
|-------------|-------|------------|-----|-------|
| `BtnStopAudio` | `Стоп аудио` | `BtnStopAudio_Click` | service | Останавливает весь звук |
| `BtnRestartRound` | `Перезапуск раунда` | `BtnRestartRound_Click` | service / debug-adjacent | Останавливает таймер и заново вызывает `PrepareRound()` |
| `BtnCloseSession` | `Закрыть сессию` | `BtnCloseSession_Click` | service | Закрывает/сбрасывает сессию |
| `BtnPanic` | `! ПАНИКА !` | `BtnPanic_Click` | аварийная | Останавливает таймеры, звук и шлёт panic-команду |

### Критически важное разделение

- `BtnRestartRound` и любые принудительные обрывы — это **не основная драматургия**.
- Исторические `FORCED END`, `DebugEndRoundTimer`, быстрые тесты раунда/финала и bot/autotest сценарии относятся к debug-слою.
- Их нельзя использовать для вывода “как должен вести себя эфирный пульт”.

---

## Раздел 9. Question editor

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `BtnQuestionAdd` | добавить | `BtnQuestionAdd_Click` | Очистить форму и перейти к новой записи |
| `BtnQuestionDelete` | удалить | `BtnQuestionDelete_Click` | Удалить выбранный вопрос |
| `BtnQuestionReload` | reload | `BtnQuestionReload_Click` | Перечитать базу вопросов |
| `BtnQuestionValidate` | validate | `BtnQuestionValidate_Click` | Проверить количество и структуру вопросников |
| `BtnQuestionSave` | save | `BtnQuestionSave_Click` | Сохранить форму |
| `BtnQuestionSearchClear` | очистить поиск | `BtnQuestionSearchClear_Click` | Сбрасывает search-box |
| `BtnFilterAllQuestions` | все | `BtnFilterAllQuestions_Click` | Фильтр editor rows |
| `BtnFilterRoundsQuestions` | раунды 1-7 | `BtnFilterRoundsQuestions_Click` | Фильтр editor rows |
| `BtnFilterFinalQuestions` | финал | `BtnFilterFinalQuestions_Click` | Фильтр editor rows |

---

## Раздел 10. SidePanel

### Навигация и shell

| Current name | Текст / роль | Обработчик | Смысл |
|-------------|---------------|------------|-------|
| `BtnTabOverview` | Overview | `BtnTabOverview_Click` | Вкладка обзора |
| `BtnTabLive` | Live | `BtnTabLive_Click` | Вкладка live |
| `BtnTabAnalytics` | Analytics | `BtnTabAnalytics_Click` | Вкладка аналитики |
| `BtnTabPlayers` | Players | `BtnTabPlayers_Click` | Вкладка игроков |
| `BtnTabPreGame` | PreGame | `BtnTabPreGame_Click` | Вкладка подготовки |
| `BtnTabSettings` | Settings | `BtnTabSettings_Click` | Вкладка настроек |
| `BtnTakeScreenshot` | скриншот | `BtnTakeScreenshot_Click` | Скрин SidePanel |
| `BtnClose` | закрыть | `BtnClose_Click` | Закрыть окно |

### Настройки SidePanel

| Current name | Текст | Обработчик | Смысл |
|-------------|-------|------------|-------|
| `CmbPresets` | комбобокс | — | Выбор игрового пресета |
| `BtnApplyPreset` | применить пресет | `BtnApplyPreset_Click` | Отправляет preset в основное окно |
| `BtnApplyPin` | применить PIN | `BtnApplyPin_Click` | Меняет PIN web remote |
| `BtnNetworkAccess` | сетевой доступ | `BtnNetworkAccess_Click` | Просит открыть `netsh urlacl` |

### Назначение SidePanel

`SidePanel` это вспомогательный read-only / control mirror для Monitor 2, а не замена основной операторской панели.

---

## Раздел 11. Web remote aliases

Это не XAML-кнопки, но важно для трактовки проекта.

| Команда | Куда приходит | Текущий путь |
|---------|---------------|--------------|
| `ready` | `HandleWebRemoteCommand()` | `BtnReadyRound_Click` |
| `start` | `HandleWebRemoteCommand()` | `BtnStartClock_Click` |
| `correct` | `HandleWebRemoteCommand()` | `BtnCorrect_Click` |
| `wrong` / `pass` | `HandleWebRemoteCommand()` | `BtnWrong_Click` |
| `bank` | `HandleWebRemoteCommand()` | `BtnBank_Click` |
| `endround` | `HandleWebRemoteCommand()` | В `Playing` завершает раунд к summary, вне `Playing` уходит в `BtnEndRound_Click` |
| `votestart` | `HandleWebRemoteCommand()` | `BtnStartVote_Click` |
| `voteend` | `HandleWebRemoteCommand()` | `BtnAcceptVotes_Click` |
| `reveal` | `HandleWebRemoteCommand()` | `BtnRevealVotes_Click` |
| `verdict` | `HandleWebRemoteCommand()` | `BtnVerdict_Click` |
| `eliminate` | `HandleWebRemoteCommand()` | `BtnEliminate_Click` |
| `nextround` | `HandleWebRemoteCommand()` | Пытается закрыть блок, затем fallback к `Ready` |
| `panic` | `HandleWebRemoteCommand()` | `BtnPanic_Click` |
| `stopaudio` | `HandleWebRemoteCommand()` | `BtnStopAudio_Click` |

---

## Раздел 12. Конфликтные места, где нельзя доверять одной бумаге

### 1. `BUTTON_DESCRIPTIONS.md`

Файл полезен как словарь кнопочных подписей, но ненадёжен как единственный источник flow.

Проблемный пример:

- там `Завершить` описано как принудительный конец раунда;
- в живом проекте принудительный обрыв относится к debug/service-слою;
- текущая видимая кнопка в режиссёрском блоке называется `Завершить блок` и живёт в другой логике.

### 2. `OPERATORPANEL_CONTROL_MATRIX_RU.md`

Полезен как legacy-map, но содержит старые названия:

- `BtnStartRound`
- `BtnPlay`
- `BtnNextRound`
- `BtnDebugEndRoundTimer`

Его надо читать через мост `Legacy -> Current`.

### 3. `CODEX_X_BUTTON_SEQUENCE.md`

Очень полезен по идее последовательности, но некоторые имена в нём тоже legacy. Подходит как behavioral reference, не как буквальная карта `x:Name`.

### 4. Voting docs

Старые документы часто делят голосование на `Express` / `Full` или описывают modal popup. В текущем UI ориентиром является inline `FilmVotingPanel`.

### 5. Пакет `DOCS FOR CODEX/files`

Этот пакет нельзя читать как прямую карту текущего `OperatorPanel`.

Что в нём полезно:

- `VOTING_AND_STATS_SYSTEM.md` — хороший исторический reference по аналитике, strongest/weakest, panic banker и старому voting-flow;
- `README.md`, `DOCUMENTATION.md`, `ARCHITECTURE.md`, `CHEATSHEET.md`, `EXAMPLES.md`, `QUICKSTART.md` — reference по отдельной линии `BroadcastScreen` / demo-компонента;
- `NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md` — полезен для понимания, что standalone `BroadcastScreen` как отдельная сущность исторически существовал и потом откатывался/удалялся.

Что важно:

- эти файлы помогают понять происхождение системы;
- но по текущим кнопкам, current XAML и современному режиссёрскому пульту они вторичны по сравнению с `DOCS FOR CODEX/docs` и живым кодом.

### 6. Пакет `DOCS FOR CODEX/ProgressDocs`

Этот пакет полезен как ранний отчёт о прогрессе, но опасен, если читать его как точную карту текущего `OperatorPanel`.

Что в нём полезно:

- `Project_Status_Report.md` — хороший снимок того, как на 8 марта 2026 описывались state machine, PRE-GAME, статус-бар, tie-breaker и audio-flow;
- `Project_Progress_Detailed.md` — полезен как более подробная карта ранней трактовки `NEXT ROUND`, `ELIMINATE`, `StatusBar`, debug-панели и игровых кнопок;
- оба файла помогают понять, какие идеи были уже важны на раннем этапе и какие регрессии потом могли появляться.

Что важно:

- это именно **progress snapshot на 08.03.2026**, а не текущая кнопочная спецификация;
- там встречаются старые трактовки вроде `NEXT ROUND` как важного post-elimination CTA и старого набора игровых кнопок (`PASS` как явная кнопка, старый PRE-GAME блок);
- они хорошо подходят для поиска утерянных смыслов и ранних intended behaviors, но не могут автоматически отменить более поздние docs и прямые пояснения пользователя;
- поэтому использовать `ProgressDocs` стоит как источник исторического намерения и регрессионной археологии, а не как главный authority по current UI.

### 7. Пакет `DOCS FOR CODEX/GODDOCKS`

Этот пакет полезен как большая обзорная энциклопедия, но опасен, если читать его как точную карту текущего UI.

Что в нём полезно:

- `README.md` — хорошая навигация по самому энциклопедическому слою;
- `PROJECT_ENCYCLOPEDIA.md` и `encyclopediaAAA.md` — общий обзор архитектуры, подсистем, терминов и исторического масштаба;
- `TECHNICAL_SPECIFICATIONS.md` — полезен для сетевых, оконных и инфраструктурных концепций;
- `COMPLETE_FILE_REFERENCE.md` — полезен как общий файловый атлас;
- `TROUBLESHOOTING_GUIDE.md` — содержит хорошие паттерны диагностики типовых WPF, build и network-проблем.

Что важно:

- это в первую очередь **snapshot-энциклопедия на 18 марта 2026**, а не живая карта текущего состояния;
- там встречаются уже устаревшие ориентиры: `BroadcastScreen` как основной отдельный слой, старые размеры файлов, старые пути проекта, исторические экранные наборы;
- там встречаются уже неактуальные сетевые ориентиры, например порты `8080/8081`, тогда как текущий web remote в проекте уже живёт в другой конфигурации;
- там встречаются уже неактуальные resource-карты вроде `Assets/Sounds/...`, тогда как в текущем проекте критичны реальные пути и текущая карта ассетов;
- поэтому `GODDOCKS` полезен для понимания системы сверху, но вторичен по сравнению с текущими docs, живым кодом и прямыми пояснениями пользователя.

---

## Раздел 13. Рабочие выводы для будущих правок

1. Перед правкой кнопки сначала определить: это **эфир**, **service**, **debug** или **remote alias**.
2. Если кнопка касается `Ready`, `RoundReady`, `Elimination`, `Voting`, сначала смотреть пользовательские пояснения, затем `GameEngine` и фактические аудио-вызовы.
3. Не использовать старые слова `Close round`, `Next round`, `Forced end` без уточнения, о какой именно кнопке идёт речь.
4. Для визуальных правок сначала смотреть Tier-логику из `BUTTON_REDESIGN_RESEARCH.md`, а не импровизировать цветом.
5. Для всех спорных случаев приоритет: **пояснение пользователя > живой handler > state machine > мартовские docs > обзорные энциклопедии > исторические описания**.

---

## Мини-чеклист перед изменением любой кнопки

- Это current-кнопка или legacy/debug?
- Где она в XAML?
- Какой у неё `Click`-обработчик?
- В каких `GameState` она должна быть доступна?
- Есть ли у неё связка с аудио?
- Есть ли удалённый alias в web remote?
- Есть ли старый документ, который может врать из-за другой версии UI?

---

## Что ещё может понадобиться потом

Если потребуется следующий слой детализации, можно сделать отдельные документы:

1. `BUTTON_STATE_MATRIX_CURRENT.md` — только enabled/hit-test/opacity по состояниям.
2. `BUTTON_AUDIO_BINDINGS.md` — какие кнопки запускают какой трек.
3. `BUTTON_REMOTE_MAP.md` — полное соответствие operator buttons и web remote команд.
