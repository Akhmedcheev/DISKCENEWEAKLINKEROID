# 📖 ЭНЦИКЛОПЕДИЯ ПРОЕКТА «СЛАБОЕ ЗВЕНО»
### Weakest Link Software AI Testing Finale
> **Дата составления:** 18 марта 2026  
> **Версия:** Актуальная (по состоянию исходного кода на 18.03.2026)

---

## 📋 ОГЛАВЛЕНИЕ

1. [Обзор проекта](#1-обзор-проекта)
2. [Технологический стек](#2-технологический-стек)
3. [Архитектура и структура файлов](#3-архитектура-и-структура-файлов)
4. [Ядро — Core](#4-ядро--core)
5. [Система состояний (State Machine)](#5-система-состояний-state-machine)
6. [Финансовая математика (Bank Chain)](#6-финансовая-математика-bank-chain)
7. [Система раундов и таймеров](#7-система-раундов-и-таймеров)
8. [Финальная дуэль (Head-to-Head)](#8-финальная-дуэль-head-to-head)
9. [Система вопросов](#9-система-вопросов)
10. [Аналитика и статистика](#10-аналитика-и-статистика)
11. [Экраны ведущего (Host Screens)](#11-экраны-ведущего-host-screens)
12. [Пульт оператора (Operator Panel)](#12-пульт-оператора-operator-panel)
13. [Broadcast и Audience экраны](#13-broadcast-и-audience-экраны)
14. [Сетевая подсистема (Network)](#14-сетевая-подсистема-network)
15. [Web Remote / iPad-пульт](#15-web-remote--ipad-пульт)
16. [MacroPad — аппаратный контроллер](#16-macropad--аппаратный-контроллер)
17. [AI-боты для тестирования](#17-ai-боты-для-тестирования)
18. [Аудио-система](#18-аудио-система)
19. [Дизайн-система (Obsidian Theme)](#19-дизайн-система-obsidian-theme)
20. [Система анимаций](#20-система-анимаций)
21. [Графические ассеты](#21-графические-ассеты)
22. [Система самотестирования (SelfTest)](#22-система-самотестирования-selftest)
23. [Утилиты и вспомогательные инструменты](#23-утилиты-и-вспомогательные-инструменты)
24. [Сборка и запуск](#24-сборка-и-запуск)
25. [Протокол TCP-сообщений](#25-протокол-tcp-сообщений)
26. [Полная карта файлов проекта](#26-полная-карта-файлов-проекта)
27. [Документация проекта](#27-документация-проекта)

---

## 1. Обзор проекта

**«Слабое звено» (Weakest Link Software)** — полнофункциональное настольное WPF-приложение для проведения телевизионной викторины «Слабое звено» (The Weakest Link) в формате, приближённом к реальному эфиру **UK 2020** версии. Проект включает:

- **Пульт оператора** — центральный хаб управления игрой (232 КБ XAML + 311 КБ кодбихайнд — один из самых крупных WPF-файлов в проекте)
- **4 варианта экрана ведущего** — классический, современный, премиум и современный премиум
- **Экран трансляции** (BroadcastWindow) и **экран зрителей** (AudienceScreen)
- **Сетевое управление** через TCP, HTTP (Web Remote для iPad) и UDP (MacroPad)
- **AI-тестирование** через Google Gemini и OpenAI-совместимые API
- **Полная аудио-система** с 34 звуковыми файлами для каждого этапа шоу
- **Встроенная система самодиагностики** (SelfTest) c 7 группами тестов

> [!IMPORTANT]
> Проект создан для реального использования на съёмочных площадках и мероприятиях, а не как учебный пример. Все системы разработаны с учётом отказоустойчивости «на эфире».

---

## 2. Технологический стек

| Компонент | Технология | Версия |
|---|---|---|
| **Платформа** | .NET | 10.0 |
| **UI Framework** | WPF (Windows Presentation Foundation) | — |
| **Язык** | C# | latest |
| **Аудио** | NAudio | 2.2.1 |
| **QR-коды** | QRCoder | 1.7.0 |
| **Сеть** | System.Net (TCP, HTTP, UDP) | встроен |
| **AI** | Google Gemini REST API + OpenAI-совместимый API | — |
| **Сериализация** | System.Text.Json | встроен |
| **Сборка** | dotnet CLI | — |
| **Вывод** | `SuperDist/` (каталог выхода сборки) | — |

**Зависимости NuGet:**
```xml
<PackageReference Include="NAudio" Version="2.2.1" />
<PackageReference Include="QRCoder" Version="1.7.0" />
```

---

## 3. Архитектура и структура файлов

```mermaid
graph TB
    subgraph "Views (UI Layer)"
        OP[OperatorPanel<br/>232KB XAML + 311KB CS]
        HS[HostScreen<br/>4 варианта]
        BW[BroadcastWindow]
        AS[AudienceScreen]
        RS[RoundStatsWindow]
        QE[QuestionEditorWindow]
        DM[DarkMessageBox]
        WW[WinWinner]
    end

    subgraph "Core (Business Logic)"
        GE[GameEngine<br/>795 строк]
        GS[GameState enum<br/>12 состояний]
        QP[QuestionProvider]
        SA[StatsAnalyzer]
        SE[StatsExporter]
        ST[SelfTest<br/>603 строки]
    end

    subgraph "Network (Communication)"
        GServ[GameServer TCP:8888]
        GCli[GameClient TCP]
        WRC[WebRemoteController HTTP:8080]
        MPL[MacroPadListener UDP:44444]
        AIB[AiBotTester]
        GBC[GeminiBotClient]
        GTP[GeminiTestPlayer]
    end

    subgraph "Audio"
        AM[AudioManager]
        LS[LoopStream]
    end

    OP --> GE
    OP --> QP
    OP --> SA
    OP --> GServ
    OP --> WRC
    OP --> MPL
    OP --> AM
    OP --> HS
    OP --> BW
    OP --> AS
    GE --> GS
    HS --> GCli
    BW --> GCli
    AM --> LS
```

### Структура каталогов

```
📁 WEAKEST LINK SOPFTWARE AI TESTERING FINALE/
├── 📁 Core/                    # Ядро приложения
│   ├── GameEngine.cs           # Главный движок (795 строк)
│   ├── GameState.cs            # Enum состояний (12 состояний)
│   ├── SelfTest.cs             # Автотесты (603 строки)
│   ├── 📁 Models/
│   │   ├── QuestionData.cs     # Модель вопроса (JSON)
│   │   ├── QuestionModel.cs    # Модель для редактора
│   │   └── BotDecision.cs      # Решение AI-бота
│   ├── 📁 Services/
│   │   ├── QuestionProvider.cs # Загрузка/выдача вопросов
│   │   └── ColorResourceHelper.cs # Доступ к Color Bible
│   └── 📁 Analytics/
│       ├── StatsAnalyzer.cs    # Аналитика раундов (348 строк)
│       └── StatsExporter.cs    # Экспорт CSV/HTML (178 строк)
├── 📁 Views/                   # UI-слой
│   ├── OperatorPanel.xaml      # Пульт: XAML (232 КБ)
│   ├── OperatorPanel.xaml.cs   # Пульт: Code-behind (311 КБ, 6496 строк)
│   ├── HostScreen.xaml/.cs     # Экран ведущего: Классический
│   ├── HostScreenModern.xaml/.cs      # Экран ведущего: Современный
│   ├── HostScreenPremium.xaml/.cs     # Экран ведущего: Премиум
│   ├── HostScreenModernPremium.xaml/.cs # Экран ведущего: Модерн+Премиум
│   ├── BroadcastWindow.xaml/.cs       # Экран трансляции (38 КБ CS)
│   ├── BroadcastScreen.xaml/.cs       # Альтернативный экран трансляции
│   ├── AudienceScreen.xaml/.cs        # Экран зрителей
│   ├── RoundStatsWindow.xaml/.cs      # Окно статистики раунда
│   ├── QuestionEditorWindow.xaml/.cs  # Редактор вопросов
│   ├── DarkMessageBox.xaml/.cs        # Кастомный тёмный диалог
│   ├── WinWinner.xaml/.cs             # Экран победителя
│   └── 📁 Styles/
│       ├── ObsidianStyles.xaml        # Color Bible (40 КБ)
│       └── UIConstants.xaml           # Размеры/типографика (10 КБ)
├── 📁 Network/                 # Сетевой слой
│   ├── GameServer.cs           # TCP-сервер (149 строк)
│   ├── GameClient.cs           # TCP-клиент (96 строк)
│   ├── WebRemoteController.cs  # HTTP-пульт iPad (488 строк)
│   ├── MacroPadListener.cs     # UDP-слушатель макропада (76 строк)
│   ├── AiBotTester.cs          # OpenAI-совместимый бот (168 строк)
│   ├── GeminiBotClient.cs      # Google Gemini бот (158 строк)
│   └── GeminiTestPlayer.cs     # Gemini AI-игрок (149 строк)
├── 📁 Audio/                   # Аудио-система
│   ├── AudioManager.cs         # Менеджер звука (445 строк)
│   └── LoopStream.cs           # Поток зацикливания (52 строки)
├── 📁 Assets/
│   ├── 📁 Images/              # 31 графический файл
│   └── 📁 Audio/               # 34 аудиофайла
├── App.xaml / App.xaml.cs      # Точка входа
├── Animations.cs               # TransformBehavior (анимации)
├── WeakestLink.csproj          # Файл проекта
├── questions.json              # База вопросов (62 КБ)
├── final_questions.json        # Финальные вопросы (9 КБ)
├── questions_en.json           # Англоязычные вопросы
└── 📁 docs/                    # 36 файлов документации
```

---

## 4. Ядро — Core

### GameEngine ([GameEngine.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Core/GameEngine.cs))

Центральный класс проекта — **795 строк**. Полностью независим от UI и сети. Отвечает за:

| Ответственность | Детали |
|---|---|
| **State Machine** | 12 состояний, валидация переходов через `TransitionTo()` |
| **Денежная цепочка** | Массив `[1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000]` |
| **Управление игроками** | `ActivePlayers` (ObservableCollection), ход по кругу |
| **Статистика** | `PlayerStatistics` — словарь `[Имя][Раунд] → PlayerStats` |
| **Финальная дуэль** | 5 пар вопросов + Sudden Death |
| **Таймеры раундов** | Убывающая длительность: 150 → 140 → 130 → 120 → 110 → 100 → 90 сек |

### PlayerStats — статистика игрока

```csharp
public class PlayerStats
{
    int CorrectAnswers;      // Верные ответы
    int IncorrectAnswers;    // Неверные ответы
    int Passes;              // Пасы
    int BankedMoney;         // Положено в банк (₽)
    int BankPressCount;      // Количество нажатий «БАНК»
    int BurnedByWrongAnswers; // Сгорело из-за неверных ответов
    int ExactDroppedMoney;   // Точная сумма сброшенных чужих денег
}
```

### Ключевые события движка

| Событие | Описание |
|---|---|
| `StateChanged` | Переход между состояниями (с old/new) |
| `BankChanged` | Изменение цепочки, банка раунда, общего банка |
| `MaxBankReached` | Достигнут максимум 50 000 ₽ в раунде |
| `FinalDuelEnded` | Определён победитель финальной дуэли |

---

## 5. Система состояний (State Machine)

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> IntroOpening
    Idle --> RulesExplanation
    Idle --> RoundReady
    Idle --> FinalDuel

    IntroOpening --> IntroNarrative
    IntroNarrative --> PlayerIntro
    PlayerIntro --> RulesExplanation
    RulesExplanation --> RoundReady

    RoundReady --> Playing
    Playing --> RoundSummary
    Playing --> Voting
    RoundSummary --> Voting
    Voting --> Discussion
    Voting --> Elimination
    Discussion --> Reveal
    Discussion --> Elimination
    Reveal --> Elimination
    Elimination --> RoundReady
    Elimination --> FinalDuel
    FinalDuel --> Idle

    note right of Idle: Из любого состояния можно вернуться в Idle
```

### Полный перечень 12 состояний

| # | Состояние | Назначение |
|---|---|---|
| 0 | `Idle` | Ожидание, игра не запущена |
| 1 | `IntroOpening` | Студийное вступление, логотип |
| 2 | `IntroNarrative` | Ведущая представляет шоу |
| 3 | `PlayerIntro` | Представление игроков по именам |
| 4 | `RulesExplanation` | Объяснение правил |
| 5 | `RoundReady` | Таймер установлен, готовность |
| 6 | `Playing` | Идёт раунд, таймер тикает |
| 7 | `RoundSummary` | Итоги раунда перед голосованием |
| 8 | `Voting` | Голосование (45 сек) |
| 9 | `Discussion` | Обсуждение результатов голосования |
| 10 | `Reveal` | Вскрытие голосов с визуализацией |
| 11 | `Elimination` | Выбывание игрока |
| 12 | `FinalDuel` | Финальная дуэль двух оставшихся |

---

## 6. Финансовая математика (Bank Chain)

### Денежная цепочка

| Шаг | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|-----|------|------|------|--------|--------|--------|--------|--------|
| **Сумма** | 1 000 | 2 000 | 5 000 | 10 000 | 20 000 | 30 000 | 40 000 | **50 000** |

### Логика действий

| Действие | Влияние на цепочку | Влияние на банк |
|---|---|---|
| **ВЕРНО** (`CorrectAnswer`) | `CurrentChainIndex++` | Ничего (пока не БАНК) |
| **НЕВЕРНО** (`WrongAnswer`) | Сброс в 0 | Сумма на цепочке → `RoundBurned` (единственный рабочий сброс «не в банк» с пульта; бывший «пас» — то же действие) |
| **ПАС** | — | **Упразднено:** отдельной кнопки, отдельной метрики и вызова `Pass()` в продукте нет. |
| **БАНК** (`Bank`) | Сброс в 0 | `BankChain[index-1]` → `RoundBank` |
| **Автобанк** (шаг 8) | Автосброс в 0 | Автоматически +50 000 в банк |

**Пульт и аналитика:** только **Верно / Неверно / Банк**. Команда веб-пульта `PASS` в столе = `WRONG`. В `StatsAnalyzer` остаточные `PlayerStats.Passes` сливаются в «неверно», отдельный столбец пасов в аналитике не ведётся.

### Особые правила

- **Максимум раунда:** 50 000 ₽ (`MaxRoundBank`), при достижении — событие `MaxBankReached`
- **Префинал (2 игрока):** банк раунда **удваивается** при переносе в общий банк
- **Пустой БАНК:** при `CurrentChainIndex == 0` нажатие БАНК игнорируется

---

## 7. Система раундов и таймеров

| Раунд | Длительность | Примечание |
|-------|-------------|------------|
| 1 | 2:30 (150 сек) | Начинает: по алфавиту |
| 2 | 2:20 (140 сек) | Начинает: сильное звено R1 |
| 3 | 2:10 (130 сек) | Начинает: сильное звено R2 |
| 4 | 2:00 (120 сек) | Начинает: сильное звено R3 |
| 5 | 1:50 (110 сек) | Начинает: сильное звено R4 |
| 6 | 1:40 (100 сек) | Начинает: сильное звено R5 |
| 7 (Префинал) | 1:30 (90 сек) | 2 игрока, банк ×2, без голосования |

### Определение стартового игрока

- **Раунд 1:** по алфавиту
- **Раунды 2+:** сильное звено предыдущего раунда (по `CorrectAnswers` → `BankedMoney`)
- **Fallback:** если данных нет — по совокупности всех раундов, затем по алфавиту

### Синхронизация с метрономом

Каждый раунд имеет настроенную задержку **505 мс** перед стартом таймера, чтобы первый тик совпал с первым ударом метронома в музыкальной подложке (измерено через librosa onset detection).

---

## 8. Финальная дуэль (Head-to-Head)

### Механика

1. **5 пар вопросов** — игроки отвечают по очереди
2. **Автопобеда** — если один не может догнать другого математически
3. **Sudden Death** — при ничье после 5 пар (добавляются пары по одной)
4. Вопросы берутся из `final_questions.json` (перемешиваются при загрузке)
5. **Резервные вопросы** — встроены в код на случай пустой базы

### Структура данных финала

```csharp
List<bool?> Player1FinalScores;  // [true, false, null, null, null]
List<bool?> Player2FinalScores;  // [true, true, null, null, null]
int CurrentFinalQuestionIndex;
bool IsSuddenDeath;
bool IsPlayer1Turn;
string FinalWinner;
```

---

## 9. Система вопросов

### QuestionData — модель вопроса

```json
{
  "Id": 42,
  "Text": "В какой стране находится Мачу-Пикчу?",
  "Answer": "Перу",
  "AcceptableAnswers": "Республика Перу",
  "Round": 3
}
```

### QuestionProvider — провайдер вопросов

- Загрузка из `questions.json` (основные, ~62 КБ) и `final_questions.json` (финальные, ~9 КБ)
- **Защита от повторов:** `HashSet<int> _usedQuestions` — каждый вопрос выдаётся только один раз
- **Валидация базы** (`ValidateDatabase`): проверяет пустые тексты, некорректные раунды, минимум 15 вопросов на раунд, минимум 10 финальных

### Дополнительные базы

| Файл | Описание | Размер |
|------|----------|--------|
| `questions.json` | Основная база вопросов | 62 КБ |
| `questions_en.json` | Англоязычная база | 6 КБ |
| `final_questions.json` | Финальные вопросы | 9 КБ |
| `final_questions_en.json` | Финальные (англ.) | 2 КБ |
| `new_questions_500.json` | Расширенная база (500 шт.) | 103 КБ |

---

## 10. Аналитика и статистика

### StatsAnalyzer ([StatsAnalyzer.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Core/Analytics/StatsAnalyzer.cs))

**348 строк.** Анализ раунда и определение ключевых метрик:

| Метрика | Описание | Формула |
|---------|----------|---------|
| **Сильное звено** | Лучший игрок раунда | `(Correct - Mistakes) × 10000 + BankedMoney` |
| **Слабое звено** | Худший игрок (≠ Сильное) | `ExactDroppedMoney` → `TotalMistakes` → ↑Bank → ↑Correct |
| **Паразит** | Отрицательный вклад | `BankedMoney - ExactDroppedMoney < 0` |
| **Паникёр** | Банкует на малых суммах | Наименьший `AverageBankAmount` |
| **Прогноз выбывания** | Кто скорее всего вылетит | = Слабое звено (с учётом иммунитета) |
| **Эффективность** | % от оборота | `TotalBanked / (TotalBanked + TotalBurned) × 100` |
| **StdDev точности** | Стабильность игрока | Стандартное отклонение % по раундам |

### Система иммунитета

Если «Слабое звено» имеет **0 ошибок** → активируется иммунитет. Прогноз перенаправляется на:
1. Игрока с наибольшим числом ошибок
2. Если все идеальны — на игрока с наименьшим числом ответов

### StatsExporter ([StatsExporter.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Core/Analytics/StatsExporter.cs))

Экспорт в два формата:
- **CSV** — для Excel/Google Sheets (кумулятивная + поращдовая статистика)
- **HTML** — красивый отчёт с тёмной темой (GitHub-стиль) для печати в PDF через `Ctrl+P`

### Обнаружение ничьей при голосовании

```csharp
bool IsTieDetected(Dictionary<string, string> votes)
List<string> GetTiedPlayerNames(Dictionary<string, string> votes)
```

Если ничья — решающий голос у **Сильного звена** раунда.

---

## 11. Экраны ведущего (Host Screens)

Проект содержит **4 варианта** экрана ведущего, каждый — пара XAML + CS:

| Вариант | XAML | CS | Описание |
|---------|------|------|----------|
| **Classic** | 16 КБ | 26 КБ | Базовый экран |
| **Modern** | 13 КБ | 27 КБ | Современный стиль |
| **Premium** | 24 КБ | 26 КБ | С расширенными визуальными эффектами |
| **Modern Premium** | 17 КБ | 19 КБ | Комбинированный |

### Общий API экранов ведущего

Каждый экран реализует одинаковый набор методов (проверяется через HostScreen Parity в SelfTest):

| Метод | Назначение |
|-------|-----------|
| `UpdateQuestion(text, answer, num)` | Показать вопрос и ответ |
| `UpdateTimer(text)` | Обновить таймер |
| `UpdateBank(chainIndex, banked)` | Обновить цепочку и банк |
| `UpdateCurrentPlayer(name)` | Подсветить текущего игрока |
| `ShowRoundSummary(amount)` | Итоги раунда |
| `ShowDiscussion()` | Режим обсуждения |
| `ShowReveal()` | Вскрытие голосов |
| `ShowElimination(name)` | Выбывание игрока |
| `ClearElimination()` | Очистка экрана выбывания |
| `ShowFullBank()` | Полный банк раунда |
| `ShowVotingTimer(text)` | Таймер голосования |
| `SetDuelDisplay(...)` | Финальная дуэль |
| `UpdateDuelDisplay(...)` | Обновление дуэли |
| `UpdateIndicators(...)` | Индикаторы ответов |
| `ShowHostRules(text)` | Правила ведущего |
| `ClearScreen()` | Очистка экрана |
| `ToggleLogoScreen()` / `ShowLogo()` | Логотип шоу |

---

## 12. Пульт оператора (Operator Panel)

**Самый крупный компонент:** 232 КБ XAML + 311 КБ CS (6 496 строк).

### Основные зоны интерфейса

```
┌──────────────────────────────────────────────────────────┐
│                ПУЛЬТ ОПЕРАТОРА                           │
├──────────┬────────────────────────────┬───────────────────┤
│  Левый   │     Центральная область    │  Правая панель    │
│  сайдбар │                            │                   │
│          │  ┌──────────────────────┐   │  QR-код iPad      │
│  Roster  │  │  Контекстные панели  │   │  Лог событий      │
│  Setup   │  │  (SETUP/PLAY/VOTE/   │   │  Web Remote URL   │
│  8 slot  │  │   FINAL/SUMMARY)     │   │  Настройки        │
│          │  └──────────────────────┘   │  DEBUG меню       │
│  Dossier │                            │                   │
│  Photos  │  Timer Hub (круговые      │                   │
│  Bio     │  индикаторы)              │                   │
│          │                            │                   │
│  Chain   │  Кнопки управления         │                   │
│  Display │  ВЕРНО/НЕВЕРНО/ПАС/БАНК   │                   │
└──────────┴────────────────────────────┴───────────────────┘
```

### Smart Roster — карточка игрока

```csharp
public class PlayerSetupItem : INotifyPropertyChanged
{
    int ConsoleNumber;     // Номер пульта (1-8)
    string GameName;       // Короткое имя для движка
    string FullName;       // ФИО для суфлёра ведущего
    string CityDesc;       // Город/профессия для суфлёра
    string PhotoPath;      // Путь к фото
    double CropX, CropY;   // Координаты кропа фото (0-1)
    int Age;               // Возраст
    string Bio;            // Биография
    bool IsLocked;         // Залочен ли слот
}
```

### Контекстные панели

Оператор видит только ту панель, которая актуальна для текущего состояния:

| Панель | Когда отображается | Содержание |
|--------|-------------------|------------|
| `SETUP` | Idle | Добавление игроков, настройки |
| `PLAY` | Playing | ВЕРНО/НЕВЕРНО/ПАС/БАНК, вопросы |
| `VOTE` | Voting/Discussion | Голосование, выбор выбывающего |
| `FINAL` | FinalDuel | Управление дуэлью |
| `SUMMARY` | RoundSummary | Статистика, переход к голосованию |

### QR-код и Web Remote

При запуске генерируется QR-код с URL вида `http://192.168.x.x:8080` для быстрого подключения iPad-пульта.

---

## 13. Broadcast и Audience экраны

### BroadcastWindow ([BroadcastWindow.xaml.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Views/BroadcastWindow.xaml.cs))
- **16 КБ XAML + 38 КБ CS**
- Экран для внешней трансляции (OBS, видеомикшер)
- Подключается как TCP-клиент к GameServer

### AudienceScreen ([AudienceScreen.xaml.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Views/AudienceScreen.xaml.cs))
- **10 КБ XAML + 18 КБ CS**
- Экран для зрителей в зале
- Показывает банк, таймер, текущего игрока

---

## 14. Сетевая подсистема (Network)

### GameServer (TCP, порт 8888)

```csharp
public class GameServer
{
    void Start();                    // Попытка портов: 8888, 8889, 8890, 8891, 8892
    void Broadcast(string message);  // Рассылка всем клиентам
    void Stop();
    int BoundPort { get; }           // Реально занятый порт
}
```

### GameClient (TCP)

```csharp
public class GameClient
{
    event Action<string> MessageReceived;
    event Action Connected;
    event Action Disconnected;
    void Start();   // Автоподключение с retry каждые 3 сек
    void Stop();
}
```

---

## 15. Web Remote / iPad-пульт

### WebRemoteController ([WebRemoteController.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Network/WebRemoteController.cs))

**488 строк.** Встроенный HTTP-сервер на `HttpListener`, порт **8080** (fallback: 8081).

### Эндпоинты

| Путь | Метод | Описание |
|------|-------|----------|
| `/` | GET | Главная страница iPad-пульта (HTML) |
| `/host` | GET | Экран ведущего в браузере (полнофункциональный) |
| `/api/state` | GET | JSON: вопрос, таймер, ответ, банк, isActive |
| `/api/host-state` | GET | JSON: полное состояние для экрана ведущего |
| `/api/command?action=X` | GET | Команда: BANK, CORRECT, WRONG, PASS, NEXT |
| `/test` | GET | Проверка работоспособности |

### Защита от ложных нажатий

Команды `BANK`, `CORRECT`, `WRONG`, `PASS` блокируются (HTTP 403), если игра не в состоянии `Playing` или `FinalDuel`.

### Встроенные HTML-страницы

- **iPad Remote** (`/`) — адаптивный UI с кнопками БАНК/ВЕРНО/НЕВЕРНО/ПАС, таймером и вопросом
- **Host Screen** (`/host`) — полноценный экран ведущего с денежной цепочкой, панелью финальной дуэли и автообновлением через polling (800 мс)

---

## 16. MacroPad — аппаратный контроллер

### MacroPadListener ([MacroPadListener.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Network/MacroPadListener.cs))

**76 строк.** UDP-слушатель на порту **44444** для физического макропада:

- Принимает текстовые команды по UDP
- Преобразует в верхний регистр
- Диспатчит в UI-поток через `Application.Current.Dispatcher.Invoke`
- Поддерживаемые команды: `BANK`, `CORRECT`, `WRONG`, `PASS`, `NEXT`

> [!TIP]
> Макропад программируется через отдельный проект (`6key_software.zip` в корне) и позволяет оператору управлять игрой вслепую без мыши.

---

## 17. AI-боты для тестирования

### Три реализации AI-бота

| Класс | API | Модель по умолчанию | Назначение |
|-------|-----|---------------------|-----------|
| `AiBotTester` | OpenAI-совместимый | `gpt-4o-mini` | Универсальный бот |
| `GeminiBotClient` | Google Gemini REST | `gemini-2.0-flash` | Gemini-клиент |
| `GeminiTestPlayer` | Google Gemini REST | `gemini-2.5-flash` | Основной AI-игрок |

### Формат решения AI

```json
{"action": "answer"|"pass"|"bank", "text": "ответ бота"}
```

### Стратегия AI

- **answer** — если бот уверен в ответе
- **bank** — если ступень цепи высока и есть риск потери
- **pass** — если не знает ответ
- В финальном раунде `bank` невозможен → автозамена на `pass`
- При любой ошибке (сеть, таймаут, невалидный JSON) → безопасный **pass**

---

## 18. Аудио-система

### AudioManager ([AudioManager.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Audio/AudioManager.cs))

**445 строк.** Три независимых аудио-канала:

| Канал | Назначение | Зацикливание |
|-------|-----------|-------------|
| **Основной** (`_outputDevice`) | Фоновые подложки, общая музыка | ✅ (через LoopStream) |
| **One-Shot** (`_oneShotDevice`) | Разовые треки (вступления, стингеры) | ❌ |
| **Crossfade Bed** (`_crossfadeBedDevice`) | Плавное вхождение bed-трека | ✅ |

### Ключевые методы

| Метод | Описание |
|-------|----------|
| `Play(path, loop, startFrom)` | Основное воспроизведение |
| `PlayOneShotAsync(path)` | Разовый трек → Task |
| `PlayOneShotThenGeneralBedWithCrossfadeAsync()` | One-shot → кроссфейд → bed |
| `StartBedWithFadeIn(bed, fadeSeconds)` | Bed с плавным нарастанием |
| `PlayBed(fileName)` | Shortcut для Assets/Audio/ |
| `PlaySystem(fileName)` | Системный звук (однократно) |
| `StopAll()` | Остановка всех каналов |

### LoopStream ([LoopStream.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Audio/LoopStream.cs))

NAudio `WaveStream`-обёртка для бесшовного зацикливания: при достижении конца потока позиция сбрасывается на 0.

### Каталог аудиофайлов (34 файла)

| Файл | Назначение |
|------|-----------|
| `Round_bed_(130..230).mp3` | Подложки раундов (7 треков, разная длительность) |
| `general_bed.mp3` | Универсальная фоновая музыка |
| `Voting_Bed.mp3` | Подложка голосования |
| `walk_of_shame.mp3` | «Прощальный путь» выбывающего |
| `final_round_start.mp3` | Старт финальной дуэли |
| `duel_winner.mp3` | Победа в финале |
| `sudden_death_bed.mp3` | Внезапная смерть |
| `intro_track_1st/2nd/3rd.mp3` | Вступительные треки |
| `voting_dictor_*.mp3` | Голос диктора для голосования |
| `Full_Bank_End.mp3` | Полный банк раунда |

---

## 19. Дизайн-система (Obsidian Theme)

### Color Bible ([ObsidianStyles.xaml](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Views/Styles/ObsidianStyles.xaml)) — 40 КБ

Единая палитра цветов для всего приложения, доступная как из XAML, так и из C# через `ColorResourceHelper`:

#### Нейтральные цвета (Obsidian)

| Токен | Hex | Назначение |
|-------|-----|-----------|
| `ObsidianBg` | `#1E1E1E` | Базовый фон |
| `ObsidianSurface` | `#252525` | Поверхность панелей |
| `ObsidianRaised` | `#333333` | Приподнятые карточки |
| `ObsidianBase` | `#1F1F1F` | Глубокий фон секций |
| `ObsidianDeep` | `#292929` | HUD / статус-бар |
| `ObsidianCard` | `#2D2D2D` | Приподнятая карточка |
| `ObsidianBorder` | `#363636` | Тонкие границы |
| `ObsidianBorderStrong` | `#3D3D3D` | Контрастные границы |
| `ObsidianBorderLight` | `#4D4D4D` | Hover-границы |

#### Текстовые цвета

| Токен | Hex | Назначение |
|-------|-----|-----------|
| `ObsidianTextPrimary` | `#E0E0E0` | Основной текст |
| `ObsidianTextSecondary` | `#999999` | Вторичный текст |
| `ObsidianTextMuted` | `#555555` | Приглушённый |
| `ObsidianTextDisabled` | `#717171` | Отключённый |

#### Семантические цвета

| Токен | Hex | Назначение |
|-------|-----|-----------|
| `ColorSuccess` / `ColorGreen` | `#22C55E` / `#23A559` | Верно |
| `ColorDanger` / `ColorRed` | `#EF4444` / `#DA373C` | Неверно |
| `ColorWarning` | `#F59E0B` | Банк/Предупреждение |
| `ColorInfo` / `ColorBlurple` | `#4F6BED` / `#5865F2` | Информация |
| `ColorGold` | `#FFD700` | Деньги/Банк |
| `ColorOrange` | `#FF8C00` | Предупреждение |
| `ColorTeal` | `#2DD4BF` | Акцент |

#### Игровые тинты

| Токен | Hex | Назначение |
|-------|-----|-----------|
| `TintGreenDark` | `#0D2818` | Темно-зелёный фон |
| `TintRedDark` | `#2D0F0F` | Темно-красный фон |
| `TintBlueDark` | `#0D1B2A` | Темно-синий фон |
| `TintRedAccent` | `#DC2626` | Акцентный красный |
| `TintGreenAccent` | `#16A34A` | Акцентный зелёный |

### UIConstants.xaml — размеры и типографика (10 КБ)

Единые константы для скруглений, отступов, размеров шрифтов.

---

## 20. Система анимаций

### TransformBehavior ([Animations.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Animations.cs))

Attached Property для плавных Y-трансформаций в XAML:

```csharp
TransformBehavior.TargetY  // DependencyProperty
// При изменении → DoubleAnimation с CubicEase (0.4s)
```

Использование в XAML:
```xml
<Border local:TransformBehavior.TargetY="{Binding Offset}"/>
```

---

## 21. Графические ассеты

### Assets/Images/ — 31 файл

| Ассет | Описание |
|-------|----------|
| `BANK.png` / `BANK_NEW.png` | Иконка банка |
| `TIMER.png` / `TIMER_NEW.png` | Иконка таймера |
| `moneytree_blue.png` / `_red.png` | Денежное дерево (синее/красное) |
| `grey_unused.png` | Неактивный элемент |
| `overlay_bank.png` | Оверлей банка |
| `GOOD.png` / `BAD.png` / `NORMAL.png` | Индикаторы состояния |
| `Question_blue/green/red.png` | Индикаторы вопросов |
| `final_blue/green/red.png` | Финальные индикаторы |
| `final_nameplate.png` | Табличка финалиста |
| `logotipka.png` | Логотип шоу |
| `New_Weakest_Link.ico` | Иконка приложения |
| `FIXED_NEW_*` | Обработанные версии ассетов |

---

## 22. Система самотестирования (SelfTest)

### SelfTest ([SelfTest.cs](file:///c:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE/Core/SelfTest.cs))

**603 строки.** 7 групп тестов, запускаемых из DEBUG-меню пульта:

| Группа | Тесты | Что проверяет |
|--------|-------|---------------|
| **State Machine** | ~15 | Полный цикл, Intro-цикл, недопустимые переходы, сброс в Idle |
| **Bank Chain** | ~9 | Рост цепочки, банк, сброс, автобанк, burned money |
| **Round Sequence** | ~7 | Длительности раундов, строгое убывание таймера |
| **Player Elimination** | ~2 | Установка имени, удаление из списка |
| **Final Duel** | ~4 | Переход, 5 слотов, симуляция 5-0 |
| **QuestionProvider** | ~3 | Загрузка, валидация, 50 случайных |
| **HostScreen Parity** | ~20 | Все 4 экрана вызывают одинаковые методы |

### Вывод отчёта

```
═══════════════════════════════════════
  🧪 SELF-TEST: 42 ✅  0 ❌  (42 всего)
═══════════════════════════════════════

✅ State Machine (15/15)
   Все 15 тестов прошли.

✅ Bank Chain (9/9)
   Все 9 тестов прошли.
...
```

---

## 23. Утилиты и вспомогательные инструменты

### Python-скрипты генерации вопросов

| Скрипт | Назначение |
|--------|-----------|
| `add_questions.py` | Добавление вопросов в базу (20 КБ) |
| `add_q_part1.py` | Пакетное добавление ч.1 (40 КБ) |
| `gen_questions.py` | Генерация вопросов |
| `gen_final_questions.py` | Генерация финальных вопросов |
| `merge_questions.py` | Слияние баз вопросов |

### Tools/MetroDetect — анализ аудио

| Файл | Назначение |
|------|-----------|
| `find_first_beat.py` | Поиск первого удара метронома |
| `find_first_beat_r2.py` | Вторая версия |
| `find_metronome_round2.py` | Анализ метронома раунда 2 |
| `analyze_sync.py` | Анализ синхронизации |
| `layout_editor.html` | Визуальный редактор Layout |

---

## 24. Сборка и запуск

### Предварительные требования

- **.NET 10 SDK** (Preview)
- **Windows** (WPF — только Windows)

### Команды

```bash
# Сборка
dotnet build

# Запуск
dotnet run

# Выходной каталог
SuperDist/
```

### Особенности .csproj

- **OutputType:** `WinExe`
- **TargetFramework:** `net10.0-windows`
- **UseWPF:** `true`
- **OutputPath:** `SuperDist/`
- Исключены из сборки: `OLDIES/`, `QuestionEditor/`, `Tools/`, `.snapshots/`, `MainWindow.xaml`
- JSON-файлы вопросов копируются в OutputDir (`PreserveNewest`)
- Все изображения из `Assets/Images/` включены как `Resource`

---

## 25. Протокол TCP-сообщений

Формат: строка, завершённая `\n`. Поля разделены `|`.

| Сообщение | Направление | Описание |
|-----------|------------|----------|
| `STATE\|{GameState}` | Сервер → Клиент | Текущее состояние |
| `SET_STATE\|{GameState}` | Сервер → Клиент | Принудительная смена состояния |
| `QUESTION\|{text}\|{answer}\|{number}` | Сервер → Клиент | Вопрос для ведущего |
| `UPDATE_BANK\|{chainIndex}\|{banked}` | Сервер → Клиент | Обновление банка |
| `DUEL_UPDATE\|{n1}\|{n2}\|{s1}\|{s2}` | Сервер → Клиент | Финальная дуэль (очки через запятую) |
| `ELIMINATE\|{name}` | Сервер → Клиент | Выбывание игрока |
| `CLEAR_ELIMINATION` | Сервер → Клиент | Скрыть экран выбывания |
| `HOST_MESSAGE\|{text}` | Сервер → Клиент | Текст правил/подсказка ведущему |

---

## 26. Полная карта файлов проекта

### Размеры ключевых файлов

| Файл | Строк | КБ | Роль |
|------|-------|-----|------|
| `OperatorPanel.xaml.cs` | **6 496** | **311** | Код пульта оператора |
| `OperatorPanel.xaml` | ~5 000 | **232** | UI пульта |
| `BroadcastWindow.xaml.cs` | ~900 | **38** | Экран трансляции |
| `GameEngine.cs` | **795** | **35** | Движок игры |
| `HostScreen.xaml.cs` | ~600 | **26** | Экран ведущего (Classic) |
| `HostScreenModern.xaml.cs` | ~620 | **27** | Экран ведущего (Modern) |
| `HostScreenPremium.xaml.cs` | ~600 | **26** | Экран ведущего (Premium) |
| `SelfTest.cs` | **603** | **26** | Автотесты |
| `WebRemoteController.cs` | **488** | **26** | HTTP-сервер iPad |
| `AudioManager.cs` | **445** | **18** | Аудио-менеджер |
| `StatsAnalyzer.cs` | **348** | **17** | Аналитика |
| `ObsidianStyles.xaml` | ~800 | **40** | Цветовая палитра |

### Общая статистика проекта

| Метрика | Значение |
|---------|---------|
| **C# файлов** | ~30 |
| **XAML файлов** | ~14 |
| **Python скриптов** | 5 |
| **Аудио файлов** | 34 |
| **Изображений** | 31+ |
| **JSON баз вопросов** | 5 |
| **Файлов документации** | 36 |
| **Общий размер кода** | ~1.2 МБ (C# + XAML) |

---

## 27. Документация проекта

### Каталог docs/ — 36 файлов

| Документ | Описание |
|----------|----------|
| `ARCHITECTURE.md` | Архитектура системы |
| `DOCUMENTATION.md` | Общая документация |
| `QUICKSTART.md` | Быстрый старт |
| `RULES.md` | Правила и конвенции кода |
| `CHEATSHEET.md` | Шпаргалка |
| `GEMINI_ONBOARDING.md` | Onboarding для AI-агентов |
| `ANALYTICS_DOCUMENTATION.md` | Система аналитики |
| `ANALYTICS_MATH_FIX.md` | Исправления математики |
| `VOTING_AND_STATS_SYSTEM.md` | Голосование и статистика |
| `PANIC_BANKER_METRIC.md` | Метрика «Паникёр» |
| `ROUND_PREPARATION_DOCUMENTATION.md` | Подготовка раундов |
| `ELIMINATION_PREDICTION_FIX.md` | Исправление прогнозов |
| `FINAL_ANALYTICS_SYSTEM.md` | Финальная аналитика |
| `NETWORK_FIX_SUMMARY.md` | Исправления сети |
| `FIX_FINAL_DUEL_HOST_SCREEN.md` | Исправление дуэли |
| `FIX-READY-ROUND-JUMP.md` | Исправление перехода раундов |
| `PROGRESS_WL.md` | Прогресс разработки |
| `Project_Progress_Detailed.md` | Детальный прогресс |
| `Project_Status_Report.md` | Статус-отчёт |
| `ИНСТРУКЦИЯ_ПОЛЬЗОВАТЕЛЯ.md` | Пользовательская инструкция (рус.) |
| `СПИСОК СОПТОЯННЫХ РЕПЛИК ВЕДУЩЕГО.txt` | Реплики ведущего |

---

> [!NOTE]
> Эта энциклопедия создана путём полного анализа каждого файла исходного кода проекта на дату 18.03.2026. При внесении изменений в проект рекомендуется обновлять соответствующие разделы.
