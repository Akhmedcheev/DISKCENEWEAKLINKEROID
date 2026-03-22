# АРХИТЕКТУРНЫЙ ЧЕЙНДЖЛОГ — СЕССИЯ 3: ПОЛИРОВКА И РАСШИРЕНИЕ
## 18 марта 2026 года, поздняя вечерняя сессия

> [!IMPORTANT]
> **Контекст документа:** Третья сессия разработки. После завершения пятифазного плана SidePanel (Сессия 2) и исправления двух критических багов, эта сессия фокусируется на полировке всех компонентов проекта: чистка кода, подключение осиротевших экранов, улучшение AudienceScreen, локализация и защита веб-пульта.

---

## Исправленные баги (перед началом фаз)

### БАГ 2: Процесс не завершается при закрытии

**Симптом:** При закрытии OperatorPanel окно исчезает, но процесс остаётся в диспетчере задач и музыка продолжает играть.

**Причины (3 штуки):**
1. `App.xaml` не указывал `ShutdownMode` — по умолчанию `OnLastWindowClose`, но SidePanel вызывал `Hide()` вместо `Close()`, поэтому WPF считал что есть живое окно
2. `OnClosed()` не останавливал `AudioManager` — NAudio-потоки продолжали воспроизведение
3. `CloseAllHostScreens()` не закрывал SidePanel

**Исправления:**
- `App.xaml`: добавлен `ShutdownMode="OnMainWindowClose"`
- `OperatorPanel.xaml.cs → OnClosed()`: добавлены `_audioManager?.StopAll()`, `_audioManager?.Dispose()`, `Application.Current.Shutdown()`
- `CloseAllHostScreens()`: добавлен `_sidePanel?.ForceClose()`
- `SidePanel.xaml.cs`: реализован паттерн `ForceClose()` — кнопка ✕ скрывает окно (`Hide`), а при выходе из приложения `ForceClose()` обходит отмену `Closing` event

**Файлы изменены:** `App.xaml`, `OperatorPanel.xaml.cs`, `SidePanel.xaml.cs`

---

## 1. Чистка и полировка (Фаза 1)

### 1.1 Замена плейсхолдеров "XXXX"

В трёх файлах строка `"XXXX"` использовалась как fallback когда банк = 0. Заменена на символ тире `"—"`:

| Файл | Строка до | Строка после |
|------|-----------|--------------|
| `HostScreen.xaml.cs` | `bankNow > 0 ? ... : "XXXX"` | `bankNow > 0 ? ... : "—"` |
| `HostScreenPremium.xaml.cs` | то же | то же |
| `WebRemoteController.cs` | `'XXXX'` (JS) | `'—'` |

### 1.2 Локализация WinWinner

Текст в правом верхнем углу экрана победителя изменён:
- **Было:** `THE WEAKEST LINK`
- **Стало:** `СЛАБОЕ ЗВЕНО`

### 1.3 Осиротевший BroadcastScreen

`BroadcastScreen.xaml` / `.cs` используется только в `MainWindow`, который исключён из билда (`<Compile Remove="MainWindow.xaml.cs" />`). Файлы оставлены как тестовый стенд — они не влияют на билд и могут пригодиться для standalone-тестирования broadcast-логики.

---

## 2. Подключение WinWinner к игровому потоку (Фаза 2)

**Проблема:** `WinWinner` — полноценное broadcast-окно для отображения победителя, но оно нигде не создавалось. Метод `OnFinalDuelEnded()` показывал только встроенную `WinnerPanel` внутри OperatorPanel.

**Что сделано:**

### 2.1 Вызов из OnFinalDuelEnded
```csharp
var winScreen = new WinWinner(winner, _engine.TotalBank);
winScreen.Show();
```
Теперь при определении победителя финальной дуэли автоматически открывается полноэкранное broadcast-окно с именем и суммой выигрыша.

### 2.2 Анимация входа (XAML Storyboard)
Добавлена кинематографическая анимация при загрузке окна:

| Элемент | Анимация | Задержка | Длительность |
|---------|----------|----------|-------------|
| `RootGrid` (фон) | Opacity 0→1 | 0s | 1.2s |
| `GlowEllipse` (золотое свечение) | Scale 0.3→1 + Opacity 0→0.1 | 0s | 2s |
| `ContentPanel` | TranslateY 60→0 (подъём) | 0s | 1s |
| `TxtWinnerName` | Opacity 0→1 + Scale 0.7→1 | 0.8s | 0.8s |
| `WinningsBlock` (сумма) | Opacity 0→1 + TranslateY 30→0 | 1.6s | 1s |
| `BtnClose` | Opacity 0→1 | 3s | 1s |

Все анимации используют `CubicEase EaseOut` для естественного замедления. Эффект: сначала проявляется фон, затем поднимается контент, имя победителя увеличивается из центра, сумма выигрыша выплывает снизу, и через 3 секунды появляется кнопка выхода.

Добавлен блок `РУБЛЕЙ` под суммой выигрыша для полноты отображения.

**Файлы изменены:** `WinWinner.xaml`, `OperatorPanel.Gameplay.cs`

---

## 3. Исправление побитых Cyrillic строк в SidePanel (Фаза 3)

**Проблема:** Множество строк в `SidePanel.xaml.cs` были повреждены (mojibake) — отображались как `???????` вместо кириллицы. Это результат предыдущего AI-сгенерированного кода с неправильной кодировкой.

**Исправлены UI-критичные строки:**

| Контекст | Было | Стало |
|----------|------|-------|
| PreGame бейдж (idle) | `"?  ????????"` | `"⏸  ОЖИДАНИЕ"` |
| PreGame бейдж (done) | `"?  ?????????"` | `"✅  ЗАВЕРШЕНО"` |
| PreGame бейдж (active) | `"?  ??? N / 4"` | `"▶  ШАГ N / 4"` |
| Monitor badge (1 screen) | `"1 ???????"` | `"1 монитор"` |
| Monitor badge (primary) | `"????????"` | `"Основной"` |
| Monitor badge (secondary) | `"????? N"` | `"Экран N"` |
| GetMonitorInfo (primary) | `"[????????]"` | `"[Основной]"` |
| GetMonitorInfo (unknown) | `"??????????"` | `"Неизвестно"` |
| Player count filter | `"?????"` | `"Активен"` |
| Sudden Death text | `"?????????\n??????"` | `"ВНЕЗАПНАЯ\nСМЕРТЬ"` |
| Answer format | `"?????: {answer}"` | `"Ответ: {answer}"` |

Также исправлены Debug.WriteLine строки (переведены на английский для логов):
- `"?????????? ?????????"` → `"Monitors found:"`
- `"???? ??????? ? ???? ??????"` → `"Single monitor - staying on primary screen"`
- и т.д.

Все строки записаны через Unicode-escape (`\uXXXX`) для защиты от повторного повреждения кодировки.

**Файл изменён:** `SidePanel.xaml.cs`

---

## 4. Исправления экранов ведущего (Фаза 4)

### 4.1 HostScreen Classic — банк-ячейка в цепочке

В левой колонке HostScreen.xaml банк-ячейка (красный эллипс под цепочкой) имела hardcoded `Text="0"` без `x:Name`. При банке > 0 она продолжала показывать `0`.

**Исправление:**
- Добавлен `x:Name="TxtChainBankCell"` к TextBlock в банк-ячейке
- В `UpdateBank()` добавлено: `if (TxtChainBankCell != null) TxtChainBankCell.Text = bankedAmount.ToString("N0");`

Остальные варианты хоста (Modern, Premium, ModernPremium) уже использовали именованные элементы — исправление не требовалось.

### 4.2 Видимость панелей дуэли

Проверена логика переключения `BottomInfoPanel` / `FinalDuelPanel` — оба в `Grid.Row="3"`, корректно переключаются через `Visibility.Collapsed` / `Visibility.Visible` при переходе в финальную дуэль и обратно.

**Файлы изменены:** `HostScreen.xaml`, `HostScreen.xaml.cs`

---

## 5. Улучшение AudienceScreen (Фаза 5)

**Проблема:** Экран для зрителей в студии был минимальным: только таймер, банк и цепочка. Не было оверлея выбывания, не отображался текст вопроса.

### 5.1 Оверлей выбывания

Новый элемент `EliminationOverlay` (Grid с полупрозрачным фоном):
- Заголовок «СЛАБОЕ ЗВЕНО» (красный, FontSize=60, с красным glow-эффектом)
- Имя выбывающего (белый, FontSize=90, с тенью)

Методы:
```csharp
public void ShowElimination(string name)
public void ClearElimination()
```

### 5.2 Полоса вопроса/ответа

Новый элемент `QuestionBar` — прижатый к низу экрана, полупрозрачный:
- `TxtAudienceQuestion` — текст вопроса (белый, FontSize=36, по центру)
- `TxtAudienceAnswer` — текст ответа (красный, FontSize=32, появляется отдельно)

Методы:
```csharp
public void ShowQuestion(string question)
public void ShowAnswer(string answer)
public void ClearQuestion()
```

### 5.3 Подключение к операторскому пульту

| Событие | Вызов |
|---------|-------|
| Выбывание игрока | `_audienceScreen.ShowElimination(targetName)` в `BtnEliminate_Click()` |
| Новый раунд | `_audienceScreen.ClearElimination()` в `Gameplay.cs` и `Voting.cs` |
| Новый вопрос | `_audienceScreen.ShowQuestion(question)` в `UpdateQuestionDisplay()` |
| Смена состояния | `ClearQuestion()` автоматически при переходе из Playing |

### 5.4 Локализация ApplyState

Строки состояний в `ApplyState()` записаны через Unicode-escape для защиты от encoding-повреждений.

**Файлы изменены:** `AudienceScreen.xaml`, `AudienceScreen.xaml.cs`, `OperatorPanel.Gameplay.cs`, `OperatorPanel.Voting.cs`

---

## 6. Веб-пульт: защита и локализация (Фаза 6)

### 6.1 PIN-код авторизации

Реализована cookie-based авторизация для веб-пульта:

**Механизм:**
1. Все endpoint'ы (кроме `/test` и `/login`) проверяют cookie `wl_auth`
2. Если cookie отсутствует или неверный — редирект на `/login`
3. На странице `/login` — форма ввода PIN-кода (цифровой, до 8 символов)
4. При верном PIN — устанавливается cookie и редирект на `/`
5. При неверном — сообщение «Неверный PIN-код»

**PIN по умолчанию:** `"0000"`. Изменяется через свойство `WebRemoteController.Pin`.

**Страница авторизации:** Тёмная тема, золотой акцент (стиль Obsidian), заголовок «СЛАБОЕ ЗВЕНО», поле ввода с `inputmode='numeric'`, кнопка «ВОЙТИ».

### 6.2 Локализация

| Элемент | Было | Стало |
|---------|------|-------|
| Заголовок страницы | `WL iPad Remote` | `Слабое Звено — Пульт` |
| Кнопка NEXT | `NEXT` | `ДАЛЕЕ` |
| Статус-бар | `Weakest Link iPad Remote • v1.4 Live` | `Слабое Звено • Пульт v2.0` |
| Лейбл банка (host) | `BANK` | `БАНК` |
| Текст VS (host duel) | `VS` | `против` |

### 6.3 Архитектурные решения

**Почему cookie, а не Basic Auth?** Basic Auth создаёт раздражающий popup в мобильных браузерах и не даёт контроля над UI. Cookie + форма обеспечивают лучший UX.

**Почему не HTTPS?** Пульт работает в локальной сети студии. HTTPS требует сертификатов, что добавляет сложность настройки. Для LAN с PIN-кодом текущий уровень защиты достаточен.

**Файл изменён:** `WebRemoteController.cs`

---

## Итоговая сводка сессии

| Фаза | Статус | Файлы |
|-------|--------|-------|
| Баг 2: процесс не завершается | ✅ | App.xaml, OperatorPanel.xaml.cs, SidePanel.xaml.cs |
| 1: Чистка XXXX + локализация | ✅ | HostScreen.xaml.cs, HostScreenPremium.xaml.cs, WebRemoteController.cs, WinWinner.xaml |
| 2: WinWinner + анимация | ✅ | WinWinner.xaml, OperatorPanel.Gameplay.cs |
| 3: Cyrillic fix в SidePanel | ✅ | SidePanel.xaml.cs |
| 4: HostScreen bank cell | ✅ | HostScreen.xaml, HostScreen.xaml.cs |
| 5: AudienceScreen upgrade | ✅ | AudienceScreen.xaml, AudienceScreen.xaml.cs, OperatorPanel.Gameplay.cs, OperatorPanel.Voting.cs |
| 6: Веб-пульт PIN + i18n | ✅ | WebRemoteController.cs |

**Сборка:** 0 ошибок, 288 предупреждений (все предсуществующие, CA1416).
