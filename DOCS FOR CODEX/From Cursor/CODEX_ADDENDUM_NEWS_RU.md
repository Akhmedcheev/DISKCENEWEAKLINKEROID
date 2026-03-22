# Дополнение для Codex: нововведения и уточнения (после базовых CODEX_*)

**Назначение:** этот файл **не заменяет** [`CODEX_PROGRAM_PRINCIPLE_RU.md`](CODEX_PROGRAM_PRINCIPLE_RU.md) и [`CODEX_OPERATOR_PLAN_RU.md`](CODEX_OPERATOR_PLAN_RU.md). Его нужно читать **вместе** с ними, чтобы модель не опиралась на устаревшие детали из [`ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md`](ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md) или из коротких обзоров вроде [`files/README.md`](../files/README.md).

**Приоритет при конфликте:** `WeakestLink.csproj` и исходный код → этот дополнение → чейнджлоги → общие обзоры.

---

## 1. Архитектура пульта и кода

| Тема | Было в старых описаниях | Сейчас (уточнение) |
|------|-------------------------|---------------------|
| **`OperatorPanel`** | Один огромный `OperatorPanel.xaml.cs` | Логика **распределена по partial-классам** (`OperatorPanel.Gameplay.cs`, `Engine.cs`, `Voting.cs`, `Session.cs`, `Settings.cs`, `Shell*.cs`, `BotTest*.cs` и т.д.). Точка входа окна — по-прежнему `Views/OperatorPanel.xaml`. |
| **Экраны ведущего / эфир** | Дубли кода между окнами | Общие базы: **`HostScreenBase`**, **`GameDisplayBase`** (TCP/анимации/перенос между мониторами — см. чейнджлоги). |
| **Второй монитор** | Не описано | Окно **`SidePanel`** — отдельное WPF-окно; данные на него идут **прямыми вызовами** (`Direct Push`), не через опрос из SidePanel. Несколько экземпляров: список панелей и рассылка обновлений на все (см. `UPDATED18MARCH_PHASE4.md`, сессии 5–6). |

---

## 2. Данные: SQLite, пресеты, вопросы

| Тема | Уточнение |
|------|-----------|
| **Источник вопросов** | Основной путь — **SQLite** (`weakestlink.db` / путь из `Constants.DatabaseFile`), класс **`QuestionProvider`** + **`DatabaseService`**. JSON (`questions.json`, `final_questions.json`) используется как **миграция/резерв**, а не как единственный источник правды. |
| **Редактор вопросов** | Встроенный редактор и `QuestionEditorWindow` работают через **CRUD в БД**, не через «сохранить JSON». |
| **Пресеты игры** | Таблица пресетов в SQLite (**исторические правила**: цепочка банка, тайминг, `FinalMultiplier`, `MaxPrize` и т.д.). Выбор пресета — UI (в т.ч. SidePanel → настройки). Движок: **`GameEngine.ApplyPreset(GamePreset)`**. |
| **Префинал / множитель** | Перенос банка раунда в общий при **двух** игроках использует **`FinalMultiplier`** из пресета (часто ×2; для отдельных пресетов — ×3 и т.д.), а не безусловный литерал «×2» в коде. |

**Codex:** при правках логики денег и вопросов смотреть `Core/GameEngine.cs`, `Core/Services/QuestionProvider.cs`, `Core/Services/DatabaseService.cs`, `Core/Services/GamePresetService.cs`.

---

## 3. Сеть: TCP и Web Remote

| Тема | Уточнение |
|------|-----------|
| **Порты** | TCP **8888** (резерв 8889–8892); HTTP **8080** (резерв **8081**). |
| **Web Remote** | Это **не** только пять кнопок: расширенный **`/api/state`** (много полей: `gameState`, раунд, финалисты, флаги фаз и т.д.), контекстные секции HTML по **`GameState`**, отдельные команды (`START_ROUND`, `READY`, `START_VOTING`, `STOP_AUDIO`, `PANIC`, шаги голосования, `ELIMINATE_PLAYER:имя` и др.). Валидация контекста **`HandleRemoteCommand`** на стороне **`OperatorPanel`**, а не дублирующаяся жёстко в сервере для каждой кнопки. |
| **Безопасность** | Cookie **`wl_auth`**, страница **`/login`**, PIN (по умолчанию **0000**, настраивается). Для прослушивания по LAN на Windows может понадобиться **`netsh http urlacl`** или запуск от администратора — см. `WebRemoteController`, `UPDATED18MARCH_PHASE4.md`. |
| **Кодировка** | Для JSON/HTML важны **`charset=utf-8`** и корректная обработка кириллицы в командах с payload (нормализация `action` до `:` / `Uri.UnescapeDataString`). |

---

## 4. UI/UX: тема Obsidian и метрики

| Тема | Уточнение |
|------|-----------|
| **Дизайн-система** | **Obsidian** v3: централизованные стили/константы (**`ObsidianStyles`**, **`UIConstants`**, хелперы цветов). Отчёт по метрикам рефакторинга: [`REFACTORING_COMPLETE_MASTER_REPORT.md`](../REFACTORING_COMPLETE_MASTER_REPORT.md). |
| **Акценты** | Один «опасный» красный акцент (паника); основной сценарный акцент — по состоянию (например голосование). |

---

## 5. Поведение окна, аудио, процесс

| Тема | Уточнение |
|------|-----------|
| **Закрытие приложения** | В **`App.xaml`** согласован **`ShutdownMode`** с жизненным циклом дополнительных окон (SidePanel может **скрываться**, а не закрываться). При выходе — остановка **`AudioManager`**, принудительное закрытие SidePanel (**`ForceClose`**), иначе процесс и звук могут остаться. См. [`UPDATED18MARCH_PHASE3.md`](../UPDATED18MARCH_PHASE3.md). |

---

## 6. Удалённые подсистемы (не искать в коде)

| Компонент | Статус |
|-----------|--------|
| **AI-ведущая** (Gemini + ElevenLabs, `AiHostService`) | **Удалена** — не восстанавливать без явного ТЗ. |
| **Gemini Test Player** / связанные клиенты | **Удалены**; автотесты ботов — без Gemini (см. `OperatorPanel.BotTest*.cs`). |
| **`hidlibrary`** | **Пакет убран**; макропад — через клавиатурные хоткеи, не через HID NuGet. |

---

## 7. Что в старых документах может вводить в заблуждение

| Файл | Риск | Действие для Codex |
|------|------|---------------------|
| [`ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md`](ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md) | Упоминание **hidlibrary**, акцент на JSON как основной банк | Сверять с **этим дополнением** и с текущим `.csproj`. |
| [`CODEX_PROGRAM_PRINCIPLE_RU.md`](CODEX_PROGRAM_PRINCIPLE_RU.md) | §7–8: короткий список команд Web Remote и акцент на JSON файлах | Считать **дополненным** таблицами из §2–3 **здесь**; API и БД — по коду `WebRemoteController`, `QuestionProvider`. |
| [`CODEX_OPERATOR_PLAN_RU.md`](CODEX_OPERATOR_PLAN_RU.md) | «Загрузка `questions.json`», финал из `final_questions.json` | На эфире источник — **БД**; JSON актуален как импорт/legacy. |
| [`files/README.md`](../files/README.md) | Версия 2.0, акцент на JSON | Полезен как обзор продукта; **не** как единственный источник по стеку данных. |

---

## 8. Где читать подробные хронологии

Порядок и ссылки собраны в [`ИНСТРУКЦИЯ_СБОРКА_И_АКТУАЛЬНЫЕ_ДОКУМЕНТЫ.md`](ИНСТРУКЦИЯ_СБОРКА_И_АКТУАЛЬНЫЕ_ДОКУМЕНТЫ.md) (**раздел C**). Ключевые:

- [`UPDATED18MARCH.md`](../UPDATED18MARCH.md) — манифест: partial OperatorPanel, SidePanel, Direct Push, Hider pattern.  
- [`UPDATED18MARCH_PHASE2.md`](../UPDATED18MARCH_PHASE2.md) — SidePanel: Push API, Dashboard, настройки, мониторы.  
- [`UPDATED18MARCH_PHASE3.md`](../UPDATED18MARCH_PHASE3.md) — shutdown, WinWinner, Audience, веб-PIN.  
- [`UPDATED18MARCH_PHASE4.md`](../UPDATED18MARCH_PHASE4.md) — удаление AI, сенсорный пульт, локализация, QR, netsh, мульти-SidePanel, SQLite/пресеты, редактор, поздние сессии (суфлёр, BK-фичи и т.д.).

---

## 9. Краткий чек-лист для задачи Codex

1. **Движок / деньги / состояния** → `Core/GameEngine.cs`, `GameState.cs`, пресеты в БД.  
2. **Вопросы** → `QuestionProvider`, `DatabaseService`, миграции из JSON.  
3. **Пульт оператора** → `Views/OperatorPanel*.xaml.cs` (partial), не один файл.  
4. **Второй монитор** → `Views/SidePanel.*`, поиск `ForEachPanel` / `Refresh*`.  
5. **Планшет / браузер** → `Network/WebRemoteController.cs`, `HandleRemoteCommand` в `OperatorPanel`.  
6. **Закрытие процесса** → `App.xaml`, `App.xaml.cs`, `OnClosed`, `AudioManager`, SidePanel `ForceClose`.

---

*Документ предназначен для ИИ-ассистентов (Codex, Cursor и т.д.) и людей, которые обновляют инструкции. Обновляйте §7–8 при крупных изменениях репозитория.*
