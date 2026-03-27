# Руководство по кодовой базе «Слабое звено» для Codex

**Назначение:** один файл для ИИ (OpenAI Codex, Cursor и т.п.), чтобы быстро понять, где что лежит, как связаны слои и куда смотреть при правках.  
**Продукт:** десктопный комплекс телеигры Weakest Link на **WPF**, **.NET 10** (`net10.0-windows`), Windows.  
**Дата:** 23.03.2026.

Подробные сценарии поведения, чейнджлоги и расширенные справочники — в [`CLAUDE_REBUILD_SPEC.md`](CLAUDE_REBUILD_SPEC.md), [`RULES.md`](../RULES.md), [`files/README.md`](../files/README.md), [`encyclopedia.md`](../encyclopedia.md). Здесь — **привязка к реальным путям файлов** в репозитории.

---

## 1. Сборка и артефакты

| Параметр | Значение |
|----------|----------|
| Проект | `WeakestLink.csproj` (корень репозитория) |
| Сборка | `dotnet build` |
| Запуск | `dotnet run` или `WeakestLink.exe` из выходной папки |
| **OutputPath** | `SuperDist\` относительно каталога проекта (см. `WeakestLink.csproj`) — не стандартный `bin\` |

NuGet: **NAudio**, **hidlibrary** (макропад), **QRCoder** (веб-пульт).

Отдельно после сборки основного EXE может собираться редактор вопросов: `QuestionEditor\WeakestLink.QuestionEditor.csproj` (цель MSBuild `BuildQuestionEditor` в основном `.csproj`).

---

## 2. Точка входа и глобальные ресурсы

| Файл | Роль |
|------|------|
| [`App.xaml`](../App.xaml) | `StartupUri="Views/OperatorPanel.xaml"` — главное окно при старте |
| [`App.xaml.cs`](../App.xaml.cs) | Глобальные обработчики исключений, лог в `error_log.txt` / `crash_report.txt`, `DarkMessageBox` при падении |
| [`Views/Styles/ObsidianStyles.xaml`](../Views/Styles/ObsidianStyles.xaml) | Палитра Obsidian (merged dictionary) |
| [`Views/Styles/UIConstants.xaml`](../Views/Styles/UIConstants.xaml) | Типографика и размеры |

---

## 3. Архитектура слоёв (упрощённо)

```
OperatorPanel (UI + оркестратор)
    ├── GameEngine          — состояние, банк, статистика, переходы
    ├── QuestionProvider    — JSON вопросов
    ├── GameServer          — TCP вещание клиентам
    ├── AudioManager        — NAudio
    ├── WebRemoteController — HTTP API сенсорного пульта (опционально)
    └── Окна: HostScreen*, BroadcastWindow, SidePanel, AudienceScreen, …
```

- **Источник истины по правилам игры:** `Core/GameEngine.cs` + `Core/GameState.cs`.
- **Сеть:** пульт держит **сервер** (`GameServer.Broadcast`), экраны ведущего — **клиенты** (`GameClient`), строки UTF-8, **одна команда = одна строка с `\n`**, поля внутри — через `|`.
- **UI:** логика в основном в `*.xaml.cs`; обновление элементов WPF из сетевых потоков — через `Dispatcher` (см. [`RULES.md`](../RULES.md)).

---

## 4. Каталог `Core/`

| Файл | Ответственность |
|------|-----------------|
| [`GameEngine.cs`](../Core/GameEngine.cs) | Конечный автомат, цепочка банка, раунды, голосование/финал, статистика игроков; события `StateChanged`, `BankChanged`; типы `PlayerStats`, `StateChangedEventArgs`, `BankChangedEventArgs` объявлены в этом же файле |
| [`GameState.cs`](../Core/GameState.cs) | Перечисление состояний: `Idle`, вступление (`IntroOpening` … `RulesExplanation`), `RoundReady`, `Playing`, `RoundSummary`, `Voting`, `Discussion`, `Reveal`, `Elimination`, `FinalDuel` |
| [`SelfTest.cs`](../Core/SelfTest.cs) | Встроенные автотесты ядра; вызывается из debug-меню пульта |
| **Models** | |
| [`QuestionData.cs`](../Core/Models/QuestionData.cs), [`QuestionModel.cs`](../Core/Models/QuestionModel.cs) | Модели вопросов для JSON |
| [`BotDecision.cs`](../Core/Models/BotDecision.cs) | Решения бота (тесты/автоигра) |
| **Services** | |
| [`QuestionProvider.cs`](../Core/Services/QuestionProvider.cs) | Загрузка `questions.json` / выдача случайных вопросов |
| [`ColorResourceHelper.cs`](../Core/Services/ColorResourceHelper.cs) | Цвета «Color Bible» для UI |
| [`Win32Screens.cs`](../Core/Services/Win32Screens.cs) | Работа с дисплеями (второй монитор и т.д.) |
| [`MacroPadService.cs`](../Core/Services/MacroPadService.cs) | HID-макропад (hidlibrary) |
| [`AiHostService.cs`](../Core/Services/AiHostService.cs) | Сервисы вокруг ИИ-ведущего (если включены в сценарии) |
| **Analytics** | |
| [`StatsAnalyzer.cs`](../Core/Analytics/StatsAnalyzer.cs) | Сильное/слабое звено, tie-breaker, метрики раунда |
| [`StatsExporter.cs`](../Core/Analytics/StatsExporter.cs) | Экспорт статистики |

**Исключено из компиляции основного проекта** (см. `WeakestLink.csproj`): `Core/Services/DatabaseService.cs`, `Core/Services/GamePresetService.cs` — файлы могут лежать в дереве, но **не входят** в сборку.

---

## 5. Каталог `Network/`

| Файл | Ответственность |
|------|-----------------|
| [`GameServer.cs`](../Network/GameServer.cs) | `TcpListener`, порт по умолчанию **8888** (fallback 8889–8892), список клиентов, **`Broadcast(string message)`** добавляет `\n` |
| [`GameClient.cs`](../Network/GameClient.cs) | Подключение к серверу, цикл переподключения, `MessageReceived` построчно |
| [`WebRemoteController.cs`](../Network/WebRemoteController.cs) | `HttpListener`: REST/HTML для веб-пульта; лог `web_remote_status.txt` |
| [`GeminiBotClient.cs`](../Network/GeminiBotClient.cs), [`GeminiTestPlayer.cs`](../Network/GeminiTestPlayer.cs), [`AiBotTester.cs`](../Network/AiBotTester.cs) | Интеграция/тесты ботов (см. также [`GEMINI_ONBOARDING.md`](GEMINI_ONBOARDING.md)) |

Ключевые префиксы сообщений и правила для экрана ведущего (в т.ч. `DUEL_UPDATE` vs `STATE`) — в [`RULES.md`](../RULES.md).

---

## 6. Каталог `Views/` (окна и контролы)

| Файл | Роль |
|------|------|
| [`OperatorPanel.xaml(.cs)`](../Views/OperatorPanel.xaml.cs) | Главный пульт: движок, таймеры, голосование, аудио, TCP-сервер, открытие остальных окон, веб-пульт; **очень большой** code-behind |
| [`HostScreen.xaml(.cs)`](../Views/HostScreen.xaml.cs) | Классический экран ведущего |
| [`HostScreenModern.xaml(.cs)`](../Views/HostScreenModern.xaml.cs) | Modern UI |
| [`HostScreenPremium.xaml(.cs)`](../Views/HostScreenPremium.xaml.cs) | Premium; типичный паттерн: локальный `GameEngine` + `GameClient` + разбор `MessageReceived` (`STATE`/`SET_STATE`, `DUEL_UPDATE`, …) |
| [`HostScreenModernPremium.xaml(.cs)`](../Views/HostScreenModernPremium.xaml.cs) | Комбинация modern + premium |
| [`BroadcastWindow.xaml(.cs)`](../Views/BroadcastWindow.xaml.cs) | Окно эфира / God-screen |
| [`BroadcastScreen.xaml(.cs)`](../Views/BroadcastScreen.xaml.cs) | UserControl эфирной зоны (см. `files/ARCHITECTURE.md`) |
| [`SidePanel.xaml(.cs)`](../Views/SidePanel.xaml.cs) | Панель на втором мониторе |
| [`AudienceScreen.xaml(.cs)`](../Views/AudienceScreen.xaml.cs) | Экран зала |
| [`RoundStatsWindow.xaml(.cs)`](../Views/RoundStatsWindow.xaml.cs) | Аналитика раунда |
| [`QuestionEditorWindow.xaml(.cs)`](../Views/QuestionEditorWindow.xaml.cs) | Редактор вопросов внутри основного приложения (отдельный EXE — в `QuestionEditor/`) |
| [`ServiceScreen.xaml(.cs)`](../Views/ServiceScreen.xaml.cs) | Служебный экран |
| [`WinWinner.xaml(.cs)`](../Views/WinWinner.xaml.cs) | Победитель |
| [`DarkMessageBox.xaml(.cs)`](../Views/DarkMessageBox.xaml.cs) | Кастомный message box |

Вложенные классы для биндингов (например `BankChainItem`, `PlayerSetupItem`) часто объявлены **внутри** `OperatorPanel.xaml.cs`.

---

## 7. Каталог `Audio/`

| Файл | Роль |
|------|------|
| [`AudioManager.cs`](../Audio/AudioManager.cs) | Воспроизведение, громкость music/SFX, one-shot, кроссфейды |
| [`LoopStream.cs`](../Audio/LoopStream.cs) | Зацикливание для подложек |

Ассеты: [`Assets/Audio/`](../Assets/Audio/) (и связанные пути из кода пульта).

---

## 8. Данные рядом с EXE

Копируются в выходной каталог (`CopyToOutputDirectory` в `.csproj`):

- `questions.json`, `questions_en.json`
- `final_questions.json`, `final_questions_en.json`

Настройки и логи в рантайме часто пишутся в каталог приложения (например `app_settings.json`, `error_log.txt`, `web_remote_status.txt` — зависит от функций).

---

## 9. Тесты

Проект [`Tests/WeakestLink.Tests.csproj`](../Tests/WeakestLink.Tests.csproj) — **xunit**, ссылка на основной проект.

| Файл | Содержание |
|------|------------|
| [`GameEngineTests.cs`](../Tests/GameEngineTests.cs) | Логика движка |
| [`StatsAnalyzerTests.cs`](../Tests/StatsAnalyzerTests.cs) | Аналитика |
| [`QuestionProviderTests.cs`](../Tests/QuestionProviderTests.cs) | Загрузка вопросов |

Запуск: `dotnet test Tests/WeakestLink.Tests.csproj`

**Важно:** в `WeakestLink.csproj` каталог `Tests/**` **исключён** из основной сборки приложения — тесты не смешиваются с WinExe.

---

## 10. Что в репозитории не является «текущим исходником»

При навигации и поиске **не путать** с основным кодом:

| Путь | Заметка |
|------|---------|
| `SuperDist/`, `Dist/`, `Build/`, `Build233/` | Собранные артефакты и копии |
| `_ilspy_out/`, `_ilspy_out_old/` | Декомпиляция; **не править** как источник |
| `OLDIES/` | Архив; исключён из `.csproj` |
| `Tools/` | Утилиты; исключены из основного проекта |
| `files/` | Документация и вспомогательные материалы, не код приложения |

---

## 11. Конвенции для правок (кратко)

1. Состояние игры менять через **`GameEngine`** и документированные переходы; не дублировать бизнес-логику в XAML.
2. Новые TCP-команды: согласовать префикс, формат полей `|`, описание в [`RULES.md`](../RULES.md); на клиенте — разбор в `OnMessageReceived` соответствующего Host-окна.
3. Любые обновления UI из фоновых потоков — **`Dispatcher.Invoke` / `BeginInvoke`**.
4. После изменения структуры вопросов — синхронизировать JSON и `QuestionData`.

---

## 12. Карта «куда смотреть» по типу задачи

| Задача | Файлы |
|--------|--------|
| Правила раунда / банк / финал | `Core/GameEngine.cs`, `Core/GameState.cs` |
| Новая TCP-команда | `Network/GameServer.cs`, `Views/OperatorPanel.xaml.cs` (отправка), `Views/HostScreen*.xaml.cs` (приём) |
| Веб-пульт | `Network/WebRemoteController.cs`, пульт (инициализация и callback) |
| Аналитика раунда | `Core/Analytics/StatsAnalyzer.cs`, `Views/RoundStatsWindow.xaml.cs`, `Views/OperatorPanel.xaml.cs` |
| Звук | `Audio/AudioManager.cs`, вызовы из `OperatorPanel` |
| Второй монитор / окна | `Core/Services/Win32Screens.cs`, `Views/SidePanel.xaml.cs`, `Views/BroadcastWindow.xaml.cs` |
| Вопросы | `Core/Services/QuestionProvider.cs`, JSON в корне, тесты в `Tests/QuestionProviderTests.cs` |
| Регресс ядра | `Core/SelfTest.cs`, `Tests/*.cs` |

---

*Конец руководства. При расхождении с кодом приоритет у **исходников**; этот файл нужно обновлять при крупных рефакторингах структуры каталогов.*
