# Полный отчёт по реализованному состоянию проекта Weakest Link

Дата составления: 25 марта 2026
Проект: `I:\NEWEAKLINKEROID`
Ветка: `claude-rebuild`

## 1. Что это за документ

Это сводный Markdown-отчёт о том, что было сделано AI-слоем в этом проекте от начала rebuild до текущего состояния дерева.

Под "сделано мной" в этом отчёте я считаю:
- базовый rebuild, зафиксированный коммитом `95ed7b3` от 23 марта 2026;
- продолжение работ, зафиксированное коммитами `bcc49cf`, `20c05ad`, `c8acd98` от 23 марта 2026;
- текущий рабочий слой поверх `HEAD`, который уже лежит в исходниках на 25 марта 2026, но ещё не оформлен отдельным коммитом.

Важно:
- отчёт основан на реальном состоянии исходников, `git log`, структуре проекта и текущих файлах;
- generated-артефакты в `Tests/bin` и `Tests/obj` я не считаю отдельной реализованной функциональностью, это следствие сборки и тестов;
- если понадобится, из этого документа можно сделать второй, более короткий, только по текущему незакоммиченному слою.

Честные оговорки по текущему состоянию:
- в отчёте описано именно то, что уже заведено в коде и UI, но часть вещей находится на разной степени завершённости;
- каркас локализации расширен: в UI есть переключатели `RU/EN`, а в `QuestionProvider` есть language state и `SetLanguage`, но это ещё не доведено до полноценного end-to-end сценария;
- схема БД уже готова под `RU/EN` question packs, однако текущая миграция из JSON в рабочем дереве фактически заведена только для `questions.json` и `final_questions.json`, то есть прежде всего под RU-набор;
- текущий рабочий слой на 25 марта 2026 включает и незакоммиченные исходники, и незакоммиченные ассеты/документы.

## 2. Хронология работ

### Этап 1. Базовый rebuild проекта

Дата: 23 марта 2026
Коммит: `95ed7b3`
Сообщение: `Codex rebuild: полное текущее состояние проекта`

На этом этапе был фактически заново собран рабочий каркас приложения:
- создан WPF-проект на `.NET 10` (`net10.0-windows`);
- подключены зависимости `Microsoft.Data.Sqlite`, `NAudio`, `QRCoder`;
- поднята точка входа приложения и обработка необработанных ошибок;
- восстановлено игровое ядро с состояниями, банком, статистикой и финальной дуэлью;
- восстановлены сетевые слои TCP и HTTP;
- собраны основные окна: операторский пульт, экран ведущего, студийный экран, окно Monitor 2;
- добавлены вопросы и финальные вопросы в JSON;
- добавлена тестовая база;
- добавлен большой пакет документации и скриншотов.

Итог этапа:
- проект снова стал собираться и запускаться;
- появилась рабочая архитектурная база, на которую уже можно было наслаивать новые функции.

### Этап 2. Настройки, сервисный блок, горячие клавиши, расширение Web Remote

Дата: 23 марта 2026
Коммит: `bcc49cf`
Сообщение: `feat: Settings page, Service panel, hotkeys, Web Remote full commands`

На этом этапе были добавлены:
- полноценный `SettingsContext` в операторском пульте;
- сервисные команды: остановка аудио, перезапуск раунда, закрытие сессии, аварийная остановка;
- горячие клавиши для основных игровых действий;
- расширенный набор команд веб-пульта;
- обработчики `CHROMAKEY`, `PANIC`, `RESET_GAME` на экране ведущего;
- управление громкостью музыки и эффектов;
- аудио на выбывание игрока;
- переход к следующему раунду после блока аналитики/выбывания.

### Этап 3. Досборка звуковой драматургии

Дата: 23 марта 2026
Коммит: `20c05ad`
Сообщение: `feat: audio cues for voting, final duel, victory, full bank`

На этом этапе были добавлены:
- звуковые сигналы для старта голосования;
- звук для вскрытия голосов;
- стартовый звук финальной дуэли;
- музыка победы;
- звук достижения полного банка;
- карта аудио-файлов `Assets/Audio/AUDIO_MAP.md`.

### Этап 4. Handoff-документация

Дата: 23 марта 2026
Коммит: `c8acd98`
Сообщение: `docs: handoff document for Codex — Claude session summary`

На этом этапе был оформлен handoff-документ, фиксирующий:
- что уже изменено;
- что ещё оставалось доделать;
- какие файлы были затронуты;
- как собирать проект.

### Этап 5. Текущий рабочий слой поверх HEAD

Дата состояния: 25 марта 2026
Статус: в рабочем дереве, частично без отдельного коммита

Это самый крупный текущий слой доработок. В нём:
- переведён проект на SQLite-центричное хранение вопросов и пресетов;
- добавлены встроенные игровые пресеты и логика их применения;
- серьёзно расширен `QuestionProvider`;
- сильно расширен `WebRemoteController`, включая режим голосования игроков;
- добавлен полноценный `BroadcastWindow` и система графики трансляции;
- добавлены зеркала экранов внутри `Monitor 2`;
- добавлены новые partial-модули `OperatorPanel` для пресетов, broadcast и overlay-переходов;
- развит операторский экран голосования;
- развит экран аудитории;
- развит экран ведущего;
- добавлены новые тесты;
- добавлены новые ассеты, handoff-документы и технические заметки.

## 3. Общий итог по состоянию проекта

На 25 марта 2026 проект представляет собой рабочий телевизионный десктопный комплекс для проведения игры Weakest Link, в котором уже реализованы:
- ядро игры и переходы по состояниям;
- операторский пульт с несколькими контекстами работы;
- подготовка состава игроков;
- запуск и ведение раундов;
- управление цепочкой банка;
- подсчёт банка раунда и общего банка;
- аналитика сильного и слабого звена;
- служебный и эфирный сценарий голосования;
- выбывание и переходы между раундами;
- префинальный переход;
- финальная дуэль;
- экран ведущего;
- экран аудитории/студийной статистики;
- экран трансляции;
- окно Monitor 2 с зеркалами экранов;
- web remote для режиссёрского touch panel;
- web remote для регистрации и голосования игроков;
- аудиосистема с bed-треками, SFX, one-shot и fade/crossfade;
- редактирование вопросов;
- SQLite-хранение вопросов и игровых пресетов;
- тестовое покрытие ключевых доменных и инфраструктурных блоков.

## 4. Архитектура проекта

### Сборка и базовая конфигурация

Файлы:
- `WeakestLink.csproj`
- `App.xaml`
- `App.xaml.cs`
- `AssemblyInfo.cs`

Что реализовано:
- WPF WinExe-приложение на `.NET 10`;
- исключение тестовых файлов из основной сборки;
- копирование `questions.json` и `final_questions.json` рядом с приложением;
- подключение и копирование иконки приложения `Assets/Images/New_Weakest_Link.ico`;
- инициализация SQLite-базы при старте приложения;
- очистка пулов SQLite при выходе;
- логирование необработанных исключений в `error_log.txt`.

Подключённые пакеты:
- `Microsoft.Data.Sqlite`
- `NAudio`
- `QRCoder`

## 5. Реализованные модули ядра

### `Core/GameState.cs`

Реализован конечный набор состояний игры:
- `Idle`
- `IntroOpening`
- `IntroNarrative`
- `PlayerIntro`
- `RulesExplanation`
- `RoundReady`
- `Playing`
- `RoundSummary`
- `Voting`
- `Discussion`
- `Reveal`
- `Elimination`
- `FinalDuel`

### `Core/GameEngine.cs`

Это главный доменный модуль проекта.

Что реализовано:
- хранение активных игроков;
- хранение денежной цепочки;
- хранение статистики игроков по раундам;
- хранение результатов финальной дуэли;
- управление текущим игроком;
- управление номером раунда;
- управление банком раунда, общим банком и сгоревшей суммой;
- переходы между состояниями;
- расчёт стартового игрока нового раунда;
- применение игрового пресета;
- инициализация новой сессии;
- подготовка debug-сессии для позднего старта;
- обработка верного ответа;
- обработка неверного ответа;
- обработка паса;
- обработка кнопки `BANK`;
- автоматическое закрытие полной цепочки и выдача максимума;
- перенос раундового банка в общий банк;
- удвоение/множитель при двух игроках через `FinalMultiplier`;
- завершение раунда с записью длительности;
- исключение игрока;
- запуск финальной дуэли с выбором первого отвечающего;
- приём ответов в финальной дуэли;
- определение победителя дуэли;
- sudden death;
- досрочное завершение дуэли, когда отставание уже неотыгрываемо.

События:
- `StateChanged`
- `BankChanged`
- `MaxBankReached`
- `FinalDuelEnded`

### `Core/PlayerStats.cs`

Реализована модель статистики игрока:
- количество верных ответов;
- количество неверных ответов;
- количество pass;
- сумма забанкованного;
- число нажатий `BANK`;
- сумма потерь;
- точные dropped-значения;
- процент успешности;
- средний размер банка за нажатие.

### `Core/Analytics/StatsAnalyzer.cs`

Реализована аналитическая система раунда:
- расчёт сильного звена;
- расчёт слабого звена;
- расчёт прогноза на выбывание;
- расчёт причины прогноза;
- расчёт `panic banker`;
- средний банк;
- эффективность раунда;
- детект ничьей по голосам;
- получение списка игроков, разделивших максимум голосов.

### Вспомогательные core-модули

`Core/OperatorRoundFlowRules.cs`
- ограничивает, когда можно подготовить новый раунд;
- ограничивает, когда можно закрыть пост-раундовый блок;
- ограничивает, когда можно продолжить после `RoundSummary`.

`Core/BankChainProgress.cs`
- вычисляет следующую target-сумму;
- вычисляет последнюю достигнутую сумму;
- вычисляет индекс активного шага для визуальной цепочки.

`Core/Constants.cs`
- хранит имена файлов базы и банков вопросов;
- хранит fallback-цепочку банка.

## 6. Данные, база и пресеты

### `Core/Services/DatabaseService.cs`

Реализована инфраструктура SQLite:
- автоинициализация базы `weakestlink.db`;
- создание схемы таблиц;
- `QuestionPacks`;
- `Questions`;
- `GamePresets`;
- индексы;
- включение `foreign_keys`, `WAL`, `NORMAL synchronous`;
- синхронизация встроенных паков вопросов;
- синхронизация встроенных игровых пресетов;
- фиксация раунда финальных вопросов.

### `Core/Models/GamePreset.cs`

Реализована модель игрового пресета:
- имя;
- канал;
- raw-цепочка банка;
- число раундов;
- число игроков;
- длительность раунда;
- множитель финала;
- максимальный приз;
- признак default;
- признак built-in;
- готовый summary для UI.

### `Core/Services/GamePresetService.cs`

Реализовано управление пресетами:
- чтение всех пресетов;
- чтение default-пресета;
- чтение по id;
- вставка;
- обновление;
- удаление пользовательских пресетов;
- установка default.

Встроенные пресеты:
- `Осень 2001 (ОРТ)`
- `2001–2005 (Первый)`
- `Спецвыпуски 2001–2004 (Первый, 1 млн)`
- `2007–2008 (Пятый канал)`
- `Февраль–ноябрь 2020 (Мир)`
- `2020–2023 (Телеканал Мир)`
- `2023 «На выход!» (СТС)`

### `Core/Models/QuestionData.cs`

Реализована модель вопроса:
- `Id`
- `Text`
- `Answer`
- `AcceptableAnswers`
- `Round`
- `UsageCount`

Также реализованы:
- получение списка допустимых ответов;
- проверка совпадения ответа без учёта регистра.

### `Core/Services/QuestionProvider.cs`

Это ключевой модуль банка вопросов.

Что реализовано:
- работа от корня приложения;
- автоинициализация SQLite;
- миграция вопросов из JSON в SQLite;
- language state и переключение активного набора через `SetLanguage`;
- загрузка обычных и финальных вопросов;
- session reset использованных вопросов;
- перезагрузка банка;
- сохранение вопросов обратно в БД;
- экспорт JSON-снимка после изменений;
- выбор случайного вопроса по текущему раунду;
- выбор случайного финального вопроса;
- защита от повторов в рамках сессии;
- при пустой БД загрузка из JSON;
- fallback на demo-вопросы, если файлов нет;
- soft delete вопросов;
- валидация базы вопросов;
- CRUD для редактора вопросов.

Текущее уточнение по языкам:
- в схеме и сервисе уже заведены `RU/EN` question packs;
- при этом текущий импорт из файлов в рабочем дереве описан только для RU-файлов `questions.json` и `final_questions.json`;
- это означает, что language state в коде уже есть, но полноценный двуязычный question pipeline пока не доведён до конца.

Текущее наполнение:
- `questions.json`: 210 обычных вопросов;
- по 30 вопросов на каждый из 7 раундов;
- `final_questions.json`: 70 финальных вопросов.

## 7. Сетевые модули

### `Network/GameServer.cs`

Реализован TCP-сервер:
- порт по умолчанию `8888`;
- запуск и остановка;
- хранение списка клиентов;
- broadcast строк с `\n`;
- уведомление об изменении числа клиентов;
- статус сервера.

### `Network/GameClient.cs`

Реализован TCP-клиент экранов:
- подключение к серверу;
- отправка команд;
- цикл переподключения;
- построчное получение команд;
- событие `MessageReceived`;
- событие `ConnectionStateChanged`.

### `Network/GameCommands.cs`

Вынесены константы сетевых команд:
- `STATE`
- `BANK_CHAIN`
- `SET_STATE`
- `UPDATE_BANK`
- `UPDATE_TIMER`
- `CURRENT_PLAYER`
- `QUESTION`
- `CLEAR_QUESTION`
- `HOST_MESSAGE`
- `ELIMINATE`
- `CLEAR_ELIMINATION`
- `DUEL_UPDATE`
- `DUEL_STATUS`
- `FINAL_SHOW`
- `FINAL_HIDE`
- `FINAL_UPDATE`
- `WINNER`
- `VOTING_TIMER`
- `VOTE`
- `ANSWER_RESULT`
- `RESET_GAME`
- `PANIC`
- `CHROMAKEY`

### `Network/VotingBroadcastPayload.cs`

Реализован сериализуемый payload для сцены голосования:
- состояние;
- шаг;
- принятость голосов;
- таймер;
- сильное звено;
- прогноз;
- причина;
- итоговый текст;
- сообщение о ничьей;
- выбранный игрок;
- вердикт.

Формат:
- JSON;
- кодирование в Base64;
- сериализация и десериализация с защитой от невалидных данных.

### `Network/WebRemoteController.cs`

Это большой HTTP-модуль веб-пульта.

Что реализовано:
- `HttpListener` сервер;
- запуск и остановка;
- выбор display URL;
- попытка слушать `http://+:{port}/`;
- fallback в `localhost-only`, если нет прав;
- логирование;
- REST/HTML endpoints;
- PIN-аутентификация;
- cookie-аутентификация;
- безопасный `returnUrl`;
- CORS-заголовки;
- touch panel HTML-страница;
- отдельная HTML-страница для голосования игрока;
- endpoint статуса;
- endpoint теста;
- endpoint состояния игры;
- endpoint состояния голосования;
- регистрация игрока для голосования;
- отправка голоса;
- нормализация команд веб-пульта;
- отправка команд в `OperatorPanel`.

Поддерживаемые режиссёрские команды:
- `ready`
- `start`
- `correct`
- `wrong`
- `bank`
- `next`
- `endround`
- `votestart`
- `voteend`
- `reveal`
- `verdict`
- `eliminate`
- `eliminateplayer:<имя>`
- `playervote:<кто>:<за_кого>`
- `nextround`
- `startduel`
- `stopaudio`
- `panic`

### Snapshot-модели Web Remote

`Network/WebRemoteStateSnapshot.cs`
- отдаёт состояние игры, вопрос, ответ, таймер, банки, раунд, активных игроков, current player, признаки фаз, финалистов и данные сцены голосования;
- содержит `QuestionCount`, `SelectedEliminationPlayer`, `VotesAccepted`.

`Network/WebRemoteVoteSnapshot.cs`
- отдаёт состояние player voting page: зарегистрирован ли игрок, может ли голосовать, за кого уже проголосовал, сколько голосов уже подано и кто доступен как кандидат;
- содержит `StageLabel`, `Header`, `Subtitle`, `StatusText`, `ProgressText`, `ShowVoteCard`, `ExpectedVotesCount`, `ActivePlayers`.

## 8. Аудиосистема

### `Audio/IAudioManager.cs`

Интерфейс реализует:
- `Play`
- `PlaySfx`
- `StartBedWithFadeIn`
- `CrossfadeToAsync`
- `PlayOneShotThenGeneralBedAsync`
- `StopAll`
- событие логов `LogEmitted`

### `Audio/AudioManager.cs`

Что реализовано:
- воспроизведение музыкальных подложек;
- воспроизведение одноразовых SFX;
- fade-in bed;
- crossfade между bed-треками;
- one-shot с возвратом на general bed;
- отдельные каналы для music и SFX;
- логирование успешных и проблемных аудио-операций;
- graceful handling отсутствующих файлов.

### `Audio/LoopStream.cs`

Реализовано зацикливание bed-треков.

### Что уже озвучено в логике проекта

В коде и ассетах уже заведены/подключены:
- opening и intro-треки;
- игровые bed-треки по раундам;
- SFX `correct`, `wrong`, `bank`;
- звук старта голосования;
- звук вскрытия;
- discussion/voting bed;
- walk of shame;
- prestart финала;
- старт финала;
- победа в дуэли;
- full bank;
- general bed и его варианты.

Текущее состояние ассетов:
- в `Assets/Audio` лежит 47 аудио-файлов.

## 9. Окна, экраны и UI-слой

### Главный экран: `Views/OperatorPanel.xaml` + partial-классы

Это центральный пульт управления всей игрой.

Крупные контексты UI:
- `Setup`
- `Play`
- `Analytics`
- `Editor`
- `Settings`

Отдельно в нём реализован правый режиссёрский блок с разными режимами:
- `Round`
- `Screens`
- `Graphics`
- `Show`
- `Voting`

### Разделение `OperatorPanel` по partial-файлам

`Views/OperatorPanel.xaml.cs`
- инициализация всего пульта;
- запуск `GameServer`, `WebRemoteController`, `AudioManager`, `QuestionProvider`, `GamePresetService`;
- сбор логики snapshot для `Monitor 2` и Web Remote;
- общий лог;
- QR-код web remote;
- переключение view;
- работа с окном и скриншотами;
- layout diagnostics и запись layout-report;
- синхронизация студийных окон;
- построение `SidePanelSnapshot`;
- поддержка списка экранов и их позиционирования.

`Views/OperatorPanel.Session.cs`
- карточки игроков;
- диалог редактирования игрока;
- демо-состав;
- подтверждение состава;
- старт сессии;
- debug-старт на позднем этапе проекта;
- pre-game блок: opening, intro 1, intro 2, rules;
- открытие `Monitor 2`;
- открытие дополнительных зеркал экранов.

`Views/OperatorPanel.Gameplay.cs`
- подготовка нового раунда;
- запуск таймера;
- `CORRECT`, `WRONG`, `PASS`, `BANK`;
- завершение раунда;
- аналитика после раунда;
- префинальный переход;
- подготовка финальной дуэли;
- запуск дуэли;
- синхронизация дуэльного счёта и хода;
- выбор первого отвечающего в финале;
- аудиосинхронизация старта раунда.

`Views/OperatorPanel.Play.Overlay.cs`
- overlay итогов раунда;
- overlay перехода в финал;
- head-to-head блок;
- overlay финальной дуэли прямо в play-контексте;
- визуальные карточки финалистов и точки ответов.

`Views/OperatorPanel.Voting.cs`
- аналитическая таблица;
- запуск и ведение голосования;
- фиксация голосов;
- вскрытие голосов;
- обсуждение;
- исключение игрока;
- закрытие round block и переход к следующему раунду;
- матрица голосования;
- подсчёт голосов;
- tie handling;
- выбор кандидата на выбывание;
- распределение `кто -> за кого`;
- сериализация voting payload для всех экранов;
- приём удалённых голосов из веб-пульта;
- режим режиссёрского voting-stepper;
- экспорт аналитики в `CSV` и `HTML`.

`Views/OperatorPanel.Settings.cs`
- переключатель языка RU/EN;
- `skip intro`;
- `sound events`;
- слайдеры music/sfx;
- chromakey-пресеты;
- PIN-код web remote;
- вызов `netsh urlacl`;
- стоп аудио;
- перезапуск раунда;
- закрытие сессии;
- panic;
- горячие клавиши.

`Views/OperatorPanel.Broadcast.cs`
- запуск и закрытие `BroadcastWindow`;
- запуск дополнительных окон трансляции;
- синхронизация состояния трансляции;
- переключение стилей `Classic/Premium`;
- переключение режима элементов `TimerOnly/ChainOnly/Both`;
- ручной overlay общего банка;
- ручной force overlay финальной дуэли.

`Views/OperatorPanel.Audience.cs`
- запуск студийного экрана;
- запуск дополнительных студийных экранов;
- синхронизация студийной статистики;
- форматирование таймера и current player для экрана аудитории.

`Views/OperatorPanel.Editor.cs`
- загрузка строк редактора вопросов;
- фильтры `All / Rounds / Finals`;
- поиск;
- пагинация;
- заполнение формы;
- очистка формы;
- сохранение вопроса;
- удаление;
- валидация банка вопросов;
- reload вопросов.

`Views/OperatorPanel.Presets.cs`
- загрузка игровых пресетов;
- применение пресета;
- пуш пресетов в `Monitor 2`;
- синхронизация банковой цепочки;
- broadcast цепочки во все экраны.

`Views/OperatorPanel.Shell.UI.cs`
- навигация между вкладками;
- запуск экрана ведущего;
- обработка событий `GameEngine`;
- victory-аудио;
- full bank SFX.

`Views/OperatorPanel.VisualParity.cs`
- визуальная доводка shell chrome;
- визуальная доводка таймера;
- визуальная доводка play/analytics/director/footer блоков;
- единый слой стилизации состояния.

### `Views/PlayerEditorWindow.xaml(.cs)`

Реализован диалог редактирования карточки игрока:
- имя;
- город;
- профессия;
- удаление карточки;
- сохранение;
- отмена.

### `Views/ObsidianMessageBox.xaml(.cs)`

Реализован кастомный модальный диалог в стилистике проекта:
- информационные сообщения;
- предупреждения;
- confirm-диалоги;
- использование вместо части стандартных `MessageBox`.

### `Views/HostScreenPremium.xaml(.cs)`

Реализован полноценный экран ведущего.

Что показывает:
- состояние игры;
- текущего игрока;
- вопрос;
- ответ;
- предыдущий банк;
- следующую target-сумму;
- таймер;
- банк;
- цепочку;
- overlay голосования;
- overlay служебного сообщения;
- overlay выбывания;
- overlay финальной дуэли.

Что умеет:
- принимать сетевые команды;
- обновлять цепочку банка;
- обновлять таймер;
- показывать результаты `CORRECT/WRONG`;
- показывать voting payload;
- показывать final duel score dots;
- переключать full screen;
- применять `CHROMAKEY`;
- реагировать на `PANIC`;
- реагировать на `RESET_GAME`.

### `Views/BroadcastWindow.xaml(.cs)`

Реализован эфирный broadcast-экран.

Что реализовано:
- графика раунда;
- таймер;
- цепочка;
- банк раунда;
- отдельный overlay общего банка;
- логотип;
- question plaque;
- status overlay;
- voting overlay;
- elimination overlay;
- final duel overlay;
- принудительное включение duel overlay;
- переключение стиля `Classic/Premium`;
- переключение элементов `TimerOnly/ChainOnly/Both`;
- chromakey;
- собственный cache раскладки chain chips;
- анимации pulse;
- fallback-рендер, если текстуры не найдены;
- работа и от локального `GameEngine`, и от TCP-команд.

### `Views/AudienceScreen.xaml(.cs)`

Реализован экран аудитории / студийной статистики.

Что показывает:
- таймер;
- банк;
- текущего игрока;
- фазу;
- раунд;
- final duel overlay;
- voting overlay;
- elimination overlay;
- логотип.

Что умеет:
- принимать сетевые команды;
- обновлять цепочку;
- обновлять финальную дуэль;
- обновлять voting-состояние;
- показывать/скрывать логотип;
- работать в fullscreen;
- использовать helper для показа видимой пятёрки ответов в sudden death.

### `Views/SidePanel.xaml(.cs)` и Monitor 2

Это второй монитор/preview-центр.

Реализованные вкладки:
- `Overview`
- `Live`
- `Broadcast`
- `Analytics`
- `Players`
- `PreGame`
- `Host`
- `Settings`

Реализованные функции:
- навигация по вкладкам;
- preview mode;
- screen index;
- отображение snapshot всего проекта;
- overview цепочки и раундов;
- live-телесуфлёр/сценарный view;
- analytics view;
- список игроков;
- pre-game view;
- host mirror;
- broadcast mirror;
- studio stats mirror;
- настройки web remote;
- применение PIN;
- применение пресета;
- запуск `netsh urlacl`;
- генерация QR-кода;
- съёмка скриншота окна;
- режимы layout:
  - `Host`
  - `Broadcast`
  - `StudioStats`
  - `Double`
  - `Triple`

### `Views/BroadcastMirrorView.xaml(.cs)`

Реализовано зеркало трансляции внутри Monitor 2:
- fallback-вид при отсутствии screenshot frame;
- отображение таймера;
- банка;
- игрока;
- фазы;
- round bank;
- маленькой цепочки;
- подмешивание живого скриншота `BroadcastWindow`.

### `Views/HostMirrorView.xaml(.cs)`

Реализовано встроенное зеркало экрана ведущего:
- вопрос и ответ;
- chain;
- банк;
- previous/next value;
- voting overlay;
- host message overlay;
- elimination overlay;
- final duel block.

### `Views/StudioStatsMirrorView.xaml(.cs)`

Реализовано компактное зеркало студийной статистики:
- цепочка;
- таймер;
- банк.

### `Views/LayoutDiagnostics.cs`

Реализован служебный helper для проверки верстки:
- обход visual tree окна;
- поиск clipped/overflow/zero-size элементов;
- детект подрезанного текста;
- формирование текстового отчёта по проблемам layout.

## 10. Стилизация и UI-система

### `Views/Styles/UIConstants.xaml`

Реализованы:
- основные цветовые токены;
- brush-ресурсы;
- градиенты;
- glow/shadow эффекты;
- corner radius для оболочки, карточек, кнопок и pill-элементов.

### `Views/Styles/ObsidianStyles.xaml`

Реализован дизайн-системный слой:
- типографика секций и метрик;
- стили shell surface и glass card;
- стили режиссёрских карточек;
- кастомные text box;
- кастомные combo box;
- тёмные dropdown-элементы;
- compact combo box;
- voting-specific combo styles;
- большой набор custom control templates.

Фактически в проекте уже есть цельный визуальный язык Obsidian/Premium Dark.

## 11. Основные сценарии, которые уже работают end-to-end

### Сценарий 1. Запуск игры

Что реализовано:
- заполнение карточек игроков;
- демо-заполнение;
- подтверждение состава;
- старт сессии;
- pre-game блок с opening, intro и rules;
- автоматическая и ручная подготовка первого раунда.

### Сценарий 2. Проведение обычного раунда

Что реализовано:
- перевод в `RoundReady`;
- загрузка вопроса;
- запуск bed-трека;
- запуск таймера;
- correct/wrong/pass/bank;
- подсветка target-суммы в цепочке;
- обновление экранов по TCP;
- обновление экрана ведущего;
- обновление экрана аудитории;
- обновление broadcast;
- обновление Monitor 2;
- вопросный счётчик.

### Сценарий 3. Завершение раунда и аналитика

Что реализовано:
- завершение раунда;
- перенос банка;
- расчёт saved/burned/efficiency;
- strongest link;
- weakest link;
- elimination prediction;
- panic banker;
- таблица по игрокам;
- round summary overlay.

### Сценарий 4. Голосование и выбывание

Что реализовано:
- запуск voting state;
- служебный сбор голосов;
- матрица голосования;
- фиксация голосов;
- расчёт tally;
- tie handling;
- reveal;
- discussion;
- выбор выбывающего;
- elimination banner;
- синхронизация voting payload во все экраны;
- player voting через web remote.

### Сценарий 5. Переход к финалу

Что реализовано:
- детект префинала;
- расчёт суммы, уходящей в общий банк;
- учёт `FinalMultiplier`;
- отдельный transition overlay;
- выбор сильного звена раунда;
- выбор первого отвечающего в финальной дуэли.

### Сценарий 6. Финальная дуэль

Что реализовано:
- запуск финала;
- показ двух финалистов;
- поочерёдные ответы;
- счёт;
- answered-count;
- score dots;
- sudden death;
- определение победителя;
- victory-audio;
- синхронизация дуэли на операторском пульте, host, audience, broadcast, Monitor 2.

### Сценарий 7. Многомониторная работа

Что реализовано:
- открытие отдельного broadcast-окна;
- открытие отдельного экрана аудитории;
- открытие отдельного экрана ведущего;
- открытие Monitor 2;
- открытие дополнительных preview/зеркал;
- позиционирование на свободный монитор;
- fallback в preview на основном мониторе;
- зеркала экранов в Monitor 2.

### Сценарий 8. Удалённое управление

Что реализовано:
- touch panel для режиссёрских команд;
- логин по PIN;
- QR для быстрого входа;
- получение JSON-состояния игры;
- отправка игровых команд;
- отдельная web-страница для player vote;
- регистрация голосующего игрока;
- cookie-состояние голосования;
- передача голосов назад в `OperatorPanel`.

## 12. Вспомогательные UI-модели и helper-классы

Реализованы:
- `AnalyticsRowViewModel`
- `BankStepModel`
- `PlayerCardModel`
- `QuestionEditorRowViewModel`
- `SidePanelPlayerViewModel`
- `SidePanelSnapshot`
- `VoteEntryViewModel`
- `BroadcastWindowOptions`
- `MonitorLayoutHelper`
- `WindowScreenshotHelper`
- `AudienceScreenFinalDuelHelper`
- `LayoutDiagnostics`

Они отвечают за:
- данные таблиц и карточек;
- отображение цепочки;
- редактор вопросов;
- форматирование статусов игроков;
- выбор layout для второго монитора;
- снятие screenshot окна;
- выбор активной пятёрки дуэльных ответов;
- snapshot-состояние `Monitor 2`;
- диагностику проблем верстки.

## 13. Тесты

На текущий момент в проекте 10 тестовых файлов, 46 тест-методов и 57 фактических тест-кейсов при текущем запуске.

Покрытые области:
- `AudienceScreenFinalDuelHelperTests`
- `BankChainProgressTests`
- `GameEngineTests`
- `GameServerTests`
- `MonitorLayoutHelperTests`
- `OperatorRoundFlowRulesTests`
- `QuestionProviderTests`
- `StatsAnalyzerTests`
- `VotingBroadcastPayloadTests`
- `WebRemoteControllerTests`

Что именно тестируется:
- переходы состояния и логика движка;
- full chain и bank logic;
- pass/wrong behavior;
- перенос банка в total;
- финальная дуэль и sudden death;
- debug seed session;
- отсутствие повторов вопросов;
- reload/reset question session;
- fallback банка вопросов;
- инициализация SQLite;
- round-trip voting payload;
- маршруты и команды web remote;
- login и cookie auth;
- player vote flow;
- monitor layout helper;
- bank chain helper.

## 14. Документация, ассеты и сопровождающие материалы

В проекте уже накоплен большой пакет сопровождающих материалов:
- `CODEX_CODEBASE_GUIDE.md`
- `CHAT_CONTEXT_FOR_NEXT_CHAT.md`
- `CHAT_HANDOFF_MONITOR2_MIRRORS_RU.md`
- `HANDOFF_FOR_ANTIGRAVITY_VOTING_UI_2026-03-25.md`
- `DOCS FOR CODEX/...`
- `CODEX_BUTTON_ENCYCLOPEDIA.md`
- `CODEX_X_BUTTON_SEQUENCE.md`

Также в дереве лежат:
- скриншоты референсов и потерянного дизайна;
- handoff-материалы по broadcast, voting и monitor2;
- build-логи;
- справочник по аудио.

Текущее состояние ассетов:
- 47 аудио-файлов в `Assets/Audio`;
- 51 графический ассет в `Assets`;
- отдельная иконка приложения `Assets/Images/New_Weakest_Link.ico`.

## 15. Что особенно важно как результат работы

Если сжать весь объём до самого главного, то реально сделано следующее:

- проект не просто "существует", а снова собран как рабочее WPF-приложение;
- ядро игры восстановлено и доведено до состояния с обычными раундами, голосованием и финалом;
- операторский пульт разложен на крупные рабочие контексты и partial-модули;
- все основные студийные экраны уже есть: оператор, ведущий, аудитория, трансляция, Monitor 2;
- между экранами работает синхронизация через TCP-команды и snapshot-логику;
- web remote уже умеет не только базовое управление, но и player voting;
- вопросы и пресеты переведены в SQLite, а не оставлены только в JSON;
- поверх базового слоя добавлены типизированная аналитика раунда, экспорт аналитики и служебные UI-инструменты;
- в проекте есть тестовая база, документация, handoff-файлы и рабочие ассеты;
- сверху над базовым rebuild уже наращён большой современный слой по broadcast, mirrors, voting UI и финальному переходу.

## 16. Краткая карта файлов по зонам ответственности

Core:
- `Core/GameEngine.cs`
- `Core/GameState.cs`
- `Core/PlayerStats.cs`
- `Core/Analytics/StatsAnalyzer.cs`
- `Core/BankChainProgress.cs`
- `Core/OperatorRoundFlowRules.cs`
- `Core/Constants.cs`
- `Core/Models/RoundAnalyticsSnapshot.cs`
- `Core/Models/RoundPlayerAnalytics.cs`

Data:
- `Core/Services/DatabaseService.cs`
- `Core/Services/QuestionProvider.cs`
- `Core/Services/GamePresetService.cs`
- `Core/Models/QuestionData.cs`
- `Core/Models/GamePreset.cs`
- `questions.json`
- `final_questions.json`

Network:
- `Network/GameServer.cs`
- `Network/GameClient.cs`
- `Network/GameCommands.cs`
- `Network/WebRemoteController.cs`
- `Network/WebRemoteStateSnapshot.cs`
- `Network/WebRemoteVoteSnapshot.cs`
- `Network/VotingBroadcastPayload.cs`

Audio:
- `Audio/IAudioManager.cs`
- `Audio/AudioManager.cs`
- `Audio/LoopStream.cs`

Views:
- `Views/OperatorPanel.xaml`
- `Views/OperatorPanel.xaml.cs`
- `Views/OperatorPanel.Session.cs`
- `Views/OperatorPanel.Gameplay.cs`
- `Views/OperatorPanel.Play.Overlay.cs`
- `Views/OperatorPanel.Voting.cs`
- `Views/OperatorPanel.Settings.cs`
- `Views/OperatorPanel.Broadcast.cs`
- `Views/OperatorPanel.Audience.cs`
- `Views/OperatorPanel.Editor.cs`
- `Views/OperatorPanel.Presets.cs`
- `Views/OperatorPanel.Shell.UI.cs`
- `Views/OperatorPanel.VisualParity.cs`
- `Views/HostScreenPremium.xaml`
- `Views/HostScreenPremium.xaml.cs`
- `Views/BroadcastWindow.xaml`
- `Views/BroadcastWindow.xaml.cs`
- `Views/AudienceScreen.xaml`
- `Views/AudienceScreen.xaml.cs`
- `Views/AudienceScreenFinalDuelHelper.cs`
- `Views/SidePanel.xaml`
- `Views/SidePanel.xaml.cs`
- `Views/SidePanelSnapshot.cs`
- `Views/HostMirrorView.xaml`
- `Views/HostMirrorView.xaml.cs`
- `Views/BroadcastMirrorView.xaml`
- `Views/BroadcastMirrorView.xaml.cs`
- `Views/StudioStatsMirrorView.xaml`
- `Views/StudioStatsMirrorView.xaml.cs`
- `Views/PlayerEditorWindow.xaml`
- `Views/PlayerEditorWindow.xaml.cs`
- `Views/BroadcastWindowOptions.cs`
- `Views/MonitorLayoutHelper.cs`
- `Views/WindowScreenshotHelper.cs`
- `Views/LayoutDiagnostics.cs`
- `Views/ObsidianMessageBox.xaml`
- `Views/ObsidianMessageBox.xaml.cs`

Tests:
- `Tests/*.cs`

## 17. Итог одной фразой

С начала rebuild и до состояния на 25 марта 2026 был восстановлен и сильно развит практически весь рабочий контур телевизионной игры: доменная логика, операторский пульт, голосование, финальная дуэль, база вопросов, пресеты, web remote, многомониторные экраны, broadcast-графика, зеркала Monitor 2, аудиодраматургия, типизированная аналитика раунда, экспорт аналитики, служебные UI-инструменты, тесты и техническая документация.
