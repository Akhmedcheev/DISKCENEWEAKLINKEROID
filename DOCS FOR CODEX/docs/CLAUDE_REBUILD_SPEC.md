# Спецификация для воссоздания «Слабое звено» (Weakest Link) с нуля

**Назначение:** единый документ для ИИ/разработчика (в т.ч. Claude), описывающий поведение, архитектуру, протоколы и нюансы текущей кодовой базы.  
**Версия проекта в репозитории:** 2.0, production-ready.  
**Дата подготовки:** 22.03.2026.

---

## 1. Актуальная документация **этого** проекта (главный источник правды)

Имеется в виду **репозиторий Weakest Link**, а не общие мануалы по .NET или сторонним продуктам. При воссоздании логики и поведения сначала сверяйтесь с этими файлами и с кодом; они описывают именно наш комплекс.

**Карта документов (порядок чтения для погружения):**

| Приоритет | Файл | Зачем |
|-----------|------|--------|
| 0 | [`docs/ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md`](ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md) | **Пошаговое создание с нуля:** ядро, состояния, UI пульта/ведущего, сеть, аудио, чеклист |
| 1 | [`files/README.md`](../files/README.md) | Обзор продукта, возможности, структура каталогов, быстрый старт |
| 2 | [`RULES.md`](../RULES.md) | Конвенции, форматы TCP, правила экрана ведущего и финала |
| 3 | [`encyclopedia.md`](../encyclopedia.md) | Полная техэнциклопедия (корень). См. также [`docs/encyclopedia.md`](encyclopedia.md) — вариант в `docs/` с иным оглавлением; при противоречиях сверять с кодом |
| 4 | [`docs/PROGRESS_WL.md`](PROGRESS_WL.md) | Актуальный статус систем: PRE-GAME, пульт, голосование, дуэль, аудио, AI-тесты |
| 5 | [`docs/Project_Progress_Detailed.md`](Project_Progress_Detailed.md) | Подробный технический отчёт по модулям и исправлениям |
| 6 | [`docs/Project_Status_Report.md`](Project_Status_Report.md) | Краткий отчёт по архитектуре (дублирует часть PROGRESS) |
| 7 | [`docs/VOTING_AND_STATS_SYSTEM.md`](VOTING_AND_STATS_SYSTEM.md) | Голосование и статистика |
| 8 | [`docs/ANALYTICS_DOCUMENTATION.md`](ANALYTICS_DOCUMENTATION.md), [`docs/ANALYTICS_MATH_FIX.md`](ANALYTICS_MATH_FIX.md) | Аналитика раунда, формулы |
| 9 | [`docs/ELIMINATION_PREDICTION_FIX.md`](ELIMINATION_PREDICTION_FIX.md), [`docs/FINAL_ANALYTICS_SYSTEM.md`](FINAL_ANALYTICS_SYSTEM.md) | Прогноз выбывания, финальная аналитика |
| 10 | [`docs/PANIC_BANKER_METRIC.md`](PANIC_BANKER_METRIC.md) | Метрика Panic Banker |
| 11 | [`docs/NETWORK_FIX_SUMMARY.md`](NETWORK_FIX_SUMMARY.md) | Сеть и типовые фиксы |
| 12 | [`docs/GEMINI_ONBOARDING.md`](GEMINI_ONBOARDING.md) | AI-боты (Gemini / OpenAI-совместимые) |
| 13 | [`docs/ROUND_PREPARATION_DOCUMENTATION.md`](ROUND_PREPARATION_DOCUMENTATION.md) | Подготовка раундов |
| 14 | [`docs/ИНСТРУКЦИЯ_ПОЛЬЗОВАТЕЛЯ.md`](ИНСТРУКЦИЯ_ПОЛЬЗОВАТЕЛЯ.md) | Инструкция оператора (сценарий ведения) |
| 14b | [`docs/ИНСТРУКЦИЯ_СБОРКА_И_АКТУАЛЬНЫЕ_ДОКУМЕНТЫ.md`](ИНСТРУКЦИЯ_СБОРКА_И_АКТУАЛЬНЫЕ_ДОКУМЕНТЫ.md) | Сборка клона (раздел A), ссылка на **создание с нуля**, свежие чейнджлоги (раздел C) |
| 15 | [`files/ARCHITECTURE.md`](../files/ARCHITECTURE.md), [`files/DOCUMENTATION.md`](../files/DOCUMENTATION.md) | BroadcastScreen / см. указатели в README |

**Корень репозитория — сессии, UI, handoff (читать при доработке пульта и мульти-монитора):**

| Файл | Зачем |
|------|--------|
| [`UPDATED18MARCH.md`](../UPDATED18MARCH.md) | **Сначала этот:** манифест 17–18.03.2026 — распил `OperatorPanel` на partial, `HostScreenBase`, `GameDisplayBase`, Obsidian; контекст **до** Phase2–4 |
| [`HANDOFF_NEW_CHAT.md`](../HANDOFF_NEW_CHAT.md) | Передача контекста новой сессии: сборка, ключевые XAML/C# файлы пульта, палитра Obsidian, паттерны UI |
| [`BACKLOG.md`](../BACKLOG.md) | Идеи и задачи «на потом»; в начале сессии — сверка что уже сделано / что в очереди |
| [`REFACTORING_COMPLETE_MASTER_REPORT.md`](../REFACTORING_COMPLETE_MASTER_REPORT.md) | Итог рефакторинга Obsidian Design System v3: метрики XAML/C#, нулевые хардкоды, состав ресурсов |
| [`PREMIUM_DARK_REDESIGN_ROADMAP.md`](../PREMIUM_DARK_REDESIGN_ROADMAP.md) | Дорожная карта премиального dark UI, палитра, чеклист компонентов |
| [`DARK_UI_PART2_COMPONENT_SUITABILITY.md`](../DARK_UI_PART2_COMPONENT_SUITABILITY.md) | Матрица пригодности компонентов из коллекции образцов Dark UI Part II для панели оператора |
| [`UPDATED18MARCH_PHASE2.md`](../UPDATED18MARCH_PHASE2.md) | Чейнджлог: SidePanel (второй монитор), Push API, HUD, дуэль, раунды — 18.03.2026 |
| [`UPDATED18MARCH_PHASE3.md`](../UPDATED18MARCH_PHASE3.md) | Чейнджлог: полировка, shutdown/NAudio, SidePanel `ForceClose`, Audience, локализация, веб-пульт — сессия 3 |
| [`UPDATED18MARCH_PHASE4.md`](../UPDATED18MARCH_PHASE4.md) | Чейнджлог: удаление AI-ведущей, сенсорный Web Remote v3, локализация, HostScreenPremium, детальный список файлов — сессия 4 |

**Корень — анализ образцов Dark UI (Part I), меню и аппаратные референсы:**

| Файл | Зачем |
|------|--------|
| [`DARK_UI_SAMPLES_ANALYSIS.md`](../DARK_UI_SAMPLES_ANALYSIS.md) | Обзор папки `I:\SAMPLES OF DARK UI UX`: какие макеты смотрелись, общие принципы палитры и Bento для панели оператора |
| [`DARK_UI_MENU_ELEMENTS_ANALYSIS.md`](../DARK_UI_MENU_ELEMENTS_ANALYSIS.md) | Тот же источник образцов — фокус на **меню, ComboBox, навигация**, структура выпадашек и стили |
| [`HARDWARE_UI_REFERENCES_ANALYSIS.md`](../HARDWARE_UI_REFERENCES_ANALYSIS.md) | Фото реальных пультов/экранов UK 2020 и RU: God-screen оператора, макропад (цвета кнопок), хромакей, пюпитр ведущего |
| [`19MARCHUPDATES.md`](../19MARCHUPDATES.md) | **19.03.2026:** редизайн FilmVotingPanel (съёмочное голосование), фикс разметки `DataGrid`/скролла, модалка сбора голосов и др. |

`UPDATED18MARCH.md` — см. **первую строку** таблицы сессий выше (манифест 17–18.03, до Phase2). Копия `19MARCHUPDATES.md` также в [`NEDOCKS/19MARCHUPDATES.md`](../NEDOCKS/19MARCHUPDATES.md).

> Копии части чейнджлогов лежат в [`NEDOCKS/`](../NEDOCKS/) (в т.ч. `UPDATED18MARCH.md`) — удобно для зеркалирования; **канон** для новой сессии — файлы в **корне** репозитория выше.

**`GODDOCKS/` — расширенная «энциклопедия» и справочники (навигация: [`GODDOCKS/README.md`](../GODDOCKS/README.md)):**

| Файл | Зачем |
|------|--------|
| [`GODDOCKS/PROJECT_ENCYCLOPEDIA.md`](../GODDOCKS/PROJECT_ENCYCLOPEDIA.md) | Крупная энциклопедия по проекту (много разделов) |
| [`GODDOCKS/TECHNICAL_SPECIFICATIONS.md`](../GODDOCKS/TECHNICAL_SPECIFICATIONS.md) | Технические спецификации |
| [`GODDOCKS/COMPLETE_FILE_REFERENCE.md`](../GODDOCKS/COMPLETE_FILE_REFERENCE.md) | Справочник файлов проекта |
| [`GODDOCKS/TROUBLESHOOTING_GUIDE.md`](../GODDOCKS/TROUBLESHOOTING_GUIDE.md) | Разбор типовых проблем |
| [`GODDOCKS/encyclopediaAAA.md`](../GODDOCKS/encyclopediaAAA.md) | Доп. энциклопедия в коллекции GODDOCKS |

**`ProgressDocs/`** (дубли отчётов, на которые ссылается [`files/README.md`](../files/README.md)):

| Файл | Зачем |
|------|--------|
| [`ProgressDocs/Project_Status_Report.md`](../ProgressDocs/Project_Status_Report.md) | Краткий отчёт по архитектуре (дубль `docs/`) |
| [`ProgressDocs/Project_Progress_Detailed.md`](../ProgressDocs/Project_Progress_Detailed.md) | Подробный отчёт (дубль `docs/`) |

**`docs/` — быстрый старт, UI-гайдлайны, кнопки, отчёты по фиксам:**

| Файл | Зачем |
|------|--------|
| [`docs/README.md`](README.md), [`docs/QUICKSTART.md`](QUICKSTART.md), [`docs/CHEATSHEET.md`](CHEATSHEET.md), [`docs/EXAMPLES.md`](EXAMPLES.md) | Вход в документацию, быстрый старт, шпаргалка, примеры |
| [`docs/VISUAL_GUARDRAILS_21_MARCH.md`](VISUAL_GUARDRAILS_21_MARCH.md), [`docs/NEW_UI_UX_SAMPLES_21_MARCH_ANALYSIS.md`](NEW_UI_UX_SAMPLES_21_MARCH_ANALYSIS.md) | Эталоны и запреты по визуалу (см. также `BACKLOG.md`) |
| [`docs/BUTTON_REDESIGN_START_HERE.md`](BUTTON_REDESIGN_START_HERE.md), [`docs/BUTTON_REDESIGN_RESEARCH.md`](BUTTON_REDESIGN_RESEARCH.md), [`docs/BUTTON_INVENTORY_XAML.md`](BUTTON_INVENTORY_XAML.md), [`docs/UI_BUTTONS_SAMPLES_ANALYSIS.md`](UI_BUTTONS_SAMPLES_ANALYSIS.md) | Редизайн и инвентарь кнопок (дубли в `docs/Buttons PROWORK/`) |
| [`docs/CENTRAL_HUB_IMPLEMENTATION_REPORT.md`](CENTRAL_HUB_IMPLEMENTATION_REPORT.md) | Отчёт по центральному хабу |
| [`docs/COPY_VS_GIT_UI_AUTHORITY.md`](COPY_VS_GIT_UI_AUTHORITY.md) | Копия vs git — что считать эталоном UI |
| [`docs/ARCHITECTURE.md`](ARCHITECTURE.md), [`docs/DOCUMENTATION.md`](DOCUMENTATION.md) | Архитектура и техописание (параллельно `files/ARCHITECTURE.md` / `files/DOCUMENTATION.md` — сверять) |
| [`docs/LATEST_UPDATES_GEMINI.md`](LATEST_UPDATES_GEMINI.md) | Последние правки по линии Gemini |
| [`docs/FIX-READY-ROUND-JUMP.md`](FIX-READY-ROUND-JUMP.md), [`docs/FIX_FINAL_DUEL_HOST_SCREEN.md`](FIX_FINAL_DUEL_HOST_SCREEN.md) | Точечные фиксы READY/раунд и финал на Host |
| [`docs/NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md`](NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md) | Контекст по BroadcastScreen |
| [`docs/VERIFICATION_REPORT.md`](VERIFICATION_REPORT.md) | Отчёт проверки |
| [`docs/ПОЧЕМУ_РЕДАКТОР_ВОПРОСОВ_НЕ_ОТКРЫВАЕТСЯ.md`](ПОЧЕМУ_РЕДАКТОР_ВОПРОСОВ_НЕ_ОТКРЫВАЕТСЯ.md), [`docs/Документ-контекст-выпадающий-список.md`](Документ-контекст-выпадающий-список.md) | Редактор вопросов и контекст UI |
| [`docs/ui_bugs_and_issues.md`](ui_bugs_and_issues.md) | Известные UI-баги и заметки |
| [`docs/RULES.md`](RULES.md) | Копия конвенций в `docs/` (эталон — [`RULES.md`](../RULES.md) в корне, при расхождении — корень + код) |
| [`CursorAI_Prompt.md`](../CursorAI_Prompt.md) | Промпт/контекст для работы с проектом в Cursor |

**Корень — хронология сессий, changelog, дампы, правила для ИИ:**

| Файл | Зачем |
|------|--------|
| [`CHANGELOG_2026-03-15_to_2026-03-18.md`](../CHANGELOG_2026-03-15_to_2026-03-18.md) | Сводный changelog коммитов и изменений 15–18 марта 2026 |
| [`ALL_REQUESTS_3DAYS.md`](../ALL_REQUESTS_3DAYS.md) | Хронология запросов/чатов 15–18 марта, контекст работ и инцидентов с ИИ |
| [`ANTIGRAVITY_STATE_DUMP.md`](../ANTIGRAVITY_STATE_DUMP.md) | Дамп контекста Antigravity 18.03 (SidePanel, вкладка Live, Direct Push и др.) |
| [`Rules Part 2.md`](../Rules%20Part%202.md) | Правила для AI-ассистента (GODDOCKS Edition): Master-Slave, .NET 10/WPF, философия эфира |
| [`Rules Part 3.md`](../Rules%20Part%203.md) | Роль ИИ, антипаттерны (continuous audio bed, TCP, стабильность эфира) |
| [`cursor_evidence.md`](../cursor_evidence.md) | Зафиксированный контекст для Cursor: Premium vs «плоский» UI, регрессии (визуальные ориентиры) |

**`files/` — зеркала части документации** (пути от корня репо; при расхождении с `docs/` сверять дату и **код**):

| Файл | Зачем |
|------|--------|
| [`files/QUICKSTART.md`](../files/QUICKSTART.md), [`files/CHEATSHEET.md`](../files/CHEATSHEET.md), [`files/EXAMPLES.md`](../files/EXAMPLES.md) | Копии быстрых материалов |
| [`files/ARCHITECTURE.md`](../files/ARCHITECTURE.md), [`files/DOCUMENTATION.md`](../files/DOCUMENTATION.md) | Broadcast / техописание (см. также `docs/`) |
| [`files/VOTING_AND_STATS_SYSTEM.md`](../files/VOTING_AND_STATS_SYSTEM.md), [`files/NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md`](../files/NOTEBOOKLM_BROADCASTSCREEN_SITUATION.md) | Голосование/статы и контекст Broadcast |

**`olddocs/`** — архив старых копий (`PROGRESS_WL`, `RULES`, аналитика и т.д.); **не эталон**, только для истории.

**`docs/Buttons PROWORK/`** — рабочие копии: [`BUTTON_REDESIGN_START_HERE.md`](Buttons%20PROWORK/BUTTON_REDESIGN_START_HERE.md), [`BUTTON_REDESIGN_RESEARCH.md`](Buttons%20PROWORK/BUTTON_REDESIGN_RESEARCH.md), [`BUTTON_INVENTORY_XAML.md`](Buttons%20PROWORK/BUTTON_INVENTORY_XAML.md), [`UI_BUTTONS_SAMPLES_ANALYSIS.md`](Buttons%20PROWORK/UI_BUTTONS_SAMPLES_ANALYSIS.md) (дубли основной папки `docs/`).

**Журналы и расследования в `docs/`** (не спецификация, но контекст сессий): [`start_session_investigation.md`](start_session_investigation.md), [`user_prompts_log.md`](user_prompts_log.md), [`chat_log_obsidian_session.md`](chat_log_obsidian_session.md).

**`macropad/`** (не `.md`): [`macropad/weakest-link-macropad.yaml`](../macropad/weakest-link-macropad.yaml), [`macropad/example-mapping.yaml`](../macropad/example-mapping.yaml) — раскладка HID/макропада.

**[`NEDOCKS/`](../NEDOCKS/)** — зеркало: `HANDOFF_NEW_CHAT`, `BACKLOG`, `UPDATED18MARCH(.md)`, `UPDATED18MARCH_PHASE2–4`, `19MARCHUPDATES` (канон — файлы в **корне**).

> **Согласование с кодом:** в `UPDATED18MARCH_PHASE4` зафиксировано удаление AI-ведущей (Gemini+TTS); **GeminiTestPlayer** для тестов может оставаться — сверяйте с текущим репозиторием, если документ и код разошлись.

Спецификация ниже (`CLAUDE_REBUILD_SPEC.md`) — **сводка** для переноса в другую среду; при расхождении с документами из таблицы и с **исходным кодом** приоритет у кода и у перечисленных project-docs.

**Стек в репозитории (факт из проекта):** `net10.0-windows`, WPF (`WeakestLink.csproj`).

---

## 2. Суть продукта

Программно-аппаратный комплекс для телеигры «Слабое звено»:

- **Пульт оператора** — главное окно, единственный «мастер» игры: логика, таймеры, голосование, TCP-вещание, аудио.
- **Экраны ведущего** — отдельные окна (Classic / Modern / Premium и др.): вопрос, цепочка, банк, суфлёр, финал. В одном процессе с пультом получают **прямые вызовы** методов; в отдельном процессе — **TCP-клиент** на порт сервера.
- **Дополнительные экраны** (Broadcast, Audience и т.д.) — свой подмножество TCP-команд (см. раздел 7).
- **HTTP Web Remote** — пульт с планшета (`WebRemoteController`, `HttpListener`).

Игровое ядро **не зависит от UI и сети** — класс `GameEngine` в `Core/`.

---

## 3. Структура решения и зависимости

### 3.1. Ключевые каталоги

| Путь | Роль |
|------|------|
| `Core/GameEngine.cs` | Банк, цепочка, раунды, статистика, state machine, финальная дуэль |
| `Core/GameState.cs` | Перечисление состояний |
| `Core/Models/QuestionData.cs` | Модель вопроса + JSON-имена полей |
| `Core/Services/QuestionProvider.cs` | Загрузка `questions.json`, случайная выдача без повтора в сессии |
| `Core/Analytics/StatsAnalyzer.cs` | Сильное/слабое звено, ничья голосов, прогноз, Panic Banker |
| `Network/GameServer.cs` | TCP-сервер, broadcast строк UTF-8 + `\n` |
| `Network/GameClient.cs` | TCP-клиент, переподключение, `ReadLineAsync` |
| `Network/WebRemoteController.cs` | HTTP API для удалённых кнопок |
| `Network/Gemini*.cs`, `AiBotTester.cs` | AI-автотесты (опционально) |
| `Audio/AudioManager.cs` | NAudio: beds, one-shot, кроссфейд |
| `Views/OperatorPanel.*` | Основной UI оператора (~тысячи строк) |
| `Views/HostScreen*.xaml.cs` | Экраны ведущего |
| `Assets/Audio/` | MP3 |
| Корень / output | `questions.json`, `final_questions.json`, `questions_en.json`, `app_settings.json` (копируются при сборке по csproj) |

### 3.2. NuGet (из `WeakestLink.csproj`)

- **NAudio** 2.2.1 — воспроизведение MP3 и микширование.
- **QRCoder** 1.7.0 — QR (если используется в UI).
- **hidlibrary** 3.3.40 — USB HID (макропады и т.п., при наличии сценариев).

Точка входа: `App.xaml` → `StartupUri="Views/OperatorPanel.xaml"`. Глобальные стили: `Views/Styles/ObsidianStyles.xaml`, `UIConstants.xaml`. Необработанные исключения логируются в `error_log.txt` / `crash_report.txt` (`App.xaml.cs`).

---

## 4. Конечный автомат (`GameState`)

Полный список состояний (`Core/GameState.cs`):

1. `Idle`  
2. `IntroOpening`  
3. `IntroNarrative`  
4. `PlayerIntro`  
5. `RulesExplanation`  
6. `RoundReady`  
7. `Playing`  
8. `RoundSummary`  
9. `Voting`  
10. `Discussion`  
11. `Reveal`  
12. `Elimination`  
13. `FinalDuel`  

Переходы валидируются в `GameEngine.TransitionTo`: при недопустимом переходе — `InvalidOperationException`. Это **обязательно** воспроизвести при портировании.

**Важные переходы (упрощённо):**

- Из `Idle` можно в `IntroOpening`, `RulesExplanation`, `RoundReady`, `FinalDuel` (и др. по коду).
- `RoundReady` → только `Playing` или `Idle`.
- `Playing` → `RoundSummary`, `Voting`, `Idle`.
- `Elimination` → `RoundReady`, `FinalDuel`, `Idle`.
- `FinalDuel` → только `Idle`.

---

## 5. Экономика и правила раунда (`GameEngine`)

### 5.1. Денежная цепочка

Массив `BankChain`: **1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000** (8 ступеней).

- `CurrentChainIndex` — сколько **подряд верных** ответов уже дано; значение используется как индекс **следующей** ступени после очередного верного ответа (логика в `CorrectAnswer`).
- При достижении вершины цепочки (после 8-го верного подряд) сумма **автоматически** кладётся в банк раунда, цепочка сбрасывается, вызывается `MaxBankReached` при достижении лимита **50 000 ₽** за раунд (`MaxRoundBank`).

### 5.2. Действия в состоянии `Playing`

| Метод | Эффект |
|-------|--------|
| `CorrectAnswer()` | +1 верный в статистику; движение по цепочке; при полной цепи — банк как выше; смена игрока |
| `WrongAnswer()` | Сумма на цепи (последняя достигнутая ступень) учитывается как «сгоревшая» (`RoundBurned`, `BurnedByWrongAnswers`, `ExactDroppedMoney`); цепочка 0; следующий игрок |
| `Pass()` | **Не используется приложением** (остаток API/тестов). Отдельный учёт пасов **упразднён**; в аналитике см. `StatsAnalyzer` — `Passes` из сырых `PlayerStats` сливаются в `IncorrectAnswers`, столбец пасов в `PlayerRoundStats` всегда 0. |
| `Bank()` | Кладёт в банк раунда значение текущей достигнутой ступени (`BankChain[CurrentChainIndex-1]`), если индекс > 0 |

**Пульт и эфир:** отдельной кнопки «Пас» нет. **НЕВЕРНО** (`BtnWrong_Click` → `WrongAnswer()`). **`WRONG` и `PASS`** с веб-пульта в игре — тот же обработчик. Отдельной метрики «пасы» в продукте нет.

Все действия, кроме служебных, требуют `CurrentState == Playing`.

### 5.3. Удвоение банка (предфинал)

`ApplyRoundBankToTotal()`: если `ActivePlayers.Count == 2`, сумма, переносимая из раунда в `TotalBank`, **умножается на 2** (предфинальный раунд с двумя игроками).

### 5.4. Длительность раундов (секунды)

`GetRoundDuration()` / `GetNewRoundDuration()`:

| Раунд | Секунды |
|-------|---------|
| 1 | 150 |
| 2 | 140 |
| 3 | 130 |
| 4 | 120 |
| 5 | 110 |
| 6 | 100 |
| Иначе, если ровно **2** активных игрока | **90** (предфинал) |
| Прочие случаи (fallback) | 150 |

### 5.5. Кто начинает раунд

`GetStartingPlayerForRound(round)`:

- Раунд **1**: первый по **алфавиту** из `ActivePlayers`.
- Раунд ≥ 2: сортировка по статистике **предыдущего** раунда — по убыванию `CorrectAnswers`, затем `BankedMoney`; первый **оставшийся** в игре из этого списка.
- Если данных мало — fallback: суммарная статистика по всем раундам (correct, then banked), иначе снова алфавит.

### 5.6. Статистика

`PlayerStatistics`: `Dictionary<имя, Dictionary<номер_раунда, PlayerStats>>`.

`PlayerStats`: верные/неверные/пасы, `BankedMoney`, `BankPressCount`, `BurnedByWrongAnswers`, `ExactDroppedMoney`.

---

## 6. Финальная дуэль (Head-to-Head)

Реализовано в `GameEngine` (регион «ФИНАЛЬНАЯ ДУЭЛЬ»).

- Старт при **ровно двух** активных игроках: `StartFinalDuel(player1StartsFirst)`.
- По **5 пар** вопросов фиксируются списки `Player1FinalScores` / `Player2FinalScores` как `bool?` (null = ещё не отвечено).
- Очерёдность: строгое чередование (`IsPlayer1Turn`); после ответа второго игрока в паре увеличивается `CurrentFinalQuestionIndex`.
- **Досрочная победа:** если `score1 > score2 + remaining2` или симметрично — победа без доигрыша оставшихся слотов.
- **Ничья 5:5** после заполнения всех пяти пар → `IsSuddenDeath = true`, в списки добавляются **дополнительные** null-ячейки; в Sudden Death после каждой завершённой пары при равенстве снова добавляются ячейки, при разном счёте — `EndFinal`.
- Вопросы: `LoadFinalQuestions` из `final_questions.json`, перемешивание `Random`, резервные вопросы в коде если файл пуст.
- `GetNextFinalQuestion()` — циклический доступ по модулю к списку.

Событие: `FinalDuelEnded` с именем победителя.

---

## 7. Сеть: TCP

### 7.1. Транспорт

- Сервер: `GameServer`, по умолчанию порт **8888**; если занят — перебор **8889–8892**.
- Сообщение: одна строка UTF-8, **оканчивается `\n`**.
- Поля внутри строки: разделитель **`|`** (pipe). Первое поле — тип команды.

### 7.2. Команды, которые **шлёт пульт** (примеры из `OperatorPanel`)

Не исчерпывающий список — при полном портировании сверяйте по поиску `Broadcast(` в `Views/OperatorPanel.xaml.cs`:

| Команда | Назначение |
|---------|------------|
| `STATE\|{GameState}` и `SET_STATE\|{GameState}` | Синхронизация состояния на клиентах |
| `UPDATE_BANK\|{chainIndex}\|{roundBank}` | Цепочка и банк раунда |
| `UPDATE_TIMER\|{seconds}` | Оставшееся время основного таймера (секунды) |
| `CURRENT_PLAYER\|{name}` | Подсветка текущего отвечающего |
| `QUESTION\|{text}\|{answer}\|{number}` | Вопрос; ответ для суфлёра/проверки; номер вопроса |
| `CLEAR_QUESTION` | Очистить вопрос/таймер на экране ведущего |
| `HOST_MESSAGE\|{text}` | Суфлёр ведущего; спец: `HOST_MESSAGE\|CLEAR` — скрыть |
| `ELIMINATE\|{name}` | Экран «выбывание» |
| `CLEAR_ELIMINATION` | Убрать оверлей выбывания |
| `DUEL_UPDATE\|{p1}\|{p2}\|{s1}\|{s2}` | Финал: имена двух игроков и строки счёта через запятую (`1` / `0` / `-1` пусто) |
| `DUEL_STATUS\|...` | Аналогичная ветка на клиенте (часто рядом с `DUEL_UPDATE`) |
| `WINNER\|{name}\|{totalBank}` | Победитель + банк |
| `VOTING_TIMER\|{timeStr}` | Таймер голосования (строка вида `0:45`) |
| `VOTE\|{voter}\|{target}` | Раскрытие голосов (для лог/эфира) |
| `ANSWER_RESULT\|CORRECT` / `WRONG` | Результат ответа для визуализации |
| `CHROMAKEY\|{hex}` | Цвет фона для ключа |
| `PANIC\|EMERGENCY_STOP` | Аварийная остановка |
| `RESET_GAME` | Сброс отображения |

**Формат `DUEL_UPDATE`:** минимум 5 полей после split по `|`: имена двух финалистов и две строки списков ответов через запятую. Разбор на стороне `HostScreen`: см. `UpdateDuelDisplay` / `SetDuelDisplay`.

### 7.3. Нюанс: разные клиенты — разный набор команд

- `HostScreen` / `HostScreenModern` в **отдельном процессе** разбирают ограниченный `switch` (STATE, QUESTION, UPDATE_BANK, HOST_MESSAGE, …). **Проверьте**, что для удалённого экрана обрабатываются те же команды, что реально шлёт пульт (например, таймер: пульт шлёт `UPDATE_TIMER`, тогда как часть экранов ожидает префикс `TIMER` — при полном восстановлении удалённого зала лучше **унифицировать** протокол).
- В **одном процессе** пульт вызывает `UpdateTimer`, `SetDuelDisplay` и т.д. напрямую — TCP для локальных окон не обязателен.

### 7.4. Правило про финал (из `RULES.md`)

Данные финальной дуэли на экране ведущего **не должны затираться** только приходом `STATE`/`SET_STATE`: источник истины — `DUEL_UPDATE` (и прямой вызов `SetDuelDisplay` с пульта в том же процессе).

---

## 8. HTTP Web Remote

`WebRemoteController`: `HttpListener`, префиксы `http://localhost:{port}/`, `127.0.0.1`, при необходимости LAN IP; попытка `http://+:{port}/` (может требовать прав администратора в Windows). Лог в `web_remote_status.txt`. Назначение: удалённые команды тем же коллбэком, что и аппаратные/виртуальные кнопки (см. конструктор в коде).

URL reservation для Windows: при сбоях привязки смотрите [configure HttpListener](https://learn.microsoft.com/en-us/dotnet/api/system.net.httplistener) и `netsh http add urlacl`.

---

## 9. Данные: JSON вопросов

### 9.1. `QuestionData` (`Core/Models/QuestionData.cs`)

Свойства с атрибутами `JsonPropertyName`:

- `Id` (int)  
- `Text`, `Answer`, `AcceptableAnswers` (строки)  
- `Round` (nullable int) — опционально привязка к раунду 1–8  

### 9.2. `QuestionProvider`

- `LoadQuestions(path)` — `System.Text.Json` с `PropertyNameCaseInsensitive = true`.
- `GetRandomQuestion()` — случайный вопрос среди ещё не использованных `Id` в сессии.
- `ResetSession()` — сброс пула.
- `ValidateDatabase()` — предупреждения: минимум вопросов по раундам, финал (раунд 8) и т.д. (см. код).

### 9.3. Файлы

- `questions.json` — основной пул (в т.ч. дубликаты языков: `questions_en.json`).
- `final_questions.json` — финальная дуэль (`LoadFinalQuestions` в движке).

---

## 10. Аналитика (`StatsAnalyzer`)

Привязана к экземпляру `GameEngine`.

### 10.1. Сильное звено

`DetermineStrongestLink`: сортировка по  
`(CorrectAnswers - TotalMistakes) * 10000 + BankedMoney`, затем по `CorrectAnswers`, затем `BankedMoney`.  
`TotalMistakes` в агрегированной строке включает пасы (в `GetPlayerRoundStats` пасы сливаются с неверными для части метрик).

### 10.2. Слабое звено

Среди кандидатов **исключается** имя сильного звена (если игроков > 1). Учитывается порог **70%** от `maxPossibleBank` для `ExactDroppedMoney`, затем объём сброшенных денег, ошибки, меньший банк и т.д. (см. `DetermineWeakestLink`).

### 10.3. Panic Banker

Игроки с `BankPressCount > 0`, минимальный **средний** размер банка (`BankedMoney / BankPressCount`), tie-break по большему числу нажатий банка.

### 10.4. Ничья голосов

- `IsTieDetected(Dictionary voter → target)` — true, если **несколько** целей имеют максимум голосов.
- `GetTiedPlayerNames` — список имён с максимальным счётом.

### 10.5. Прогноз выбывания

Если «слабое звено» по формуле имеет идеальный раунд (верные > 0, ошибок 0), прогноз корректируется (иммунитет, альтернативный кандидат) — см. `PredictElimination`.

### 10.6. Банк в итогах раунда

`AnalyzeRound(..., savedRoundBank)` — если раундовый банк уже обнулён в движке, для отчёта передаётся **сохранённое** значение `savedRoundBank >= 0`.

---

## 11. Аудио (`AudioManager`)

Движок: **NAudio**. Ключевые сценарии: `Play`, `Stop`, `StopAll`, фоновый bed, кроссфейд в `general_bed`, one-shot с переходом на bed, позиция для синхронизации. Карта имён файлов приведена в `docs/Project_Progress_Detailed.md` / `PROGRESS_WL.md` (main_theme, intro_track_*, Round_bed_*, голосование, финал, sudden death и т.д.).

При портировании сохраните **порядок приоритетов**: перед новым крупным треком часто вызывается `Stop()` (см. отчёты об исправлении лишних `Play` после голосования).

---

## 12. Пульт оператора — поведенческие блоки

### 12.1. PRE-GAME

Последовательность: OPENING → INTRO 1 → INTRO 2 → RULES → READY. Каждая кнопка: свой трек, `TransitionTo`, `HOST_MESSAGE` на ведущего. На RULES вызывается подготовка раунда (`PrepareNewRound`: таймер 150 сек, стартовый игрок и т.д. — как в коде пульта).

### 12.2. Игровой блок

- **START O'CLOCK** — только из `RoundReady`, запуск таймера и игры.
- **ВЕРНО / НЕВЕРНО / ПАС / БАНК** — вызовы методов движка + broadcast + аудио.
- **VOTE START** — 45 сек, синхронизация с музыкой.
- **REVEAL / VERDICT / ELIMINATE** — цепочка голосования; tie-breaker с участием сильного звена (сообщения `HOST_MESSAGE` на ничью — см. grep по `Ничья` в `OperatorPanel`).
- **NEXT ROUND** — после исключения; логика блокировки до следующего READY (см. PROGRESS_WL).
- **CLOSE SESSION** — сброс к вводу участников.

### 12.3. StatusBar «Штурман»

Три сегмента: `LastActionText`, `StatusDescription`, `InstructionText`; цвета по фазам (игра / голосование / выбывание / ожидание).

### 12.4. AI-тестирование (опционально)

Классы `GeminiTestPlayer`, `GeminiBotClient`, `AiBotTester`: JSON-ответы с действиями `answer` / `bank` / `pass`, сравнение с `Answer` и `AcceptableAnswers`, логирование. Модели по умолчанию и API описаны в `docs/Project_Progress_Detailed.md` и `docs/GEMINI_ONBOARDING.md`. **Ключи API** хранить только в конфигурации/секретах, не коммитить.

---

## 13. UI-поток (WPF)

Любое обновление элементов из сетевых колбэков и фоновых потоков — через `Dispatcher.Invoke` / `BeginInvoke` на экранах ведущего и broadcast (см. существующий код). Нарушение приведёт к исключениям перекрёстного потока.

---

## 14. Минимальный чеклист для «воссоздать с нуля»

1. Проект **WPF**, `net10.0-windows`, как в `WeakestLink.csproj`.  
2. Реализовать `GameEngine` с **той же** семантикой цепочки, банка, раундов, дуэли и переходов.  
3. Реализовать `StatsAnalyzer` и согласованность с `PlayerStats`.  
4. TCP-сервер + клиент с **одной строкой на сообщение** и разделителем `|`.  
5. Загрузка JSON вопросов через `System.Text.Json`.  
6. NAudio: эквивалентная карта треков и кроссфейдов.  
7. Operator UI: полный игровой цикл + голосование + финал.  
8. Host UI: разбор команд, правило **не затирать** финал из STATE.  
9. Прогнать интеграционные сценарии: полный банк 50 000, ничья голосов, Sudden Death, удвоение при двух игроках.

---

## 15. Примечание

Этот файл (`CLAUDE_REBUILD_SPEC.md`) **не заменяет** документы из **раздела 1** и не заменяет исходный код (точные строки протокола, порядок вызовов). Он задаёт связную карту для переноса; первоисточник по проекту — перечень в разделе 1 + репозиторий.
