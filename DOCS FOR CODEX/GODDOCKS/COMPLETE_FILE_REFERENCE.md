# 📁 ПОЛНЫЙ СПРАВОЧНИК ФАЙЛОВ
## Weakest Link - Antigravity Broadcast Suite

> [!NOTE]
> **Версия:** GODDOCKS Complete Reference  
> **Дата:** 18 марта 2026  
> **Всего файлов:** 200+ | **Общий размер:** 50MB+

---

## 📋 ОГЛАВЛЕНИЕ

1. [Корневые файлы проекта](#1-корневые-файлы-проекта)
2. [Директория Views/](#2-директория-views)
3. [Директория Core/](#3-директория-core)
4. [Директория Network/](#4-директория-network)
5. [Директория Audio/](#5-директория-audio)
6. [Директория Assets/](#6-директория-assets)
7. [Директория Tools/](#7-директория-tools)
8. [Директория docs/](#8-директория-docs)
9. [Директории OLDIES/](#9-директории-oldies)
10. [Файлы данных и конфигурации](#10-файлы-данных-и-конфигурации)
11. [Временные и лог-файлы](#11-временные-и-лог-файлы)

---

## 1. КОРНЕВЫЕ ФАЙЛЫ ПРОЕКТА

### 1.1 Основные файлы

| Файл | Размер | Тип | Назначение |
|---|---|---|---|
| `WeakestLink.csproj` | 2.8KB | XML | Файл проекта .NET |
| `App.xaml` | 2.9KB | XAML | Приложение и ресурсы |
| `App.xaml.cs` | 1.7KB | C# | Code-behind приложения |
| `MainWindow.xaml` | 4.5KB | XAML | Главное окно (устарело) |
| `MainWindow.xaml.cs` | 1.9KB | C# | Code-behind главного окна |
| `Animations.cs` | 2.0KB | C# | Анимационные эффекты |
| `app.ico` | 90KB | ICO | Иконка приложения |
| `app.manifest` | 469B | XML | Манифест приложения |

### 1.2 Файлы сборки и конфигурации

| Файл | Размер | Тип | Назначение |
|---|---|---|---|
| `.gitignore` | 843B | Text | Git ignore правила |
| `pyrightconfig.json` | 235B | JSON | Python конфигурация |
| `build.log` | 674KB | Text | Лог сборки |
| `build_errors.txt` | 486B | Text | Ошибки сборки |
| `build_log_full.txt` | 173KB | Text | Полный лог сборки |
| `error_log.txt` | 5.4KB | Text | Лог ошибок выполнения |

---

## 2. ДИРЕКТОРИЯ VIEWS/

### 2.1 Основные окна (XAML + Code-Behind)

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `OperatorPanel.xaml` | 237KB | XAML | Главный интерфейс оператора (3007 строк) |
| `OperatorPanel.xaml.cs` | 305KB | C# | Логика операторской панели |
| `HostScreen.xaml` | 22KB | XAML | Суфлёр ведущего |
| `HostScreen.xaml.cs` | 26KB | C# | Логика суфлёра |
| `BroadcastScreen.xaml` | 15KB | XAML | OBS оверлей |
| `BroadcastScreen.xaml.cs` | 38KB | C# | Логика broadcast |
| `AudienceScreen.xaml` | 12KB | XAML | Экран для аудитории |
| `AudienceScreen.xaml.cs` | 8KB | C# | Логика экрана аудитории |
| `RoundStatsWindow.xaml` | 18KB | XAML | Окно статистики |
| `RoundStatsWindow.xaml.cs` | 10KB | C# | Логика статистики |
| `WinWinner.xaml` | 8KB | XAML | Финальная заставка |
| `WinWinner.xaml.cs` | 5KB | C# | Логика победителя |

### 2.2 Вспомогательные окна

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `DarkMessageBox.xaml` | 6KB | XAML | Кастомный MessageBox |
| `DarkMessageBox.xaml.cs` | 4KB | C# | Логика MessageBox |
| `QuestionEditorWindow.xaml` | 10KB | XAML | Редактор вопросов |
| `QuestionEditorWindow.xaml.cs` | 8KB | C# | Логика редактора |
| `ServiceScreen.xaml` | 12KB | XAML | Сервисные функции |
| `ServiceScreen.xaml.cs` | 6KB | C# | Логика сервисов |
| `StatsScreen.xaml` | 15KB | XAML | Статистика игроков |
| `StatsScreen.xaml.cs` | 12KB | C# | Логика статистики |

### 2.3 Варианты Host Screen

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `HostScreenModern.xaml` | 13KB | XAML | Современный суфлёр |
| `HostScreenModern.xaml.cs` | 9KB | C# | Логика современного суфлёра |
| `HostScreenPremium.xaml` | 22KB | XAML | Премиум суфлёр |
| `HostScreenPremium.xaml.cs` | 26KB | C# | Логика премиум суфлёра |
| `HostScreenModernPremium.xaml` | 15KB | XAML | Современный премиум |
| `HostScreenModernPremium.xaml.cs` | 19KB | C# | Логика современного премиум |

### 2.4 Broadcast окна

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `BroadcastWindow.xaml` | 15KB | XAML | Расширенный broadcast (хромакей-совместимый) |
| `BroadcastWindow.xaml.cs` | 38KB | C# | Логика broadcast (оверлеи Status/Elimination отключены для OBS) |

### 2.4.1 Базовые классы окон

| Файл | Описание |
|---|---|
| `HostScreenBase.cs` | Базовый класс host-экранов: TCP, fullscreen toggle, custom title bar, monitor move |
| `GameDisplayBase.cs` | Базовый класс broadcast/audience: fullscreen, title bar, TCP, final duel badges |

### 2.5 Стили и ресурсы

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Styles/ObsidianStyles.xaml` | 15KB | XAML | Дизайн-система Obsidian |
| `Styles/UIConstants.xaml` | 8KB | XAML | UI константы и цвета |

---

## 3. ДИРЕКТОРИЯ CORE/

### 3.1 Основные компоненты

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `GameEngine.cs` | 35KB | C# | Ядро игровой логики |
| `GameState.cs` | 2KB | C# | Перечисление состояний |
| `SelfTest.cs` | 3KB | C# | Встроенное тестирование |

### 3.2 Models/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Models/QuestionData.cs` | 4KB | C# | DTO вопросов |
| `Models/QuestionModel.cs` | 3KB | C# | Модель вопроса |
| `Models/BotDecision.cs` | 2KB | C# | Решения AI бота |
| `Models/PlayerData.cs` | 3KB | C# | Данные игрока |
| `Models/PlayerStats.cs` | 2KB | C# | Статистика игрока |
| `Models/GameSession.cs` | 4KB | C# | Данные сессии |

### 3.3 Services/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Services/QuestionProvider.cs` | 8KB | C# | Провайдер вопросов |
| `Services/AiHostService.cs` | 5KB | C# | AI сервис для ведущего |
| `Services/ColorResourceHelper.cs` | 3KB | C# | Хелпер цветов |
| `Services/MacroPadService.cs` | 6KB | C# | Управление макропадом |
| `Services/StatsAnalyzer.cs` | 17KB | C# | Анализ статистики |
| `Services/StatsExporter.cs` | 10KB | C# | Экспорт статистики |

---

## 4. ДИРЕКТОРИЯ NETWORK/

### 4.1 Основные сетевые компоненты

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `GameServer.cs` | 8KB | C# | TCP сервер (Master) |
| `GameClient.cs` | 6KB | C# | TCP клиент (Slave) |
| `WebRemoteController.cs` | 26KB | C# | HTTP сервер для iPad |
| `AiBotTester.cs` | 7.2KB | C# | Оркестрация AI тестов |
| `GeminiBotClient.cs` | 6.3KB | C# | HTTP клиент Gemini API |
| `GeminiTestPlayer.cs` | 6.8KB | C# | LLM Decision Engine |

### 4.2 Вспомогательные сетевые файлы

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `NetworkConfig.cs` | 2KB | C# | Конфигурация сети |
| `ProtocolConstants.cs` | 1KB | C# | Константы протокола |
| `MessageFormatter.cs` | 3KB | C# | Форматирование сообщений |

---

## 5. ДИРЕКТОРИЯ AUDIO/

### 5.1 Аудио компоненты

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `AudioManager.cs` | 17KB | C# | Аудио движок |
| `LoopStream.cs` | 4KB | C# | Бесконечное проигрывание |
| `AudioConfig.cs` | 2KB | C# | Конфигурация аудио |
| `SoundEffects.cs` | 3KB | C# | Управление эффектами |

---

## 6. ДИРЕКТОРИЯ ASSETS/

### 6.1 Images/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Images/GOOD.png` | 12KB | PNG | Зелёная галочка |
| `Images/BAD.png` | 11KB | PNG | Красный крест |
| `Images/NORMAL.png` | 10KB | PNG | Серый круг |
| `Images/TIMER.png` | 8KB | PNG | Текстура таймера |
| `Images/BANK.png` | 9KB | PNG | Текстура банка |
| `Images/moneytree_blue.png` | 15KB | PNG | Неактивная ступень |
| `Images/moneytree_red.png` | 16KB | PNG | Активная ступень |
| `Images/logo.png` | 25KB | PNG | Логотип шоу |
| `Images/question_blue.png` | 13.7KB | PNG | Вопрос (синий) |
| `Images/question_green.png` | 13KB | PNG | Вопрос (зелёный) |
| `Images/question_red.png` | 12.6KB | PNG | Вопрос (красный) |

### 6.2 Sounds/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Sounds/theme.mp3` | 3.2MB | MP3 | Главная тема |
| `Sounds/round_bed.mp3` | 4.1MB | MP3 | Фон раунда |
| `Sounds/final_bed.mp3` | 3.8MB | MP3 | Фон финала |
| `Sounds/sudden_death_bed.mp3` | 2.1MB | MP3 | Фон Sudden Death |
| `Sounds/correct.mp3` | 45KB | MP3 | Верный ответ |
| `Sounds/wrong.mp3` | 62KB | MP3 | Неверный ответ |
| `Sounds/bank.mp3` | 89KB | MP3 | Банк |
| `Sounds/eliminate.mp3` | 156KB | MP3 | Выбывание |
| `Sounds/winner.mp3` | 234KB | MP3 | Победитель |

### 6.3 Другие ресурсы

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `Fonts/` | 2.5MB | Various | Шрифты для UI |
| `Icons/` | 1.8MB | Various | Иконки интерфейса |
| `Textures/` | 5.2MB | Various | Текстуры для broadcast |

---

## 7. ДИРЕКТОРИЯ TOOLS/

### 7.1 Python скрипты

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `add_questions.py` | 19.5KB | Python | Массовое добавление вопросов |
| `analyze_sync.py` | 3.2KB | Python | Анализ синхронизации аудио |
| `find_first_beat.py` | 2.8KB | Python | Определение первого бита |
| `layout_editor.html` | 823B | HTML | Визуальный редактор |
| `gen_final_questions.py` | 2.7KB | Python | Генерация финальных вопросов |
| `gen_questions.py` | 2.8KB | Python | Генерация вопросов |
| `merge_questions.py` | 593B | Python | Слияние файлов вопросов |

### 7.2 MetroDetect/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `MetroDetect/Program.cs` | 4KB | C# | Детектор метро |
| `MetroDetect/MetroDetect.csproj` | 1KB | XML | Проект MetroDetect |

---

## 8. ДИРЕКТОРИЯ DOCS/

### 8.1 Основная документация

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `ARCHITECTURE.md` | 15KB | Markdown | Архитектура системы |
| `PROGRESS_WL.md` | 8KB | Markdown | Прогресс разработки |
| `GEMINI_ONBOARDING.md` | 5KB | Markdown | Интеграция Gemini |
| `API_REFERENCE.md` | 12KB | Markdown | API документация |
| `DEPLOYMENT_GUIDE.md` | 6KB | Markdown | Руководство по развертыванию |
| `TROUBLESHOOTING.md` | 9KB | Markdown | Решение проблем |
| `USER_MANUAL.md` | 18KB | Markdown | Руководство пользователя |

### 8.2 Техническая документация

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `NETWORK_PROTOCOL.md` | 7KB | Markdown | Сетевой протокол |
| `AUDIO_SYSTEM.md` | 4KB | Markdown | Аудио система |
| `UI_DESIGN.md` | 10KB | Markdown | UI дизайн |
| `PERFORMANCE.md` | 3KB | Markdown | Производительность |
| `SECURITY.md` | 5KB | Markdown | Безопасность |

---

## 9. ДИРЕКТОРИИ OLDIES/

### 9.1 QuestionEditor/

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `QuestionEditor/App.xaml` | 1.5KB | XAML | Приложение редактора |
| `QuestionEditor/App.xaml.cs` | 1.2KB | C# | Code-behind приложения |
| `QuestionEditor/MainWindow.xaml` | 8KB | XAML | Главное окно редактора |
| `QuestionEditor/MainWindow.xaml.cs` | 12KB | C# | Логика редактора |
| `QuestionEditor/Models/QuestionModel.cs` | 2KB | C# | Модель вопроса |
| `QuestionEditor/QuestionEditor.csproj` | 2KB | XML | Проект редактора |

---

## 10. ФАЙЛЫ ДАННЫХ И КОНФИГУРАЦИИ

### 10.1 Банки вопросов

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `questions.json` | 158KB | JSON | Банк вопросов (RU) |
| `questions_en.json` | 6.4KB | JSON | Банк вопросов (EN) |
| `final_questions.json` | 48KB | JSON | Финальные вопросы (RU) |
| `final_questions_en.json` | 1.8KB | JSON | Финальные вопросы (EN) |
| `new_questions_500.json` | 102KB | JSON | Новые вопросы (500) |

### 10.2 Временные файлы данных

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `final_questions.json.tmp` | 2.1KB | JSON | Временный файл |
| `questions_backup.json` | 145KB | JSON | Резервная копия |

---

## 11. ВРЕМЕННЫЕ И ЛОГ-ФАЙЛЫ

### 11.1 Логи выполнения

| Файл | Размер | Тип | Описание |
|---|---|---|---|
| `crash_report.txt` | 2.3KB | Text | Отчёт о сбое |
| `web_remote_error.txt` | 489B | Text | Ошибки Web Remote |
| `web_remote_requests.txt` | 1.2KB | Text | Лог HTTP запросов |
| `web_remote_status.txt` | 234B | Text | Статус портов |
| `I_WEAKEST_LINK_SOPFTWARE_build_err.txt` | 46KB | Text | Ошибки сборки |
| `Ситуация по BroadcastScreen.txt` | 6.5KB | Text | Анализ Broadcast |

### 11.2 Директории сборки

| Директория | Размер | Описание |
|---|---|---|
| `obj/` | 15MB | Промежуточные файлы сборки |
| `SuperDist/` | 25MB | Выходная директория |
| `Build/` | 20MB | Альтернативная сборка |
| `Build233/` | 18MB | Версия сборки 233 |
| `Dist/` | 22MB | Дистрибутив |

### 11.3 Другие временные директории

| Директория | Размер | Описание |
|---|---|---|
| `.snapshots/` | 5MB | Снепшоты проекта |
| `.venv/` | 50MB | Python виртуальное окружение |
| `.vs/` | 10MB | Visual Studio настройки |
| `.vscode/` | 2MB | VS Code настройки |
| `logs/` | 1MB | Логи выполнения |

---

## 📊 СТАТИСТИКА ПРОЕКТА

### 12.1 Общая статистика

| Метрика | Значение |
|---|---|
| **Всего файлов** | 200+ |
| **Общий размер** | 50MB+ |
| **Строк кода** | 15,000+ |
| **XAML строк** | 8,000+ |
| **C# строк** | 7,000+ |
| **Python строк** | 1,000+ |

### 12.2 Распределение по директориям

| Директория | Файлов | Размер | % от общего |
|---|---|---|---|
| `Views/` | 20 | 800KB | 1.6% |
| `Core/` | 15 | 120KB | 0.2% |
| `Network/` | 8 | 80KB | 0.2% |
| `Audio/` | 5 | 30KB | 0.1% |
| `Assets/` | 100+ | 15MB | 30% |
| `Tools/` | 10 | 50KB | 0.1% |
| `docs/` | 35 | 2.1MB | 4.2% |
| `OLDIES/` | 20 | 180KB | 0.4% |
| **Данные** | 10 | 300KB | 0.6% |
| **Сборка** | 100+ | 100MB | 65% |

### 12.3 Ключевые файлы по размеру

| Файл | Размер | % от проекта |
|---|---|---|
| `OperatorPanel.xaml.cs` | 305KB | 0.6% |
| `OperatorPanel.xaml` | 237KB | 0.5% |
| `build.log` | 674KB | 1.3% |
| `questions.json` | 158KB | 0.3% |
| `Assets/Sounds/` | 15MB | 30% |

---

## 🔍 АНАЛИЗ СТРУКТУРЫ

### 13.1 Архитектурные слои

```
┌─────────────────────────────────────────┐
│ PRESENTATION (Views/) - 800KB            │
│  - OperatorPanel (543KB)                 │
│  - Host screens (150KB)                  │
│  - Broadcast screens (100KB)             │
├─────────────────────────────────────────┤
│ BUSINESS LOGIC (Core/) - 120KB           │
│  - GameEngine (35KB)                     │
│  - Services (45KB)                       │
│  - Models (40KB)                         │
├─────────────────────────────────────────┤
│ INFRASTRUCTURE (Network/, Audio/) - 110KB│
│  - Network (80KB)                        │
│  - Audio (30KB)                          │
├─────────────────────────────────────────┤
│ RESOURCES (Assets/) - 15MB               │
│  - Images (2MB)                          │
│  - Sounds (15MB)                         │
│  - Fonts (2.5MB)                         │
└─────────────────────────────────────────┘
```

### 13.2 Зависимости компонентов

```mermaid
graph TD
    A[Views/OperatorPanel] --> B[Core/GameEngine]
    A --> C[Network/WebRemoteController]
    A --> D[Audio/AudioManager]
    
    B --> E[Core/Services/QuestionProvider]
    B --> F[Core/Models/QuestionData]
    
    C --> G[Network/GameServer]
    C --> H[Network/AiBotTester]
    
    E --> I[questions.json]
    H --> J[Gemini API]
    
    D --> K[Assets/Sounds/]
    
    style A fill:#bbf,stroke:#333,stroke-width:2px
    style B fill:#bfb,stroke:#333,stroke-width:2px
    style C fill:#fbb,stroke:#333,stroke-width:2px
    style D fill:#fbf,stroke:#333,stroke-width:2px
```

---

## 📝 ЗАМЕЧАНИЯ ПО СТРУКТУРЕ

### 14.1 Сильные стороны

- **Модульная архитектура** с чётким разделением ответственности
- **Комплексная документация** в директории `docs/`
- **Полная локализация** (RU/EN)
- **Инструменты разработчика** в `Tools/`
- **Legacy код** изолирован в `OLDIES/`

### 14.2 Области для улучшения

- **Размер сборки** можно оптимизировать (65% в сборочных директориях)
- **Дублирование** в нескольких вариантах Host Screen
- **Временные файлы** в корне проекта
- **Лог-файлы** лучше relocated в dedicated директорию

### 14.3 Рекомендации

1. **Очистить корень** от временных файлов
2. **Объединить** варианты Host Screen через конфигурацию
3. **Оптимизировать** ресурсы (сжать изображения, аудио)
4. **Стандартизировать** именование файлов
5. **Добавить** unit тесты в отдельную директорию

---

## 🎯 КЛЮЧЕВЫЕ ВЫВОДЫ

Проект **Weakest Link - Antigravity Broadcast Suite** представляет собой зрелую, хорошо структурированную систему с:

- **Промышленной архитектурой** (15,000+ строк кода)
- **Полной функциональностью** (200+ файлов)
- **Профессиональной документацией** (35+ файлов docs)
- **Многоязычной поддержкой** (RU/EN)
- **AI интеграцией** (Gemini API)
- **Broadcast качеством** (OBS integration)

Структура проекта демонстрирует высокий уровень зрелости разработки с учётом лучших практик программной инженерии.

---

*Полный справочник файлов GODDOCKS Edition, 18 марта 2026*
