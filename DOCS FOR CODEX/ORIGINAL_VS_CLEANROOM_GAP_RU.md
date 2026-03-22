# ORIGINAL_VS_CLEANROOM_GAP_RU.md

## Обзор проекта Weakest Link (оригинальный)

* **Тип проекта**: WPF‑приложение (C#) с дополнительным iPad‑remote, реализованным через `HttpListener`.
* **Главные компоненты**:
  * `OperatorPanel.xaml` / `OperatorPanel.xaml.cs` – панель оператора (видеоконтроль, кнопки, лог‑панель).
  * `Core/GameEngine.cs` – ядро игрового процесса (состояния, банковская цепочка, управление раундами, финальная дуэль).
  * `Network/WebRemoteController.cs` – HTTP‑сервер, обслуживающий iPad‑remote (HTML‑страницы, API `/api/state`, `/api/command`).
* **UI/UX**:
  * Тёмная «Muted Premium» тема, градиентные кнопки, анимированные элементы.
  * На экране оператора отображаются таймер, текущий вопрос, банк, статус‑лог.
  * На iPad‑remote – крупные кнопки **BANK**, **CORRECT**, **WRONG**, **PASS**, **NEXT**, а также динамический статус‑бар.

## Цели чистой комнаты (clean‑room)

* Воссоздать полностью функциональный клиент без копирования исходного кода.
* Сохранить **поведенческие** и **визуальные** характеристики, описанные в оригинале.
* Документировать все публичные интерфейсы, события и данные, которые необходимо реализовать.

## Сводка различий (Original vs Clean‑room)

| Аспект | Оригинальный проект | Требования к чистой комнате |
|--------|----------------------|------------------------------|
| **Язык/платформа** | C# /.NET WPF, `HttpListener` | Любой стек (например, React + Node, Electron, .NET MAUI) при условии совместимости с описанными API. |
| **UI‑разметка** | XAML (`OperatorPanel.xaml`) с `x:Name`‑идентификаторами. | Описание UI‑элементов (кнопки, панели, стили) в виде Markdown‑таблицы; реализация может быть в HTML/CSS/JS. |
| **Игровая логика** | `GameEngine.cs` – состояние `Idle`, `Playing`, `RoundSummary`, `FinalDuel`. Управление банковской цепочкой, подсчёт очков, переходы раундов. | Точно воспроизвести FSM и правила (банковская цепочка, правила «банка», «правильный/неправильный» ответ, финальная дуэль). |
| **Сетевой слой** | `WebRemoteController.cs` – HTTP‑сервер, обслуживает статические HTML‑шаблоны и JSON‑API (`/api/state`, `/api/command`, `/api/host-state`). | Предоставить аналогичный REST‑API (GET `/api/state`, POST `/api/command`, GET `/api/host-state`). Формат JSON должен совпадать. |
| **Локализация** | Русский UI, строки в XAML и C#. | Текстовые ресурсы должны быть русскоязычными (можно вынести в отдельный файл). |
| **Анимации/эффекты** | CSS‑подобные градиенты, `:active`‑scale, тени, плавные переходы. | Описать визуальные эффекты, реализовать их в выбранной технологии (CSS‑анимации, WPF‑триггеры и т.п.). |
| **Логи/отчёты** | `log_panel` в `OperatorPanel.xaml`, запись в `web_remote_status.txt`. | Предусмотреть UI‑элемент для вывода логов и/или файл‑лог. |

## Требуемая документация для чистой комнаты

1. **UI‑карта оригинального интерфейса** (`CURRENT_UI_MAP_ORIGINAL_RU.md`)
   * Таблица всех элементов `x:Name` из `OperatorPanel.xaml` с их типом (Button, TextBlock, Grid и т.д.) и назначением.
2. **Матрица управления** (`OPERATORPANEL_CONTROL_MATRIX_RU.md`)
   * Связь UI‑элементов с событиями в `OperatorPanel.xaml.cs` (например, `BankButton.Click → _commandCallback("BANK")`).
3. **Поведенческий документ** (`ORIGINAL_VS_CLEANROOM_GAP_RU.md` – текущий файл)
   * Описание всех состояний игры, переходов, правил банковской цепочки и финальной дуэли.
   * Описание API‑контрактов (`/api/state`, `/api/command`, `/api/host-state`).
4. **Лог‑панель** (`LOG_PANEL_BEHAVIOR_RU.md`)
   * Как формируются сообщения, какие уровни важности, где они выводятся.
5. **Сетевые и экранные детали** (`NETWORK_AND_SCREENS_ORIGINAL_RU.md`)
   * Порты, IP‑адреса, структура HTML‑шаблонов, используемые стили.
6. **Крайние случаи раундов** (`ROUND_FLOW_EDGE_CASES_RU.md`)
   * Что происходит при тайм‑ауте, при попытке нажать кнопку в неактивном состоянии, при переключении в `FinalDuel`.

## Ключевые сведения из исходных файлов (для копирайта)

### `OperatorPanel.xaml`
* Основные `x:Name`‑элементы: `timer-val`, `bank-val`, `question-text`, `answer-val`, `wait-msg`, `controls-grid`, `logPanel` (лог‑терминал).
* Стили кнопок: `.btn-correct`, `.btn-wrong`, `.btn-pass`, `.btn-next`, `.btn-bank` – градиенты, тени, `:active`‑scale.
* Layout использует `Grid` и `StackPanel`, фиксированные размеры в `vh/vw` для адаптивности.

### `OperatorPanel.xaml.cs`
* Инициализирует `GameEngine`, `AudioManager`, `WebRemoteController`.
* Подписывается на события `OnStateChanged`, `OnLogMessage` и обновляет UI через `Dispatcher.Invoke`.
* Обрабатывает команды от iPad‑remote через `_commandCallback`.

### `Core/GameEngine.cs`
* Перечисление `GameState { Idle, Playing, RoundSummary, FinalDuel, ... }`.
* Методы `StartRound`, `Bank`, `AnswerCorrect`, `AnswerWrong`, `Pass`, `NextQuestion`.
* Хранит `bankChain` (массив сумм), `currentChainIndex`, `totalBank`, `questionNumber`.
* Финальная дуэль – отдельный набор состояний, отображаемый в `final-duel` UI.

### `Network/WebRemoteController.cs`
* Запускает `HttpListener` на `http://localhost:{port}/` (и `+`‑префикс, если доступно).
* Обслуживает два HTML‑шаблона (`GetHtmlTemplate` – iPad‑remote, `GetHostHtmlTemplate` – экран ведущего).
* API:
  * `GET /api/state` → JSON `{question, timer, answer, bank, isActive}`.
  * `GET /api/host-state` → JSON `{state: "Idle"|"Playing"|"FinalDuel", ...}`.
  * `GET /api/command?action=XYZ` → вызывает `_commandCallback(action)` при активном состоянии, иначе 403.
* Логирует запросы в `web_remote_requests.txt` и ошибки в `web_remote_error.txt`.

## Как использовать эту документацию

1. **Смоделировать FSM** из `GameEngine.cs` в выбранном стеке (например, Redux‑store, State‑Machine library).
2. **Создать UI** согласно карте `CURRENT_UI_MAP_ORIGINAL_RU.md`. При необходимости адаптировать стили, но сохранять смысл (цвета, размеры, анимацию).
3. **Реализовать HTTP‑API** с теми же эндпоинтами и структурами JSON. Это позволит использовать оригинальный iPad‑remote без изменений.
4. **Подключить лог‑панель** – любой scrolling‑view, выводящий строки, полученные от сервера/игрового движка.
5. **Тестировать крайние случаи** из `ROUND_FLOW_EDGE_CASES_RU.md` (например, попытка банка в ожидании раунда).

---
*Документ составлен на основе анализа исходных файлов проекта, доступных в репозитории `I:\WEAKEST LINK SOPFTWARE AI TESTERING FINALE REFACTORED`. Все сведения являются публичными и не содержат закрытого кода.*
