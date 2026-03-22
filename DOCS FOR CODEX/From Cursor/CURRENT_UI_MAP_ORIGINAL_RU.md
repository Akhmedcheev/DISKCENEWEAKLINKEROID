# Карта UI оригинального OperatorPanel

**Файл:** `Views/OperatorPanel.xaml` (+ `Views/OperatorPanel.xaml.cs` для обработчиков).  
**Окно:** `Title="Слабое Звено — Панель оператора"`, `StartupUri` в `App.xaml` указывает на этот XAML.

---

## Легенда

- **Подтверждено по XAML/коду** — есть в репозитории.  
- **Не подтверждено по коду** — явно отмечено.

---

## Уровень 1: оболочка окна

| Зона | Описание | x:Name (ключевые) |
|------|-----------|-------------------|
| Верхняя строка 35px | Логотип, «Слабое Звено — Оператор», сессия, режим (Репетиция), состояние игры | `TxtTitleBarMode`, `TxtTitleSession`, `TitleModeBadge`, `TxtTitleGameState` |
| Правая часть title bar | QR (иконка), скриншот, настройки, расширенный режим, свернуть/развернуть/закрыть | `BtnTitleQR`, `BtnTakeSelfie`, `BtnTitleSettings`, `TglExtendedMode`, `BtnTitleMinimize`, `BtnTitleMaximize`, `BtnTitleClose` |

**Замечание по QR в title bar:** у `BtnTitleQR` в XAML **нет** `Click=` — **не подтверждено по коду**, что иконка в title bar открывает QR; отдельная кнопка `BtnShowQr` в зоне игры имеет `Click="BtnShowQr_Click"`, но в code-behind обработчик **пустой** (`/* TODO: implement */`), а `QrPopup.IsOpen` в `OperatorPanel.xaml.cs` **не найден** — **подтверждено по коду:** всплывающее окно QR из разметки **не открывается** программно в текущем исходнике. Изображение кода генерируется при инициализации (`QrCodeImage`).

---

## Сетка контента (основная)

- Колонка 0 (48px): **Activity Bar** — навигация иконками.  
- Колонка 1: основной контент с подстроками `RowDefinitions`: Debug (auto), статус-бар игры (auto), «Вы сделали» (auto), рабочая область (*).

### Activity Bar (левая полоса)

| Элемент | Подпись/иконка | x:Name | Click |
|---------|----------------|--------|-------|
| Лобби | Segoe MDL2 E80F | `NavBtnSetup` | `NavBtn_Click` |
| Игра | E768 | `NavBtnPlay` | `NavBtn_Click` |
| Аналитика | E9D9 | `NavBtnStats` | `NavBtn_Click` |
| Редактор | E70F | `NavBtnEditor` | `NavBtn_Click` |
| Участники | E77B | `NavBtnParticipants` | `BtnShowParticipants_Click` |
| Настройки | E713 | `NavBtnSettings` | `BtnTitleSettings_Click` |

Скрытые элементы для локализации: `NavTxtSetup` … `NavTxtEditor` (текстовые метки).

---

## Плавающая панель «Инструменты» (`ServiceSidePanel`)

- `Width="250"`, `Visibility="Collapsed"`, открывается через `TglServicePanel` (в шапке зоны игры).  
- Блок **ЭКРАНЫ:**  
  - `BtnScreenPremium` — «ЭКРАН ВЕДУЩЕГО (OLD)» → `BtnOpenHostPremium_Click`  
  - `BtnScreenModPremium` — «ЭКРАН ВЕДУЩЕГО (NEW)» → `BtnOpenHostModernPremium_Click`  
  - `BtnScreenBroadcast` — «📡 ТРАНСЛЯЦИЯ» → `BtnOpenBroadcast_Click`  
  - `BtnScreenAudience` — «🎭 ЗРИТЕЛИ» → `BtnOpenAudience_Click`  
  - `BtnAddSidePanel` + `TxtAddSidePanelBtn` «＋ МОНИТОР 2» + `PopupAddSidePanel` — монитор 2 / вкладки.  
- Кнопки хромакея: `BtnChromaColor_Click` с `Tag` цветов.  
- Крупные кнопки: Участники, Редактор вопросов, Аналитика, Самотест — см. матрицу в `OPERATORPANEL_CONTROL_MATRIX_RU.md`.

---

## Центральная карточка (`CentralSlot`)

Внутри — `Grid` с контекстами:

| Контекст | x:Name | Назначение |
|----------|--------|------------|
| Лобби | `SetupContext` | `SetupPanel`, ростер `LstPlayers`, кнопки утверждения/старта сессии |
| Игра (основной стол) | `PlayContext` | Вопросы, таймер-хаб, кнопки CORRECT/WRONG/BANK, `GamePlayPanel` и т.д. |
| Финал | `HeadToHeadPanel` | Дуэль, `BtnStartDuel`, `BtnDuelCorrect` / `BtnDuelWrong` |
| Аналитика | `AnalyticsContext` | `AnalyticsPlayersGrid`, фильтры, экспорт, голосование/съёмка |
| Редактор | `EditorContext` | редактор JSON/SQLite вопросов |

`VisualStateManager` (`GameFlowStates`) переключает видимость `SetupPanel`, `PlayContext`, `GamePlayPanel`, `HeadToHeadPanel` и др.

---

## Оверлеи (корневой уровень)

| Оверлей | x:Name | ZIndex |
|---------|--------|--------|
| Участники (список) | `ParticipantsOverlay` | 200 |
| Досье игрока | `DossierOverlay` | 300 |
| Логи | `LogContainer` | 100 (внутри колонки контента) |

---

## Нижняя строка окна (не путать с игровым статус-баром)

- Строка `Grid.Row="2"` всего окна: градиент, «LIVE», `TxtStatusBarInfo`, справа `BtnToggleLogs` + `TxtLogToggleLabel` — см. `LOG_PANEL_BEHAVIOR_RU.md`.

---

## Отдельные окна (не вкладки)

Окна создаются из code-behind `OperatorPanel.xaml.cs` (поля типа `HostScreen`, `BroadcastWindow`, `AudienceScreen`, `SidePanel`):

- Несколько вариантов **Host** (classic / modern / premium / modern premium).  
- **BroadcastWindow** — `Views/BroadcastWindow.xaml`.  
- **AudienceScreen**.  
- **SidePanel** — «Монитор 2» (может быть несколько экземпляров в списке `_sidePanels`).

**Подтверждено по коду:** `TryAutoOpenSidePanelOnLoad` открывает `SidePanel` при числе мониторов ≥ 2 (`Win32Screens.AllScreens()`).

---

### Практическая ценность для clean-room

- Можно восстановить **иерархию**: левая навигация → центральные контексты → отдельные окна для вывода.  
- **Обязательно проверить:** реализацию QR (см. раздел выше), паритет по вариантам экрана ведущего и автоподъём боковой панели.  
- **Не подтверждено:** визуальное соответствие без скриншотов/DPI.
