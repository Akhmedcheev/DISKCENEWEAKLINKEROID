# АРХИТЕКТУРНЫЙ ЧЕЙНДЖЛОГ — СЕССИЯ 4: AI-ВЕДУЩАЯ УДАЛЕНА + СЕНСОРНЫЙ ПУЛЬТ
## 18 марта 2026 года, ночная сессия

> [!IMPORTANT]
> **Контекст документа:** Четвёртая сессия разработки. Принято решение полностью удалить все AI-компоненты из проекта: экспериментальную AI-ведущую (Gemini + ElevenLabs TTS) и AI Gemini тест-плеер. Ресурсы направлены на превращение веб-пульта из простого пульта с 5 кнопками в полноценный сенсорный пульт для управления всей игрой с планшета. Также проведена генеральная чистка: удалён мёртвый код, неиспользуемые зависимости, локализованы все английские строки в интерфейсе оператора, исправлен баг в экране ведущего.

**Оглавление:** Фаза 1 (AI-ведущая) · Фаза 2 (Сенсорный пульт v3.0) · Фаза 3 (Локализация) · Фаза 4 (Мёртвый код) · Фаза 5 (HostScreenPremium баг) · Фаза 6 (Полировка WebRemote) · Фаза 7 (AI Gemini Test) · Фаза 8 (QR-попап, fallback localhost) · Фаза 9 (SidePanel веб-пульт, PIN, netsh, AudienceScreen логотип, пульт голосование) · **Детальная документация по файлам** (список файлов, точные XAML/C#, граничные случаи, цепочки вызовов, Unicode, API) · Итоговая сводка.

---

## Фаза 1 — Полное удаление AI-ведущей

### 1.1 Удалённый файл

- **`Core/Services/AiHostService.cs`** (368 строк) — сервис AI-ведущей «Мария Киселёва»:
  - Gemini API для генерации реплик
  - ElevenLabs TTS для озвучки
  - 10 событий (интро, правила, ответы, банк, голосование, исключение и т.д.)
  - NAudio для потокового воспроизведения
  - ConcurrentQueue + SemaphoreSlim для очереди реплик

### 1.2 Очищенные файлы (все `_aiHost` ссылки удалены)

| Файл | Удалённый код |
|------|---------------|
| `Views/OperatorPanel.xaml.cs` | Поле `_aiHost`, поля `_elevenLabsApiKey`, `_elevenLabsVoiceId` |
| `Views/OperatorPanel.xaml` | Чекбокс `ChkAiHost` («🎙️ AI-ведущая (Мария)») |
| `Views/OperatorPanel.Session.cs` | Обработчик `ChkAiHost_Changed()`, вызовы `OnGameIntroAsync()`, `OnRulesAsync()` |
| `Views/OperatorPanel.Gameplay.cs` | `OnCorrectAnswer()`, `OnWrongAnswerAsync()`, `OnBank()`, `OnRoundStartAsync()` |
| `Views/OperatorPanel.Engine.cs` | `OnFullBankAsync()`, `OnTimeUpAsync()`, `OnRoundResultAsync()` |
| `Views/OperatorPanel.Settings.cs` | `OnVotingStartAsync()`, сохранение/загрузка `ElevenLabsApiKey`, `ElevenLabsVoiceId` |
| `Views/OperatorPanel.Voting.cs` | `OnPlayerEliminatedAsync()` |
| `Views/OperatorPanel.Voting.Film.cs` | `OnPlayerEliminatedAsync()` |

> **Примечание:** `_geminiApiKey` и его сохранение/загрузка в `SettingsData` оставлены — он используется `GeminiTestPlayer` (AI-бот для тестирования).

---

## Фаза 2 — Сенсорный пульт (Web Remote v2.0 → Touch Panel v3.0)

### 2.1 Расширение API `/api/state`

**Было:** 5 полей (`question`, `answer`, `timer`, `bank`, `isActive`)

**Стало:** 19 полей:

| Поле | Тип | Описание |
|------|-----|----------|
| `gameState` | string | Текущий `GameState` (строковое представление) |
| `question` | string | Текст текущего вопроса |
| `answer` | string | Правильный ответ |
| `timer` | string | Таймер (формат `M:SS`) |
| `bank` | string | Банк раунда (форматированный) |
| `totalBank` | string | Общий банк игры (форматированный) |
| `round` | int | Номер текущего раунда |
| `currentPlayer` | string | Имя текущего отвечающего |
| `activePlayers` | string[] | Массив имён активных игроков |
| `chainIndex` | int | Позиция в денежной цепочке |
| `isActive` | bool | `Playing` или `FinalDuel` (совместимость) |
| `isPlaying` | bool | Раунд идёт |
| `isFinalDuel` | bool | Финальная дуэль |
| `isVoting` | bool | `Voting` / `Discussion` / `Reveal` |
| `isRoundReady` | bool | Раунд готов к старту |
| `isIdle` | bool | Ожидание |
| `isPreGame` | bool | `IntroOpening` / `IntroNarrative` / `PlayerIntro` / `RulesExplanation` |
| `finalist1` / `finalist2` | string | Имена финалистов |
| `questionCount` | int | Порядковый номер вопроса |

### 2.2 Новые команды `/api/command`

| Команда | Обработчик в OperatorPanel | Описание |
|---------|---------------------------|----------|
| `START_ROUND` | `BtnPlay_Click` | Запуск таймера раунда |
| `READY` | `BtnReady_Click` | Подготовить следующий раунд |
| `START_VOTING` | `BtnStartVoting_Click` | Начать голосование |
| `START_DUEL` | `BtnStartDuel_Click` | Начать следующую пару в финале |
| `STOP_AUDIO` | `_audioManager?.Stop()` | Экстренная остановка звука |
| `PANIC` | `BtnPanic_Click` | Аварийный стоп всего |

Ранее существовавшие `BANK`, `CORRECT`, `WRONG`, `PASS`, `NEXT` — сохранены.

**Архитектурное решение:** Убрана серверная проверка `isActive` для `BANK/CORRECT/WRONG/PASS` в `WebRemoteController`. Все проверки контекста теперь выполняются в `HandleRemoteCommand()` на стороне OperatorPanel (через проверку `PlayContext.Visibility`, `HeadToHeadPanel.Visibility` и т.д.). Это упрощает серверный код и обеспечивает единую точку валидации.

### 2.3 HTML/CSS/JS — полная замена интерфейса

**Было:** Одна секция с 5 кнопками, скрываемая при `isActive == false`.

**Стало:** 5 контекстных секций, автоматически переключаемых по `GameState`:

| Секция | GameState | Содержимое |
|--------|-----------|------------|
| `sec-idle` | `Idle`, `IntroOpening`, `IntroNarrative`, `PlayerIntro`, `RulesExplanation` | Статус подготовки + бейджи игроков |
| `sec-ready` | `RoundReady` | Кнопка **START O'CLOCK** (зелёная, 34px padding) |
| `sec-playing` | `Playing` | Таймер 64px (красный при ≤10с), вопрос/ответ, **БАНК!**, **ВЕРНО**/**НЕВЕРНО** |
| `sec-voting` | `Voting`, `Discussion`, `Reveal`, `RoundSummary`, `Elimination` | Фаза голосования с динамической меткой + **СЛЕДУЮЩИЙ РАУНД** |
| `sec-final` | `FinalDuel` | Финалисты, вопрос/ответ, **ВЕРНО**/**НЕВЕРНО**, **СЛЕД. ПАРА** |

**HUD (шапка):**
- Логотип «СЛАБОЕ ЗВЕНО»
- Пилюли: **R** (раунд), **БАНК** (раунд), **ИТОГО** (общий)
- Бейдж состояния с цветовой кодировкой:
  - Зелёный (`#004400`) — `PLAYING`
  - Фиолетовый (`#440044`) — `ГОЛОС.`
  - Красный (`#440000`) — `ФИНАЛ`
  - Голубой (`#003344`) — `READY`

**Сервисная панель (низ):**
- **⏹ СТОП АУДИО** — остановка воспроизведения
- **⚠ ПАНИКА** — с подтверждением (`confirm()`)

**Дизайн-решения:**
- `viewport-fit=cover` + `100dvh` для iOS Safari (без белых полос)
- Кнопки ≥28px padding для надёжного касания
- `overflow:hidden` на `<body>` для предотвращения скролла/bounce
- Polling каждые 800мс (баланс отзывчивости и нагрузки)
- Тёмная тема: `#050510` фон, `#0d0d1f` карточки, `#1a1a2e` бордеры

---

## Фаза 3 — Локализация OperatorPanel.xaml

17 английских строк переведены на русский:

| Было (English) | Стало (Русский) |
|----------------|-----------------|
| `Weakest Link - Operator Panel` (Title) | `Слабое Звено — Панель оператора` |
| `WEAKEST LINK` (лого) | `СЛАБОЕ ЗВЕНО` |
| `Operator` (подзаголовок) | `Оператор` |
| `HOST CLASSIC` | `ВЕДУЩИЙ` |
| `HOST MODERN` | `МОДЕРН` |
| `PREMIUM` | `ПРЕМИУМ` |
| `MOD. PREMIUM` | `МОД. ПРЕМИУМ` |
| `📡 BROADCAST` | `📡 ТРАНСЛЯЦИЯ` |
| `🎭 AUDIENCE` | `🎭 ЗРИТЕЛИ` |
| `CHROMA:` | `ХРОМА:` |
| `Green (Classic)` (tooltip) | `Зелёный (классика)` |
| `Blue` (tooltip) | `Синий` |
| `Magenta` (tooltip) | `Пурпурный` |
| `Black` (tooltip) | `Чёрный` |
| `🧪 SELF-TEST` | `🧪 САМОТЕСТ` |
| `DEBUG` | `ОТЛАДКА` |
| `AI Gemini Test` | `AI Gemini тест` |

---

## Фаза 4 — Удаление мёртвого кода

### 4.1 Удалённые файлы

| Файл | Размер | Причина |
|------|--------|---------|
| `Network/AiBotTester.cs` | 7 257 байт | Не используется нигде в проекте. Заменён `GeminiTestPlayer` + `GeminiBotClient` |
| `Animations.cs` | 1 999 байт | Класс `TransformBehavior` не используется ни в одном XAML или CS-файле |

### 4.2 Удалённый NuGet-пакет

```xml
<!-- Удалено из WeakestLink.csproj -->
<PackageReference Include="hidlibrary" Version="3.3.40" />
```

Пакет предназначался для USB-программирования макропада (MINI KeyBoard). Функция так и не была реализована — `MacroPadService.ProgramMacroPadAsync()` является заглушкой. Реальный ввод с макропада идёт через клавиатурные клавиши A–F (обработка в `PreviewKeyDown`).

**Оставшиеся зависимости:** `NAudio 2.3.0` (аудио), `QRCoder 1.7.0` (QR-код для пульта).

---

## Фаза 5 — Исправление бага: HostScreenPremium цепочка

**Проблема:** Off-by-one ошибка в `HostScreenPremium.UpdateBank()`. Подсветка активного шага денежной цепочки была смещена на один шаг вверх.

**Причина:**
```csharp
// БЫЛО (ошибка): arrayIndex = 0-based, targetIndex = 1-based
int arrayIndex = i - 1;
bool isTarget = (targetIndex == arrayIndex);
```

При `targetIndex = 1` (один верный ответ, позиция 1000) подсвечивалась строка 2000. При `targetIndex = 0` (начало) подсвечивалась строка 1000 вместо строки 0 (банк).

**Исправление:**
```csharp
// СТАЛО: 1-based сравнение, как в классическом HostScreen
items.Add(new BankChainItem { Value = 0, Index = 0, IsActive = (targetIndex == 0) });
for (int i = 1; i <= chainLen; i++)
{
    items.Add(new BankChainItem
    {
        Value = _engine.BankChain[i - 1],
        Index = i,
        IsActive = (targetIndex == i)
    });
}
```

Теперь логика идентична `HostScreen.UpdateBank()` (классическая версия), которая работала корректно.

**Файл изменён:** `Views/HostScreenPremium.xaml.cs`

---

## Фаза 6 — Полировка WebRemoteController

- Добавлен `charset=utf-8` к `Content-Type` для `/api/state` (`application/json; charset=utf-8`)
- Добавлен `charset=utf-8` к `Content-Type` для `/test` (`text/plain; charset=utf-8`)
- Упрощён `/test` endpoint: `"Web Remote is Working!"` → `"OK"`

---

## Фаза 7 — Полное удаление AI Gemini Test Player

### 7.1 Удалённые файлы

| Файл | Размер | Назначение |
|------|--------|------------|
| `Network/GeminiTestPlayer.cs` | 6 987 байт | AI-игрок через Google Gemini 2.5 Flash: отправлял вопрос → получал JSON-решение (answer/bank/pass) |
| `Network/GeminiBotClient.cs` | 6 332 байт | Альтернативный HTTP-клиент для Gemini REST API (мёртвый код, не вызывался) |
| `Core/Models/BotDecision.cs` | 554 байт | Модель решения AI-бота (`Action`, `Text`) |

### 7.2 Удалённый код из BotTest.Auto.cs

Метод `ProcessBotTurnAsync()` (90 строк) — цикл AI-решений через `_aiPlayer.MakeMoveAsync()`:
- Запрашивал у Gemini решение по вопросу и позиции в цепочке
- Сравнивал ответ AI с правильным (включая `AcceptableAnswers`)
- Автоматически нажимал БАНК/ВЕРНО/НЕВЕРНО
- Рекурсивно вызывал себя для следующего хода

**Оставлено:** `RunFullAutoBotGameAsync()` и `FindWorstBot()` — автопилот с случайными ботами для QA-тестирования (не использует Gemini).

### 7.3 Очищенные файлы

| Файл | Удалено |
|------|---------|
| `Views/OperatorPanel.xaml.cs` | Поля `_geminiApiKey`, `_aiPlayer` (GeminiTestPlayer), `_isAutoTestRunning` |
| `Views/OperatorPanel.xaml` | Кнопка «AI Gemini тест» (`BtnStartGeminiTest_Click`) |
| `Views/OperatorPanel.BotTest.cs` | Обработчик `BtnStartGeminiTest_Click()`, ссылка `_isAutoTestRunning` в `BtnExitBotTest_Click` |
| `Views/OperatorPanel.Gameplay.cs` | Блок `if (_isAutoTestRunning) _ = ProcessBotTurnAsync();` из `BtnPlay_Click` |
| `Views/OperatorPanel.Session.cs` | `_isAutoTestRunning = false` в `BtnBreakGame_Click` и `BtnCloseSession_Click` |
| `Views/OperatorPanel.Engine.cs` | `_isAutoTestRunning = false` при истечении таймера |
| `Views/OperatorPanel.Settings.cs` | Свойство `GeminiApiKey` из `SettingsData`, сохранение и загрузка |

---

## Фаза 8 — QR-попап и исправление веб-пульта

### 8.1 QR-код: замена иконки на попап

**Было:** `Image` 20×20px внутри `MenuItem` — не отображался (Popup не инициализирован при генерации в конструкторе).

**Стало:** Кнопка **QR** в заголовке → попап 200×200px:

| Элемент | Описание |
|---------|----------|
| `BtnShowQr` | Кнопка в правом верхнем углу тайтлбара |
| `QrPopup` | `Popup` с `StaysOpen="False"`, `PopupAnimation="Fade"`, прижат к кнопке |
| `QrCodeImage` | 200×200px, `NearestNeighbor` для чёткости |
| `TxtQrUrl` | URL пульта под кодом |
| `TxtQrHint` | Красная подсказка при localhost-only режиме |

**Ленивая генерация:** QR генерируется при каждом открытии попапа, а не при старте приложения. После загрузки вызывается `Freeze()` для корректного отображения в WPF.

### 8.2 WebRemoteController: fallback при «Отказано в доступе»

**Проблема:** `HttpListener` на Windows требует прав администратора для прослушивания по LAN-адресу/wildcard-префиксу. Без прав — `Access denied`, веб-пульт не стартует.

**Решение — двухступенчатый запуск:**

```
1. Попытка: localhost + LAN (192.168.x.x) + wildcard (+)
   → Успех: планшет видит пульт по Wi-Fi
2. При Access Denied: fallback → только localhost:8080
   → Пульт работает локально, планшет НЕ видит
```

**Новые методы:**

| Метод | Назначение |
|-------|------------|
| `IsAccessDenied(Exception)` | Проверяет что ошибка — именно «отказано в доступе» (ErrorCode 5 или строка) |
| `IsLocalhostOnly` | Флаг: пульт запущен только на localhost |
| `GetDisplayUrl()` | Возвращает правильный URL для QR (LAN или localhost) |

**В QR-попапе** при `IsLocalhostOnly == true` показывается красная строка:
> «С планшета: запустите от администратора.»

**Для постоянного доступа без прав Admin** — одноразовая команда в CMD (Admin):
```bat
netsh http add urlacl url=http://+:8080/ user=Everyone
```

**Файлы изменены:** `Network/WebRemoteController.cs`, `Views/OperatorPanel.xaml`, `Views/OperatorPanel.xaml.cs`

---

## Фаза 9 — SidePanel настройки, AudienceScreen брендинг, пульт голосования

### 9.1 SidePanel → вкладка «Настройки»: блок веб-пульта

**Добавлены элементы** в `Views/SidePanel.xaml` под секцией голосования:

| Элемент | Назначение |
|---------|-----------|
| `TxtSettingsRemoteUrl` | URL веб-пульта (LAN или localhost) |
| `SidePanelQrImage` | QR-код 160×160px для быстрого подключения с планшета |
| `TxtSettingsRemoteHint` | Красная подсказка если пульт только localhost |
| `TxtSettingsPin` / `BtnApplyPin` | Поле ввода PIN + кнопка применить |
| `BtnNetworkAccess` | Кнопка «Открыть доступ по сети» |
| `TxtNetworkAccessHint` | Пояснение про netsh |

**Новые методы в `SidePanel.xaml.cs`:**
- `RefreshWebRemote(url, isLocalhostOnly, currentPin)` — вызывается из `OperatorPanel` после старта сервера
- `GenerateSidePanelQr(url)` — генерация QR (6px), `Freeze()` для WPF
- `BtnApplyPin_Click` → `OnSettingChanged("Pin", pin)`
- `BtnNetworkAccess_Click` → `OnSettingChanged("NetshAccess", true)`

**В `OperatorPanel.Settings.cs`:**
- `PushSettingsToSidePanel` теперь вызывает `RefreshWebRemote`
- `HandleSidePanelSettingChanged` обрабатывает `"Pin"` (меняет `_webRemote.Pin`) и `"NetshAccess"` (запускает `RunNetshUrlAcl`)
- Новый метод `RunNetshUrlAcl()` — запускает `netsh http add urlacl url=http://+:PORT/ user=Everyone` с UAC-запросом прав

**В `WebRemoteController.cs`:**
- Добавлено публичное свойство `Port` (возвращает `_port`)

**В `OperatorPanel.xaml.cs`:**
- После успешного старта сервера вызывается `_sidePanel?.RefreshWebRemote(...)`

### 9.2 AudienceScreen — постоянный логотип

**Добавлен** `Border` с `StackPanel` в правый верхний угол `AudienceScreen.xaml`:
- `⬡ СЛАБОЕ ЗВЕНО` — `FontFamily="Arial Black"`, `FontSize="28"`, `Foreground="#FFD700"`
- `Opacity="0.25"` — ненавязчивый watermark, всегда видимый

### 9.3 Сенсорный пульт — секция голосования

**Расширена HTML-секция `sec-voting`** в `WebRemoteController.GetHtmlTemplate()`:

**Phase stepper (4 кнопки):**

| Кнопка | Команда |
|--------|--------|
| ① VOTE | `START_VOTING` |
| ② END | `END_VOTING` |
| ③ REVEAL | `REVEAL` |
| ④ VERDICT | `VERDICT` |

Активная фаза подсвечивается, прошедшие dim'ятся.

**Сетка игроков** (показывается в фазах Discussion/Reveal/Elimination):
- Двухколонная сетка кнопок с именами активных игроков
- Нажатие → фиолетовая подсветка выбранного
- Кнопка «ИСКЛЮЧИТЬ» появляется после выбора, требует confirm
- Команда `ELIMINATE_PLAYER:{имя}` → выбирает нужный item в `EliminationComboBox`

**Новые команды в `HandleRemoteCommand`:**
- `END_VOTING` → `BtnEndVoting_Click`
- `REVEAL` → `BtnReveal_Click`
- `VERDICT` → `BtnHotDiscussion_Click`
- `ELIMINATE_PLAYER:{name}` (default case, prefix match)

**Исправление в `WebRemoteController`:**
- Команды с payload (`ELIMINATE_PLAYER:Иван`) теперь корректно передаются: только verb до `:` приводится к UPPER, payload сохраняет регистр
- `Uri.UnescapeDataString` для корректного декодирования имён игроков из URL

---

## Детальная документация по файлам (до мелочей)

### Файлы, затронутые в сессии (полный список)

| Файл | Действие | Строки/области |
|------|----------|----------------|
| `Core/Services/AiHostService.cs` | **УДАЛЁН** | — |
| `Network/AiBotTester.cs` | **УДАЛЁН** | — |
| `Animations.cs` | **УДАЛЁН** | — |
| `Network/GeminiTestPlayer.cs` | **УДАЛЁН** | — |
| `Network/GeminiBotClient.cs` | **УДАЛЁН** | — |
| `Core/Models/BotDecision.cs` | **УДАЛЁН** | — |
| `WeakestLink.csproj` | Изменён | Удалён `hidlibrary` |
| `Network/WebRemoteController.cs` | Изменён | См. ниже |
| `Views/OperatorPanel.xaml` | Изменён | Title, лого, кнопки, QR-попап |
| `Views/OperatorPanel.xaml.cs` | Изменён | WebRemote, stateProvider, HandleRemoteCommand, BtnShowQr, GenerateQrCode, _remoteUrl |
| `Views/OperatorPanel.Session.cs` | Изменён | Удалены AI/Gemini вызовы |
| `Views/OperatorPanel.Gameplay.cs` | Изменён | Удалены AI вызовы, ProcessBotTurnAsync |
| `Views/OperatorPanel.Engine.cs` | Изменён | Удалены AI/Gemini вызовы |
| `Views/OperatorPanel.Settings.cs` | Изменён | HandleSidePanelSettingChanged (Pin, NetshAccess), PushSettingsToSidePanel, RunNetshUrlAcl |
| `Views/OperatorPanel.Voting.cs` | Изменён | Удалён OnPlayerEliminatedAsync |
| `Views/OperatorPanel.Voting.Film.cs` | Изменён | Удалён OnPlayerEliminatedAsync |
| `Views/OperatorPanel.BotTest.cs` | Изменён | Удалён BtnStartGeminiTest_Click |
| `Views/OperatorPanel.BotTest.Auto.cs` | Изменён | Удалён ProcessBotTurnAsync |
| `Views/OperatorPanel.Shell.cs` | Изменён | BtnEliminate, BtnStartVoting и др. (состояния кнопок) |
| `Views/HostScreenPremium.xaml.cs` | Изменён | UpdateBank — исправлен targetIndex |
| `Views/SidePanel.xaml` | Изменён | Блок ВЕБ-ПУЛЬТ, PIN, BtnNetworkAccess |
| `Views/SidePanel.xaml.cs` | Изменён | RefreshWebRemote, GenerateSidePanelQr, BtnApplyPin_Click, BtnNetworkAccess_Click, using QRCoder/IO/Imaging |
| `Views/AudienceScreen.xaml` | Изменён | Постоянный логотип Border |

---

### Phase 8 — Точные фрагменты

**OperatorPanel.xaml — QR-кнопка и попап:**
```xml
<Button x:Name="BtnShowQr" Content="QR" Click="BtnShowQr_Click"
        Background="Transparent" Foreground="{StaticResource ObsidianTextSecondary}"
        ... />
<Popup x:Name="QrPopup" Placement="Bottom" PlacementTarget="{Binding ElementName=BtnShowQr}"
       StaysOpen="False" AllowsTransparency="True" PopupAnimation="Fade">
  ...
  <Image x:Name="QrCodeImage" Width="200" Height="200"
         RenderOptions.BitmapScalingMode="NearestNeighbor"/>
  <TextBlock x:Name="TxtQrUrl" Foreground="#aaa" FontSize="12" .../>
  <TextBlock x:Name="TxtQrHint" Foreground="#c44" FontSize="10" ... MaxWidth="220"/>
  <!-- статично: PIN: 0000 -->
</Popup>
```

**OperatorPanel.xaml.cs — ключевые моменты:**
- `_remoteUrl` — строка, заполняется после `_webRemote.Start()` из `GetDisplayUrl()`.
- `BtnShowQr_Click`: при открытии попапа — если `url` пустой, `TxtQrUrl.Text = "Веб-пульт не запущен"` (Unicode: `\u0412\u0435\u0431-\u043F\u0443\u043B\u044C\u0442 \u043D\u0435 \u0437\u0430\u043F\u0443\u0449\u0435\u043D`).
- `GenerateQrCode(string url)`: `PngByteQRCode.GetGraphic(8)`, `BitmapCacheOption.OnLoad`, `Freeze()` перед return; при ошибке — `Log("Ошибка QR: ...")`, return `null`.

**WebRemoteController.cs — нормализация команды:**
```csharp
string action = System.Uri.UnescapeDataString(request.QueryString["action"] ?? "");
int colonIdx = action.IndexOf(':');
string normalizedAction = colonIdx >= 0
    ? action.Substring(0, colonIdx).ToUpper() + action.Substring(colonIdx)
    : action.ToUpper();
```

---

### Phase 9 — Точные атрибуты и код

**SidePanel.xaml — блок ВЕБ-ПУЛЬТ (полный фрагмент):**
- Разделитель: `Border Height="1" Background="{StaticResource ObsidianBorder}" Margin="0,0,0,16"`.
- Заголовок: `Text="ВЕБ-ПУЛЬТ"`, `FontSize="10"`, `FontWeight="Bold"`, `Margin="0,0,0,8"`.
- Карточка: `Background="{StaticResource ObsidianCard}" CornerRadius="8" Padding="12" BorderBrush/BorderThickness="1" Margin="0,0,0,10"`.
- `TxtSettingsRemoteUrl`: `Text="Не запущен"`, `FontSize="13"`, `FontWeight="Bold"`, `TextWrapping="Wrap"`, `Margin="0,0,0,8"`.
- `SidePanelQrImage`: `Width="160" Height="160"`, `HorizontalAlignment="Center"`, `RenderOptions.BitmapScalingMode="NearestNeighbor"`, `Margin="0,0,0,8"`.
- `TxtSettingsRemoteHint`: `Foreground="#c44"`, `FontSize="10"`, `TextWrapping="Wrap"`, `Visibility="Collapsed"` по умолчанию.
- PIN: заголовок `"PIN-КОД ПУЛЬТА"`. `TxtSettingsPin`: `Text="0000"`, `FontSize="20"`, `FontWeight="Bold"`, `MaxLength="8"`, `Padding="8,4"`, `VerticalContentAlignment="Center"`.
- `BtnApplyPin`: `Content="✓"`, `Width="36" Height="36"`, `Margin="6,0,0,0"`, `FontSize="16"`, `Background="{StaticResource ObsidianAccentTeal}"`, `Foreground="White"`.
- `BtnNetworkAccess`: `Content="🌐  Открыть доступ по сети"`, `Height="36"`, `FontSize="12"`, `Background="#1a3a1a"`, `Foreground="#88ff88"`, `BorderBrush="#336633"`.
- `TxtNetworkAccessHint`: `Text="Выполнит netsh urlacl от имени администратора — один раз, навсегда."`, `FontSize="10"`.

**SidePanel.xaml.cs — сигнатуры и поведение:**
- `void RefreshWebRemote(string url, bool isLocalhostOnly, string currentPin)` — вызывается в UI-потоке через `Dispatcher.Invoke`. При пустом `url`: `TxtSettingsRemoteUrl.Text = "Не запущен"` (`\u041D\u0435 \u0437\u0430\u043F\u0443\u0449\u0435\u043D`). При `isLocalhostOnly`: подсказка «Только localhost. Для планшета — кнопка ниже.» (`\u0422\u043e\u043b\u044c\u043a\u043e localhost...`). `currentPin ?? "0000"` в текстбокс.
- `BitmapImage? GenerateSidePanelQr(string url)` — `QRCodeGenerator.ECCLevel.Q`, `GetGraphic(6)` (меньше чем в OperatorPanel 8 — картинка 160px). `using var` для generator/codeData/qrCode/ms. При исключении — return `null` (без логирования).
- `BtnApplyPin_Click`: `pin = TxtSettingsPin?.Text?.Trim() ?? "0000"`; если `string.IsNullOrEmpty(pin)` → `pin = "0000"`. Один вызов `OnSettingChanged?.Invoke("Pin", pin)`.

**OperatorPanel.Settings.cs:**
- `HandleSidePanelSettingChanged("Pin", value)`: `_webRemote.Pin = value?.ToString() ?? "0000"`, лог «Смена PIN пульта: …», `return` (без `SaveSettings()` — PIN не сохраняется в JSON).
- `HandleSidePanelSettingChanged("NetshAccess", true)`: вызов `RunNetshUrlAcl()`, `return`.
- `RunNetshUrlAcl()`: порт = `_webRemote?.Port ?? 8080`. `ProcessStartInfo`: `FileName = "netsh"`, `Arguments = "http add urlacl url=http://+:{port}/ user=Everyone"`, `Verb = "runas"`, `UseShellExecute = true`, `CreateNoWindow = true`. `WaitForExit(10000)`. Успех: лог «✅ netsh urlacl выполнен для … Перезапустите приложение для полного доступа.» Ошибка: лог «⚠ netsh ошибка: …».

**AudienceScreen.xaml — логотип:**
- `Border Grid.ColumnSpan="2" HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,30,50,0"`.
- `StackPanel Orientation="Horizontal" Opacity="0.25"`.
- Внутри: `TextBlock Text="⬡" Foreground="#FFD700" FontSize="28" Margin="0,0,8,0"`; `TextBlock Text="СЛАБОЕ ЗВЕНО" FontFamily="Arial Black" FontSize="28" FontWeight="ExtraBold" Foreground="#FFD700"`.

**WebRemoteController — секция голосования (HTML):**
- Phase stepper: 4 кнопки с id `btn-startvote`, `btn-endvote`, `btn-reveal`, `btn-verdict`. Стили: `grid-template-columns:repeat(4,1fr)`, `gap:6px`, `padding:14px 4px`, `font-size:13px`.
- Блок игроков: `id="vote-players-card"`, внутри `id="vote-player-grid"` (grid 1fr 1fr, gap 8px), `id="vote-selected"` (показ выбранного имени), `id="btn-elim-confirm"` (изначально `display:none`).
- JS: `_voteTarget` — глобальная строка выбранного игрока. `selectVotePlayer(name)` — подсветка кнопки `data-name===name` градиентом `#8800aa,#550077`, обновление `vote-selected`, показ `btn-elim-confirm`. `confirmEliminate()` — `confirm("Исключить …?")`, затем `cmd('ELIMINATE_PLAYER:'+_voteTarget)`, сброс выбора и скрытие кнопки. `updateVotePhaseButtons(gs)` — объект `phases`: `RoundSummary:0`, `Voting:1`, `Discussion:2`, `Reveal:3`, `Elimination:3`; активная кнопка — `btn-action`, прошедшие — `btn-correct`, будущие — `btn-neutral`; `vote-players-card` показывается только при `Discussion`/`Reveal`/`Elimination`.

**OperatorPanel.xaml.cs — HandleRemoteCommand для голосования:**
- `ELIMINATE_PLAYER:{name}`: поиск в `EliminationComboBox.Items` сначала по `EliminationComboItem` с `Name == targetName`, затем по `string`. При нахождении — `EliminationComboBox.SelectedItem = item`, лог «Пульт: выбран {targetName}». Само исключение выполняется отдельной кнопкой ELIMINATE на панели оператора (пульт только выбирает кандидата в комбобоксе).

---

### Граничные случаи и валидация

| Ситуация | Поведение |
|----------|-----------|
| Веб-пульт не запущен (порт занят / исключение при Start) | `_remoteUrl` остаётся пустым. QR-попап: «Веб-пульт не запущен», изображение пустое. SidePanel: «Не запущен», QR пустой. |
| PIN пустой в SidePanel | `BtnApplyPin_Click`: подстановка `"0000"`. |
| `RefreshWebRemote` с `url == null` | Текст «Не запущен», `SidePanelQrImage.Source = null`. |
| `RunNetshUrlAcl` при отказе UAC | Исключение, лог «netsh ошибка: …» (обычно «Отменено пользователем»). |
| Команда `ELIMINATE_PLAYER:Несуществующий` | В switch default: item не найден, лог не пишется, комбобокс не меняется. |
| Имя игрока с спецсимволами в URL | `encodeURIComponent(a)` в JS; на сервере `Uri.UnescapeDataString` восстанавливает строку. |
| SidePanel открыт до старта WebRemote | При первом `PushSettingsToSidePanel()` (после LoadSettings) вызов `RefreshWebRemote` только если `_webRemote != null`; иначе блок веб-пульта остаётся с «Не запущен» до следующего Push (например после сохранения настроек). |

---

### Цепочки вызовов (call flow)

**Старт приложения → отображение URL/QR на Мониторе 2:**
1. `OperatorPanel` constructor → создание `_webRemote`, `_webRemote.Start()`.
2. После успешного Start: `_remoteUrl = _webRemote.GetDisplayUrl()`, `RemoteLinkText.Text = _remoteUrl`, `_sidePanel?.RefreshWebRemote(_remoteUrl, IsLocalhostOnly, Pin)`.
3. `SidePanel.RefreshWebRemote` (в Dispatcher): обновление `TxtSettingsRemoteUrl`, `TxtSettingsPin`, `TxtSettingsRemoteHint`, генерация QR через `GenerateSidePanelQr`, присвоение `SidePanelQrImage.Source`.

**Изменение PIN с SidePanel:**
1. Пользователь вводит PIN, жмёт ✓ → `BtnApplyPin_Click` → `OnSettingChanged("Pin", pin)`.
2. `OperatorPanel.HandleSidePanelSettingChanged("Pin", pin)` → `_webRemote.Pin = pin`, Log, return (SaveSettings не вызывается).

**Открытие доступа по сети:**
1. `BtnNetworkAccess_Click` → `OnSettingChanged("NetshAccess", true)`.
2. `HandleSidePanelSettingChanged("NetshAccess", true)` → `RunNetshUrlAcl()` → Process netsh с Verb runas. После успешного выполнения пользователь должен перезапустить приложение, чтобы HttpListener поднялся с полным набором префиксов.

**Голосование с пульта — исключение игрока:**
1. На пульте: выбор игрока в сетке → `selectVotePlayer(name)` → появление кнопки «ИСКЛЮЧИТЬ» → confirm → `cmd('ELIMINATE_PLAYER:'+name)`.
2. `WebRemoteController`: GET `/api/command?action=ELIMINATE_PLAYER%3A%D0%98%D0%B2%D0%B0%D0%BD` → нормализация → `_commandCallback("ELIMINATE_PLAYER:Иван")`.
3. `HandleRemoteCommand`: default branch → поиск в `EliminationComboBox.Items` → `EliminationComboBox.SelectedItem = item`. Оператор на основной панели нажимает ELIMINATE для фактического исключения.

---

### Unicode-строки в коде (для поиска и замены)

| Значение в коде (C#) | Расшифровка |
|----------------------|-------------|
| `\u0412\u0435\u0431-\u043F\u0443\u043B\u044C\u0442 \u043D\u0435 \u0437\u0430\u043F\u0443\u0449\u0435\u043D` | Веб-пульт не запущен |
| `\u0421 \u043F\u043B\u0430\u043D\u0448\u0435\u0442\u0430: \u0437\u0430\u043F\u0443\u0441\u0442\u0438\u0442\u0435 \u043E\u0442 \u0430\u0434\u043C\u0438\u043D\u0438\u0441\u0442\u0440\u0430\u0442\u043E\u0440\u0430.` | С планшета: запустите от администратора. |
| `\u041D\u0435 \u0437\u0430\u043F\u0443\u0449\u0435\u043D` | Не запущен |
| `\u0422\u043e\u043b\u044c\u043a\u043e localhost. \u0414\u043b\u044f \u043f\u043b\u0430\u043d\u0448\u0435\u0442\u0430 \u2014 \u043a\u043d\u043e\u043f\u043a\u0430 \u043d\u0438\u0436\u0435.` | Только localhost. Для планшета — кнопка ниже. |
| `\u0421\u043c\u0435\u043d\u0430 PIN \u043f\u0443\u043b\u044c\u0442\u0430:` | Смена PIN пульта: |
| `\u041F\u0443\u043b\u044c\u0442: \u0432\u044b\u0431\u0440\u0430\u043d` | Пульт: выбран |
| `\u2705 netsh urlacl \u0432\u044b\u043f\u043e\u043b\u043d\u0435\u043d ... \u041f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u0435 \u043f\u0440\u0438\u043b\u043e\u0436\u0435\u043d\u0438\u0435 ...` | ✅ netsh urlacl выполнен ... Перезапустите приложение ... |
| `\u26a0 netsh \u043e\u0448\u0438\u0431\u043a\u0430:` | ⚠ netsh ошибка: |

---

### API и зависимости

**Endpoint `/api/command`:**
- Метод: GET.
- Параметр: `action` (обязательный) — строка команды. Для команд с payload: `action=ELIMINATE_PLAYER%3A%D0%98%D0%B2%D0%B0%D0%BD` (URL-encoded). Ответ: HTTP 200, тело `"OK"`.
- Обработка: `request.QueryString["action"]` декодируется через `Uri.UnescapeDataString`, затем нормализация регистра (verb до `:` — Upper, остальное без изменений). Вызов `_commandCallback(normalizedAction)` в UI-потоке через `Application.Current.Dispatcher.Invoke`.

**Новые/используемые `using` в изменённых файлах:**
- `Views/SidePanel.xaml.cs`: добавлены `System.IO`, `System.Windows.Media.Imaging`, `QRCoder` (для `GenerateSidePanelQr` и `RefreshWebRemote`).
- `Views/OperatorPanel.xaml.cs`: без новых using (QRCoder, BitmapImage, IO уже были для QR в попапе).

**NuGet:** используется `QRCoder` (версия из .csproj) в `OperatorPanel.xaml.cs` и `SidePanel.xaml.cs`.

---

## Итоговая сводка сессии

| Фаза | Статус | Файлы |
|------|--------|-------|
| 1: AI-ведущая удалена | ✅ | AiHostService.cs (удалён), OperatorPanel.xaml/xaml.cs, Session.cs, Gameplay.cs, Engine.cs, Settings.cs, Voting.cs, Voting.Film.cs |
| 2: Сенсорный пульт v3.0 | ✅ | OperatorPanel.xaml.cs, WebRemoteController.cs |
| 3: Локализация UI | ✅ | OperatorPanel.xaml |
| 4: Мёртвый код | ✅ | AiBotTester.cs (удалён), Animations.cs (удалён), WeakestLink.csproj |
| 5: Баг HostScreenPremium | ✅ | HostScreenPremium.xaml.cs |
| 6: Полировка WebRemote | ✅ | WebRemoteController.cs |
| 7: AI Gemini Test удалён | ✅ | GeminiTestPlayer.cs, GeminiBotClient.cs, BotDecision.cs (удалены), BotTest.Auto.cs, BotTest.cs, Gameplay.cs, Session.cs, Engine.cs, Settings.cs, OperatorPanel.xaml/xaml.cs |
| 8: QR-попап + WebRemote fallback | ✅ | WebRemoteController.cs, OperatorPanel.xaml, OperatorPanel.xaml.cs |
| 9: SidePanel веб-пульт + PIN + netsh | ✅ | SidePanel.xaml/cs, OperatorPanel.Settings.cs, WebRemoteController.cs |
| 9: AudienceScreen логотип | ✅ | AudienceScreen.xaml |
| 9: Пульт — секция голосования | ✅ | WebRemoteController.cs (HTML+JS), OperatorPanel.xaml.cs |

| Метрика | Значение |
|---------|----------|
| Файлов удалено | 6 (`AiHostService.cs`, `AiBotTester.cs`, `Animations.cs`, `GeminiTestPlayer.cs`, `GeminiBotClient.cs`, `BotDecision.cs`) |
| Файлов изменено | 13 |
| NuGet-пакетов удалено | 1 (`hidlibrary`) |
| Строк кода удалено | ~650+ |
| Новых API-полей | 14 |
| Новых команд пульта | 10 (START_ROUND, READY, START_VOTING, END_VOTING, REVEAL, VERDICT, START_DUEL, STOP_AUDIO, PANIC, ELIMINATE_PLAYER:name) |
| Строк локализовано | 17 |
| Багов исправлено | 2 (off-by-one в цепочке Premium; QR не отображался) |

**Сборка:** 0 ошибок, 288 предупреждений (CA1416).

---

## Сессия 5 — Суфлёр, кнопки-тоглеры, перемещение окон по мониторам
### 18 марта 2026, дневная/вечерняя сессия

---

### 5.1 Суфлёр: отображение допустимых ответов на HostScreen

**Проблема:** ведущая видела только основной ответ на вопрос, но не видела допустимые варианты (`AcceptableAnswers`).

**Решение:** в `OperatorPanel.Gameplay.cs` формируется `answerForHost`:
```csharp
string answerForHost = string.IsNullOrWhiteSpace(_currentQuestion.AcceptableAnswers)
    ? _currentQuestion.Answer
    : $"{_currentQuestion.Answer} ({_currentQuestion.AcceptableAnswers})";
```
Передаётся во все 4 варианта HostScreen и в `_server.Broadcast("QUESTION|...|{answerForHost}|...")`.

---

### 5.2 Суфлёр: автоматические подсказки ведущей (teleprompter)

Существующий механизм `ShowHostRules` / `HostRulesOverlay` используется как телесуфлёр. Добавлены `_server.Broadcast("HOST_MESSAGE|...")` в ключевых точках:

| Событие | Текст |
|---|---|
| Начало раунда | "Раунд N. Начинаем с {игрок}. Время пошло!" |
| Голосование открыто | "Голосование начинается. Кого считаете слабым звеном?" |
| Голосование закрыто | "Голосование закончено. Пора узнать, кто слабое звено." |
| Вердикт | "По результатам голосования... Пришло время объявить вердикт." |
| Выбывание | "{имя} — вы самое слабое звено. Прощайте." |
| Итог раунда | "В этом раунде вы заработали {N} ₽. Общий фонд: {M} ₽." |
| Дуэль | промт с именами финалистов |
| Sudden Death | промты в зависимости от ситуации |

**Файлы:** `OperatorPanel.Voting.cs`, `OperatorPanel.Engine.cs`, `OperatorPanel.Gameplay.cs`

---

### 5.3 Суфлёр: мессенджер оператора в SidePanel

Добавлена секция **СУФЛЁР** во вкладку Live в `SidePanel.xaml`:
- Кнопка вкл/выкл режима суфлёра (`BtnSidePanelPrompterToggle`) — серая в выкл, бирюзовая во вкл
- Текстовое поле `TxtPrompterMessage` (AcceptsReturn, 64px)
- Кнопка **▶ ОТПРАВИТЬ ТЕКСТ** — отправляет произвольный текст на экран ведущей
- Кнопка **✕** — очищает экран (возврат в игровой режим)

**Кнопка вкл/выкл** синхронизируется из OperatorPanel через `SyncPrompterToggleButton(bool)`.

**Горячая клавиша F8** в OperatorPanel — переключает суфлёр/игровой режим глобально.

**Централизованный метод** `BroadcastHostMessage(string msg)` в `OperatorPanel.Session.cs`:
- рассылает `HOST_MESSAGE|{msg}` по TCP всем клиентам
- обновляет все локальные HostScreen напрямую
- синхронизирует флаг `_prompterActive` и кнопку-тоглер в SidePanel

**Файлы:** `SidePanel.xaml`, `SidePanel.xaml.cs`, `OperatorPanel.Session.cs`, `OperatorPanel.Settings.cs`, `OperatorPanel.Shell.cs`

---

### 5.4 Суфлёр: внешний вид оверлея

Все 4 варианта HostScreen (`HostScreen.xaml`, `HostScreenModern.xaml`, `HostScreenPremium.xaml`, `HostScreenModernPremium.xaml`):

| Параметр | Было | Стало |
|---|---|---|
| `FontSize` | 36 | **52** |
| `LineHeight` | 52 | **72** |
| `VerticalAlignment` | Center | **Top** |
| `Margin` | 120,60 | **80,260,80,60** |
| `Background` | #CC000000 | **Black** (полностью непрозрачный) |
| `TextAlignment` | Center | **Left** |

`VerticalAlignment="Top"` + `Margin top=260px` — текст начинается с ~25% сверху экрана (как в оригинальной российской версии программы).

---

### 5.5 Кнопка перемещения окна по мониторам (🖥 / F7)

#### Реализованная инфраструктура

**`HostScreenBase.cs`** — добавлен регион `Monitor Move`:
```csharp
private int _currentScreenIndex = -1;

public void MoveToNextMonitor()   // цикличный переход на следующий монитор
private void MoveToScreen(WinForms.Screen screen)  // перемещение + Maximized
```
F7 добавлен в `OnKeyDown`. Все 4 HostScreen наследуют автоматически.

**`GameDisplayBase.cs`** — то же самое для AudienceScreen и BroadcastWindow:
```csharp
public void MoveToNextMonitor()
```
F7 добавлен в `OnKeyDown`. Оба наследника получают функцию автоматически.

#### Где добавлена кнопка 🖥

| Окно | Класс-родитель | Кнопка | F7 |
|---|---|---|---|
| HostScreen | HostScreenBase | ✅ Grid.ColumnSpan="2" | ✅ |
| HostScreenModern | HostScreenBase | ✅ Grid.RowSpan="3" | ✅ |
| HostScreenPremium | HostScreenBase | ✅ Grid.ColumnSpan="2" | ✅ |
| HostScreenModernPremium | HostScreenBase | ✅ Grid.RowSpan="3" | ✅ |
| AudienceScreen (ЗРИТЕЛИ) | GameDisplayBase | ✅ Grid.ColumnSpan="2" | ✅ |
| BroadcastWindow (ТРАНСЛЯЦИЯ) | GameDisplayBase | ✅ root Grid | ✅ |
| SidePanel (Монитор 2) | — | уже было | — |

Кнопка стилизована: `Opacity="0.35"` в обычном состоянии, `Opacity="1"` при наведении. Скруглённые углы через кастомный `ControlTemplate`.

---

### 🗒️ НА ЗАМЕТКУ: Мульти-мониторная конфигурация (3-4 монитора)

**Текущее поведение:** кнопка 🖥 циклически перемещает одно окно по всем мониторам. При 3 мониторах — цикл из 3 позиций.

**Желаемая функция (не реализована):** при 3-4 мониторах открывать **несколько экземпляров SidePanel одновременно**, каждый на своём экране и с разной активной вкладкой. Например:
- Монитор 2 → вкладка **Обзор** (для режиссёра)
- Монитор 3 → вкладка **Аналитика**
- Монитор 4 → вкладка **Эфир** (суфлёр/мессенджер)

**Архитектурный план:**
1. `OperatorPanel` держит `List<SidePanel> _sidePanels` вместо `SidePanel? _sidePanel`
2. Кнопка **"+ Монитор"** в OperatorPanel открывает новый экземпляр SidePanel с выбором начальной вкладки
3. Все Direct Push методы (`PushLiveCounters`, `RefreshHud` и т.д.) рассылают данные по всем элементам списка
4. Каждый экземпляр позиционируется на следующем свободном мониторе
5. Direct Push уже работает через методы `SidePanel`, не через TCP — поэтому несколько экземпляров технически совместимы без изменения сетевого слоя

**Вывод:** функция реализуема без больших архитектурных переделок. Основная SidePanel-инфраструктура готова.

---

### Итоговая сводка сессии 5

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | AcceptableAnswers на HostScreen | ✅ | OperatorPanel.Gameplay.cs |
| 2 | Авто-суфлёр по событиям игры | ✅ | Voting.cs, Engine.cs, Gameplay.cs |
| 3 | Мессенджер суфлёра в SidePanel | ✅ | SidePanel.xaml/cs, Session.cs, Settings.cs, Shell.cs |
| 4 | Стиль суфлёра (размер/позиция) | ✅ | HostScreen*.xaml (все 4) |
| 5 | 🖥 кнопка + F7 для всех окон | ✅ | HostScreenBase.cs, GameDisplayBase.cs, 6× XAML + cs |
| 🗒️ | Мульти-SidePanel (3-4 монитора) | 📋 На заметку | — |

**Сборка после сессии 5:** 0 ошибок, 318 предупреждений (CA1416, только платформо-зависимые).

---

## Сессия 6 — BK-01: Мульти-SidePanel

### Реализованные изменения

#### 1. `SidePanel.xaml.cs` — `NavigateToTab`
Добавлен публичный метод программного переключения вкладки:
```
public void NavigateToTab(string tabName)
```
Принимает имена: `Dashboard`, `Live`, `Analytics`, `Players`, `PreGame`, `Settings`. Безопасно работает через `Dispatcher.BeginInvoke`.

#### 2. `OperatorPanel.xaml.cs` — `List<SidePanel>` + `ForEachPanel`
- Поле `SidePanel? _sidePanel` → `List<SidePanel> _sidePanels`
- Добавлен хелпер `ForEachPanel(Action<SidePanel>)` — рассылает действие всем загруженным экземплярам, изолирует исключения по каждому.

#### 3. Все `OperatorPanel.*.cs` — массовая замена Direct Push
Заменены все 22 вхождения `_sidePanel?.Method(...)` на `ForEachPanel(p => p.Method(...))` в 6 файлах:
- `OperatorPanel.Gameplay.cs` — RefreshLive, RefreshFinalDuel, RefreshWinner
- `OperatorPanel.Engine.cs` — RefreshGameState, RefreshPreGame, RefreshLiveState, RefreshHud, RefreshLiveCounters (×2), RefreshTimerCritical
- `OperatorPanel.Shell.UI.cs` — RefreshAnalytics, RefreshPlayers, RefreshRoundProgress
- `OperatorPanel.Settings.cs` — RefreshSettings, RefreshWebRemote
- `OperatorPanel.Voting.cs` — RefreshEliminatedPlayer
- `OperatorPanel.Session.cs` — SyncPrompterToggleButton

#### 4. `OperatorPanel.Session.cs` — `OpenNewSidePanel` + авто-позиционирование
```
internal void OpenNewSidePanel(string initialTab = "Dashboard")
```
- Создаёт SidePanel, подписывает на события, добавляет в список
- По `panel.Loaded`: переключает на нужную вкладку → пушит текущее состояние игры → синхронизирует суфлёр-тоглер
- `PositionNewSidePanel` — находит первый монитор, не занятый другими панелями и самим OperatorPanel
- `UpdateAddSidePanelButton` — обновляет счётчик на кнопке: `＋ МОНИТОР 2  [2]`
- При закрытии любого экземпляра — автоматически удаляется из списка

#### 5. `OperatorPanel.xaml` — кнопка + стилизованный Popup
- Кнопка `＋ МОНИТОР 2` под строкой ТРАНСЛЯЦИЯ/ЗРИТЕЛИ
- `<Popup>` с тёмной темой (Obsidian): фон, рамка, текст — всё в стиле приложения
- 6 пунктов меню с эмодзи-иконками: 🖥 Обзор, 🔴 Эфир, 📊 Аналитика, 👥 Игроки, ⚙ Подготовка, 🔧 Настройки
- `AllowsTransparency + PopupAnimation="Fade"` — плавное появление
- Исправлен баг: изначальный `ContextMenu` (code-behind) рендерился в белом стиле Windows

### Итоговая сводка сессии 6

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | `NavigateToTab` в SidePanel | ✅ | SidePanel.xaml.cs |
| 2 | `List<SidePanel>` + `ForEachPanel` | ✅ | OperatorPanel.xaml.cs |
| 3 | Direct Push → все панели (22 вхождения) | ✅ | 6× OperatorPanel.*.cs |
| 4 | `OpenNewSidePanel` + авто-позиционирование | ✅ | OperatorPanel.Session.cs |
| 5 | Кнопка `＋ МОНИТОР 2` + Popup (тёмная тема) | ✅ | OperatorPanel.xaml + Session.cs |

**Сборка после сессии 6:** 0 ошибок, 324 предупреждения (CA1416, только платформо-зависимые).

---

## Сессия 7 — [BK-DB] SQLite + Пресеты игры

### Мотивация
JSON-файл вопросов — временное решение. База вопросов должна вырасти до 3 000–10 000 записей. Параллельно — необходимость конфигурировать денежное дерево и игровые параметры по историческим версиям шоу.

### Реализованные изменения

#### 1. `Microsoft.Data.Sqlite` — новая зависимость
```
dotnet add package Microsoft.Data.Sqlite
```

#### 2. `Core/Services/DatabaseService.cs` — новый файл
- `Initialize(path)` — создаёт `weakestlink.db`, включает WAL-режим, создаёт схему
- `SeedPresets()` — заполняет пресеты при первом запуске (IsNew)
- `SyncBuiltInPresets()` — вызывается при каждом запуске существующей БД: `INSERT … ON CONFLICT(Name) DO UPDATE SET …`; гарантирует актуальность встроенных пресетов без удаления пользовательских
- Уникальный индекс `idx_preset_name` обеспечивает UPSERT по имени
- Встроено 7 исторических пресетов (см. ниже)

**Схема таблиц:**
```sql
QuestionPacks  (Id, Name, Language, IsDefault)
Questions      (Id, PackId, Round, QuestionText, AnswerText,
                Category, Language, UsageCount, LastUsedAt)
GamePresets    (Id, Name, Channel, BankChain, ChainSteps,
                RoundCount, PlayerCount, RoundSeconds,
                FinalMultiplier, MaxPrize, IsDefault, IsBuiltIn)
```

#### 3. `Core/Models/GamePreset.cs` — новый файл
```csharp
public string BankChainRaw { get; set; }           // "1000,2000,…,50000"
public int[]  BankChain      => BankChainRaw.Split(',')…
public int[]  BankChainDisplay => new[] { 0 }.Concat(BankChain).ToArray()
```

#### 4. `Core/Services/GamePresetService.cs` — новый файл
CRUD: `GetAll()`, `GetDefault()`, `GetById()`, `Insert()`, `Update()`, `Delete()`, `SetDefault()`.

#### 5. `Core/Services/QuestionProvider.cs` — переписан
- `LoadQuestions()` → если `Questions` пуст, вызывает `MigrateFromJson()`
- `MigrateFromJson()` — читает `questions.json` / `final_questions.json` (и `_en` варианты), вставляет в БД
- `GetRandomQuestion(round)` — пул 200 перемешанных ID, предпочитает низкий `UsageCount`
- `GetFinalQuestions()` — все `Round=8`
- `SetLanguage(lang)`, `ValidateDatabase()`

#### 6. `Core/GameEngine.cs` — конфигурируемость
```csharp
public int[] BankChain       { get; private set; }
public int   BaseRoundSeconds { get; private set; }
public int   FinalMultiplier  { get; private set; }

public void ApplyPreset(GamePreset preset)
public int[] BankChainDisplay => new[] { 0 }.Concat(BankChain).ToArray()
```
`GetRoundDuration()` вычисляет время через `BaseRoundSeconds - (round - 1) * 10`, минимум 60 сек.

#### 7. `App.xaml.cs`
```csharp
DatabaseService.Initialize(Constants.DatabaseFile); // OnStartup
DatabaseService.Close();                             // OnExit
```

#### 8. `Views/SidePanel.xaml` + `SidePanel.xaml.cs`
- Дропдаун пресетов на вкладке Settings
- `CmbPresets_SelectionChanged`, `BtnApplyPreset_Click` → событие `SettingChanged("ApplyPreset", id)`

#### 9. `Views/OperatorPanel.Settings.cs`
```csharp
case "ApplyPreset": ApplyGamePreset(int.Parse(value)); break;
```

#### 10. `Views/BroadcastScreen.xaml.cs` + `BroadcastWindow.xaml.cs`
- `BroadcastScreen.SetBankChain(int[] chain)` — перестраивает визуальную цепочку
- `BroadcastWindow.UpdateBankChain(int[] chainDisplay)` — проксирует вызов

#### 11. `Core/Constants.cs`
- Удалено: `BankChainDisplay`, JSON-пути
- Добавлено: `DatabaseFile = "weakestlink.db"`, `FallbackBankChain`

### Итоговая сводка сессии 7

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | `dotnet add package Microsoft.Data.Sqlite` | ✅ | .csproj |
| 2 | `DatabaseService` — схема + сидинг + синхронизация пресетов | ✅ | DatabaseService.cs |
| 3 | `QuestionProvider` v2 — SQLite-запросы + миграция JSON | ✅ | QuestionProvider.cs |
| 4 | `GameEngine` — конфигурируемость через `ApplyPreset` | ✅ | GameEngine.cs |
| 5 | `GamePreset` + `GamePresetService` — CRUD | ✅ | 2 новых файла |
| 6 | UI выбора пресета в SidePanel Settings | ✅ | SidePanel.xaml/cs |
| 7 | `BroadcastScreen` / `BroadcastWindow` — динамическая цепочка | ✅ | 2 файла |

**Сборка после сессии 7:** 0 ошибок.

---

## Сессия 8 — Исторические правила: нюансы и точность пресетов

### Источники
- Wikipedia: «Слабое звено» (ru) — полная таблица параметров по периодам
- Wikipedia: «На выход!» (ru) — данные о СТС-версии 2023
- gameshows.ru — недоступен (сетевая ошибка); использован поиск и gameshows.miraheze.org как зеркало

### Зафиксированные правила игры

#### Удвоение в предфинале
В последнем раунде с 2 игроками все банкуемые суммы удваиваются (`FinalMultiplier = 2`).
Исключение: ОРТ осень 2001 — **утроение** (`FinalMultiplier = 3`).

В коде `ApplyRoundBankToTotal()` мультипликатор был захардкожен `*= 2`:
```csharp
// БЫЛО:
if (ActivePlayers.Count == 2) amountToAdd *= 2;

// СТАЛО:
if (ActivePlayers.Count == 2 && FinalMultiplier > 1)
    amountToAdd *= FinalMultiplier;
```

#### Спецвыпуски на миллион (Первый канал, 2001–2004)
Знаменитые праздничные выпуски со звёздами. Цепочка:
```
3 000 – 6 000 – 12 000 – 25 000 – 50 000 – 75 000 – 100 000 – 125 000
```
Добавлен новый пресет `"Спецвыпуски 2001–2004 (Первый, 1 млн)"`, MaxPrize = 1 000 000.

#### Тайминг
| Раунд | Формула | Значение (8 игроков, 2:30 старт) |
|---|---|---|
| 1 (8 игроков) | BaseRoundSeconds | 150 сек (2:30) |
| … | − 10 сек за раунд | … |
| Префинал (2 игрока) | 150 − 6 × 10 | **90 сек (1:30)** |
| Финал (дуэль) | Без ограничения | ∞ |

ОРТ осень 2001: стартовое время 180 сек (3:00).

#### Американская синдицированная версия (c Season 2)
При 2 оставшихся игроках **пропускается** обычный раунд — они идут напрямую в дуэль. Это принципиально иной игровой поток (`SkipPreFinal`). **Не реализовывалось** — шоу ведётся по российскому формату.

### Исправления в `DatabaseService.cs`

#### Пятый канал 2007–2008
**Было:** `"1000,2000,5000,10000,20000,35000,50000"` (7 шагов)
**Стало:** `"1000,2000,5000,10000,20000,30000,40000,50000"` (8 шагов, ChainSteps=8)

Цепочка идентична Первому каналу. С 7 игроками и 6 раундами:
`5 × 50 000 + 50 000 × 2 = 350 000` ✓

#### «На выход!» (СТС, 2023)
Шоу завершилось **15 июня 2023** (18 выпусков). Название пресета исправлено:
**Было:** `"2023–н.в. «На выход!» (СТС)"`
**Стало:** `"2023 «На выход!» (СТС)"`

### Итоговый список пресетов в БД

| # | Название | Игроков | Цепочка (руб.) | Макс. | ×? | R1 |
|---|---|---|---|---|---|---|
| 1 | Осень 2001 (ОРТ) | 9 | 500–30 000 | 300 000 | ×3 | 3:00 |
| 2 | 2001–2005 (Первый) | 8 | 1 000–50 000 | 400 000 | ×2 | 2:30 |
| 3 | Спецвыпуски 2001–2004 (Первый, 1 млн) | 8 | 3 000–125 000 | 1 000 000 | ×2 | 2:30 |
| 4 | 2007–2008 (Пятый канал) | 7 | 1 000–50 000 | 350 000 | ×2 | 2:30 |
| 5 | Февраль–ноябрь 2020 (Мир) | 8 | 1 000–40 000 | 320 000 | ×2 | 2:30 |
| 6 | 2020–2023 (Телеканал Мир) | 8 | 1 000–50 000 | 400 000 | ×2 | 2:30 |
| 7 | 2023 «На выход!» (СТС) | 8 | 1 000–50 000 | 400 000 | ×2 | 2:30 |

Пресет по умолчанию: **#2** (IsDefault=true).

### Итоговая сводка сессии 8

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | `FinalMultiplier` вместо хардкода `×2` в `ApplyRoundBankToTotal` | ✅ | GameEngine.cs |
| 2 | Новый пресет: Спецвыпуски 2001–2004 (1 млн) | ✅ | DatabaseService.cs |
| 3 | Исправлена цепочка Пятого канала (7→8 шагов) | ✅ | DatabaseService.cs |
| 4 | Исправлено название «На выход!» (убрано «н.в.») | ✅ | DatabaseService.cs |
| 5 | Документирование правил (удвоение, тайминг, США) | ✅ | UPDATED18MARCH_PHASE4.md |

**Сборка после сессии 8:** 0 ошибок.

---

## Сессия 9 — Редактор вопросов: SQLite + CRUD + UI

### Контекст
После миграции вопросов в SQLite (сессия 7) встроенный редактор вопросов и отдельный `QuestionEditorWindow` перестали работать — они ещё ссылались на JSON-файлы. Задача: полностью перевести оба редактора на SQLite и привести интерфейс в порядок.

### 9.1 QuestionProvider — CRUD-методы

Добавлены методы для полноценного редактирования вопросов через SQLite:

```csharp
// Core/Services/QuestionProvider.cs
public List<QuestionData> GetAllQuestions()      // SELECT * WHERE IsActive=1 AND Language=@lang
public int InsertQuestion(QuestionData q)         // INSERT + SELECT last_insert_rowid()
public void UpdateQuestion(QuestionData q)        // UPDATE Text, Answer, AcceptableAnswers, Round
public void DeleteQuestion(int id)                // Soft delete: SET IsActive=0
```

`GetFinalQuestions()` — отдельный метод, возвращает `WHERE Round=8` для `GameEngine.LoadFinalQuestions()`.

### 9.2 Фикс финальных вопросов (Round=NULL)

**Проблема:** `final_questions.json` не содержал поле `Round`, поэтому при миграции вопросы попадали в SQLite с `Round=NULL` и не появлялись в финальной дуэли (`WHERE Round=8`).

**Решение (два уровня):**

1. **Миграция:** В `QuestionProvider.MigrateFromJson()` добавлен флаг `isFinal`:
```csharp
var files = new[]
{
    (Constants.QuestionsFile,       "Основная RU", "RU", false),
    (Constants.FinalQuestionsFile,  "Финал RU",    "RU", true),   // forceRound=8
    (Constants.QuestionsFileEn,     "Основная EN", "EN", false),
    (Constants.FinalQuestionsFileEn,"Финал EN",    "EN", true),   // forceRound=8
};
```

2. **Ретро-фикс:** `DatabaseService.FixFinalQuestionsRound()` — вызывается при запуске для существующих баз:
```csharp
UPDATE Questions SET Round = 8
WHERE Round IS NULL
  AND PackId IN (SELECT Id FROM QuestionPacks WHERE Name LIKE 'Финал%')
```

### 9.3 Встроенный редактор (OperatorPanel → Редактор)

Полностью переведён на SQLite:
- `BtnEditorNew_Click` → `_questionProvider.InsertQuestion()` → тост «СОХРАНЕНО В БД ✓»
- `BtnEditorApply_Click` → `_questionProvider.UpdateQuestion()`
- `BtnEditorDelete_Click` → `_questionProvider.DeleteQuestion()` (soft delete)
- `LoadQuestionsForEditor()` → `_questionProvider.GetAllQuestions()`

Добавлены фильтры: **ВСЕ / РАУНДЫ 1–7 / ФИНАЛ** + текстовый поиск + счётчик вопросов.
Кнопка `＋ ДОБАВИТЬ` при фильтре «ФИНАЛ» автоматически ставит `Round=8`.

### 9.4 Standalone редактор (QuestionEditorWindow)

Аналогично переведён: `LoadFromDatabase()` через `QuestionProvider`, кнопки «ОБНОВИТЬ ИЗ БД» вместо «ЗАГРУЗИТЬ JSON».

### Файлы изменены в сессии 9

| Файл | Изменение |
|---|---|
| `Core/Services/QuestionProvider.cs` | CRUD-методы, `isFinal` в миграции, `forceRound` |
| `Core/Services/DatabaseService.cs` | `FixFinalQuestionsRound()` |
| `Views/OperatorPanel.xaml` | Toolbar, фильтры, DataGrid, форма |
| `Views/OperatorPanel.Shell.UI.cs` | Логика фильтров, поиска, CRUD |
| `Views/OperatorPanel.Settings.cs` | `LoadQuestionsForEditor()` из SQLite |
| `Views/QuestionEditorWindow.xaml` | Кнопки «ОБНОВИТЬ ИЗ БД» |
| `Views/QuestionEditorWindow.xaml.cs` | SQLite через QuestionProvider |

**Сборка после сессии 9:** 0 ошибок.

---

## Сессия 10 — Ревизия документации, багфиксы, UI-полировка, BK-02

### 10.1 Ревизия всей документации проекта

Прочитана и систематизирована вся документация из 5 директорий:

| Директория | Файлов | Содержание |
|---|---|---|
| `GODDOCKS/` | 6 | Энциклопедия проекта, техспецификация, troubleshooting, file reference |
| `files/` | 14 | Прототип «Денежная цепочка» (BroadcastScreen UserControl), документация по таймеру/цепочке, система голосования |
| `docs/` | 8 | Фиксы (FinalDuel HostScreen, Round Jump, ComboBox), инструкция пользователя, onboarding для AI, реплики ведущего |
| `olddocs/` (из оригинального проекта) | 9 | Правила, аналитика (StrongestLink/WeakestLink формулы, PanicBanker), подготовка раундов, сетевой фикс (VPN-фильтрация) |
| `ProgressDocs/` | 2 | Статус-отчёт и детальный прогресс (07.03.2026, PRODUCTION READY) |

**Ключевой вывод:** Документация подтвердила, что текущая реализация соответствует спецификациям. Единственная найденная рассинхронизация — переключение языка (см. 10.2).

### 10.2 Баг: переключение языка грузило финальные вопросы из JSON

**Файл:** `Views/OperatorPanel.Shell.Broadcast.cs`

При переключении RU↔EN финальные вопросы по-прежнему читались из `final_questions.json` вместо SQLite:
```csharp
// БЫЛО (баг):
string finalFile = lang == "EN" ? Constants.FinalQuestionsFileEn : Constants.FinalQuestionsFile;
var finalJson = System.IO.File.ReadAllText(finalFile);
var loaded = JsonSerializer.Deserialize<List<QuestionData>>(finalJson, ...);
_engine.LoadFinalQuestions(loaded);

// СТАЛО (фикс):
_questionProvider.SetLanguage(lang);
_questionProvider.LoadQuestions();
var finalQuestions = _questionProvider.GetFinalQuestions();
_engine.LoadFinalQuestions(finalQuestions);
```

### 10.3 Баг: `files\MainWindow.xaml` ломал сборку

`files/MainWindow.xaml` содержал WinUI-свойство `Spacing` (не поддерживается в WPF) и случайно подхватывался компилятором. Исключена вся папка `files\` из `.csproj`:
```xml
<Compile Remove="files\**\*" />
<Page Remove="files\**\*" />
<None Remove="files\**\*" />
```

### 10.4 UI: секция ЭКРАНЫ в панели инструментов

| Изменение | Детали |
|---|---|
| Удалены кнопки **ВЕДУЩИЙ** и **МОДЕРН** | Убраны из XAML; `SetScreenToggle` вызовы удалены из `OperatorPanel.BotTest.cs`; обработчики `BtnOpenHost_Click`/`BtnOpenHostModern_Click` сохранены (могут вызываться из горячих клавиш) |
| **ПРЕМИУМ** → **ЭКРАН ВЕДУЩЕГО (OLD)** | Переименование Content |
| **МОД. ПРЕМИУМ** → **ЭКРАН ВЕДУЩЕГО (NEW)** | Переименование Content |
| Фикс обрезки текста | Кнопки ЭКРАН ВЕДУЩЕГО вынесены из `UniformGrid Columns="2"` в полноширинные; ТРАНСЛЯЦИЯ и ЗРИТЕЛИ остались в двух колонках |

### 10.5 Полный редизайн редактора вопросов (Obsidian-стиль)

Весь блок `EditorContext` в `OperatorPanel.xaml` переписан:

**Toolbar:**
- Кнопки `＋ ДОБАВИТЬ` / `✕ УДАЛИТЬ` получили цветные подложки (тёмно-зелёная `#1b3a2a` / тёмно-красная `#2d1215`) в стиле GitHub
- Поиск — pill-контейнер с иконкой 🔍, скруглением 6px и встроенной кнопкой очистки
- Счётчик вопросов по центру, крупнее (12px)
- Фильтры вынесены в отдельную строку, размер увеличен (высота 28, шрифт 11); «ОСНОВНЫЕ 1–7» → «РАУНДЫ 1–7»

**DataGrid:**
- Чередующиеся строки: `#0c0c0c` / `#111111`
- Горизонтальные разделители: `#18ffffff`
- Заголовки: тёмный фон `#161616` с нижней границей `#222`
- Строки 36px, `Cursor="Hand"`, выделение — `#1a5865f2` (Obsidian accent blue)
- Ответ: `#da373c` (красный) → `#f0883e` (тёплый оранжевый) — лучше читается
- Допущения: `#6e7681` курсивом
- Раунд: `#a78bfa` (яркий фиолетовый)
- ID: Consolas моноширинный, `#3a3a3a`

**Форма редактирования:**
- Фон `#141414` с верхней границей `#222`
- Grid-колонки с spacer 10px вместо Margin
- Кнопка СОХРАНИТЬ: `#da373c` (красная) → `#238636` (зелёная) — позитивное действие
- Лейблы цветово совпадают с колонками таблицы

### 10.6 Отмена BK-03

**[BK-03] Скролл длинного текста** — отменён. Причина: тексты суфлёра всегда короткие; ведущая «на ухе» и читает суфлёр менее чем в 50% случаев.

### 10.7 Реализация BK-02 — история мессенджера суфлёра

**Файлы:** `Views/SidePanel.xaml`, `Views/SidePanel.xaml.cs`

В секции 📺 СУФЛЁР на SidePanel добавлен `ItemsControl` со списком последних отправленных сообщений:

```csharp
// SidePanel.xaml.cs
private const int MaxPrompterHistory = 8;
private readonly ObservableCollection<string> _prompterHistory = new();

private void AddToPrompterHistory(string text)
{
    _prompterHistory.Remove(text);        // убрать дубликат
    _prompterHistory.Insert(0, text);     // добавить наверх
    while (_prompterHistory.Count > MaxPrompterHistory)
        _prompterHistory.RemoveAt(_prompterHistory.Count - 1);
}
```

XAML: `ItemsControl` с `DataTemplate` — каждый элемент как кнопка `ObsidianRaised`, клик → мгновенная переотправка + вставка в поле ввода.

Привязка: `InitPrompterHistory()` вызывается в `Loaded`.

### Итоговая сводка сессии 10

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | Ревизия 39 документов из 5 директорий | ✅ | — (чтение) |
| 2 | Фикс загрузки финальных вопросов при смене языка | ✅ | OperatorPanel.Shell.Broadcast.cs |
| 3 | Исключение `files\` из сборки (.csproj) | ✅ | WeakestLink.csproj |
| 4 | Удаление кнопок ВЕДУЩИЙ/МОДЕРН | ✅ | OperatorPanel.xaml, OperatorPanel.BotTest.cs |
| 5 | Переименование ПРЕМИУМ → ЭКРАН ВЕДУЩЕГО (OLD/NEW) | ✅ | OperatorPanel.xaml |
| 6 | Фикс обрезки текста кнопок (full-width layout) | ✅ | OperatorPanel.xaml |
| 7 | Полный редизайн редактора вопросов (Obsidian) | ✅ | OperatorPanel.xaml |
| 8 | Отмена BK-03 (скролл суфлёра не нужен) | ✅ | BACKLOG.md |
| 9 | BK-02: история мессенджера суфлёра (8 сообщений) | ✅ | SidePanel.xaml, SidePanel.xaml.cs |

**Сборка после сессии 10:** 0 ошибок, 0 предупреждений (кроме CA1416 Screen.AllScreens).

---

## Сессия 11 — British-style Live Features (4 фичи из британской аппаратной)

### Фича 4: Previous Banked — история банка по раундам

**GameEngine.cs:**
- Добавлено вычисляемое свойство `PreviousBanked => TotalBank - RoundBank` — сумма банка из предыдущих раундов.

**SidePanel.xaml (TabLive):**
- Новая строка (Row 6): «ИГРАЕМ ЗА» / «ПРОШЛ» / «ИТОГО» — три индикатора в одну строку.
- `TxtSideLivePlayingFor`, `TxtSideLivePrevBank`, `TxtSideLiveTotalBank`.

**OperatorPanel.xaml (GamePlayPanel):**
- Добавлены `TxtPreviousBanked` и `TxtPlayingFor` рядом с ОБЩИЙ БАНК.

**OperatorPanel.Engine.cs:**
- Оба вызова `RefreshLiveCounters` обновлены — передаётся `playingFor` и `previousBanked`.
- В обработчике `BankChanged` обновляются `TxtPreviousBanked` и `TxtPlayingFor`.

### Фича 2: Playing for — индикатор текущей ступени

Реализовано совместно с Фичей 4. `playingFor` = `BankChain[CurrentChainIndex]`.
Индикатор отображается на:
- **SidePanel Live** — `TxtSideLivePlayingFor` (жёлтый)
- **OperatorPanel** — `TxtPlayingFor` (оранжевый)
- (Ранее уже было на `HostScreenPremium.TxtNextSum` и `HostScreenModernPremium.TxtPlayingFor`)

### Фича 3: Цветные полосы ответов

**OperatorPanel.Gameplay.cs — формат ответов:**
- `answerForHost` теперь формируется как `"Ответ|Допущения"` (pipe-separated) вместо `"Ответ (Допущения)"`.

**HostScreenModernPremium:**
- Уже имел `Split('|')` и три полосы (GreenBar, YellowBar, RedBar) — заработало автоматически.
- Добавлен `ShowAnswerResult(bool correct)` — зелёная/красная рамка на GreenBar.
- `ResetAnswerResultBorder()` сбрасывает при загрузке нового вопроса.

**HostScreenPremium:**
- Добавлена жёлтая полоса `AltAnswerBorder` + `TxtAnswerAlt` (XAML).
- `UpdateQuestion` теперь делает `Split('|')` — основной ответ в красную полосу, допущения в жёлтую.
- `ShowAnswerResult(bool correct)` — зелёная/красная рамка (4px) на `AnswerBorder`.
- `ResetAnswerResultBorder()` сброс при новом вопросе.
- Очистка `TxtAnswerAlt` + `AltAnswerBorder.Visibility` в `ClearQuestionAndTimer`, `ShowDiscussion`, `ShowReveal`, `ShowVotingTimer`.

**Индикация ВЕРНО/НЕВЕРНО:**
- `NotifyHostAnswerResult(bool)` вызывается из `BtnCorrect_Click` и `BtnWrong_Click`.
- Рассылает `ShowAnswerResult` на оба host-экрана.
- TCP broadcast: `ANSWER_RESULT|CORRECT` или `ANSWER_RESULT|WRONG`.

### Фича 1: Live-статистика игроков

**SidePanel.xaml (TabLive, Row 10):**
- DataGrid `LiveStatsGrid` — 5 колонок: ИМЯ, ✓ (зелёный), ✗ (красный), БАНК (золотой), ∑ (зелёный).
- Стили: тёмный фон, строки 24px, JetBrains Mono, ObsidianCard.
- Текущий игрок → синий, Strongest → зелёная подсветка, Weakest → красная подсветка.
- Под таблицей: 💪 Strongest и 👎 Weakest — два TextBlock.

**SidePanel.xaml.cs:**
- Класс `LivePlayerRow` — данные строки с вычисляемыми `RowBg`, `NameFg`, `NameWeight`.
- Метод `RefreshLiveStats(List<LivePlayerRow> rows, string strongest, string weakest)`.

**OperatorPanel.Gameplay.cs:**
- `BuildLiveStatsRows(int currentRound)` — агрегация PlayerStatistics по ActivePlayers.
- `PushLiveCounters()` вызывает `BuildLiveStatsRows`, определяет strongest/weakest, отправляет через `ForEachPanel`.

### Итоговая сводка сессии 11

| # | Изменение | Статус | Файлы |
|---|---|---|---|
| 1 | PreviousBanked в GameEngine | ✅ | Core/GameEngine.cs |
| 2 | Трёхуровневый банк в SidePanel Live | ✅ | Views/SidePanel.xaml, .cs |
| 3 | Playing For + Previous Banked на OperatorPanel | ✅ | Views/OperatorPanel.xaml, OperatorPanel.Engine.cs |
| 4 | Pipe-separated ответы для host-экранов | ✅ | Views/OperatorPanel.Gameplay.cs |
| 5 | Жёлтая полоса допущений в HostScreenPremium | ✅ | Views/HostScreenPremium.xaml, .cs |
| 6 | Индикация ВЕРНО/НЕВЕРНО (рамка зелёная/красная) | ✅ | HostScreenPremium.cs, HostScreenModernPremium.cs, OperatorPanel.Gameplay.cs |
| 7 | Live-статистика DataGrid в SidePanel | ✅ | Views/SidePanel.xaml, .cs, OperatorPanel.Gameplay.cs |
| 8 | TCP broadcast ANSWER_RESULT | ✅ | OperatorPanel.Gameplay.cs |

**Сборка после сессии 11:** 0 ошибок, 0 предупреждений.
