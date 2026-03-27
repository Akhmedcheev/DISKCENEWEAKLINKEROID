# HANDOFF — Claude Polish Session (2026-03-27)

## Ветка: `claude-polish`
## Сборка: 0 ошибок, 0 warnings
## Тесты: 59/59

---

## Что сделано в этой сессии

### 1. ТВ-оверлей (BroadcastWindow) — автоматика переходов

Реализована полная автоматическая логика смены графики на ТВ-оверлее, как в оригинальной телеигре Первого канала:

| Момент | Что на оверлее | Автоматически |
|--------|---------------|---------------|
| Голосование (Voting/Reveal/Discussion/Elimination) | Чистый зелёный хромакей | Да |
| 30 сек после исключения (трек `5_walkofshame+after.mp3`) | Графика общего банка | Да |
| «К раунду» (Idle) | Зелёный (банк появится по таймеру) | Да |
| Ready (`PrepareRound()`) | Цепочка + таймер | Да |
| Playing | Цепочка + таймер | Да |

**Ключевые детали:**
- Таймер `_postEliminationBankTimer` (30 сек) НЕ отменяется при «К раунду» — только при Ready
- Все force-режимы отключаются при голосовании (чистый зелёный экран)
- Банк-оверлей не блокируется в состоянии Elimination (убран из `isVotingPhase`)

### 2. Упрощение управления графикой

**Было:** 6 кнопок на вкладке «Графика» (Classic, Premium, Таймер, Цепочка, Оба, Банк, Дуэль, Лого)
**Стало:** 3 кнопки прямо в режиме раунда: **Раунд / Банк / Дуэль**

- Цепочка и таймер — единая сущность «Раунд»
- Premium — единственный стиль (Classic убран из UI, код сохранён)
- Кнопки взаимоисключающие
- Секция ТВ-оверлея встроена в режим раунда (не на отдельной вкладке)
- Добавлена кнопка «Открыть ТВ-оверлей» в эту же секцию
- Секция скрывается во время голосования

### 3. Позиционирование текста на шайбах

Проведена точная калибровка позиционирования текста по центру верхнего эллипса 3D-текстур:

| Элемент | Текстура | Центр эллипса | Шрифт |
|---------|----------|--------------|-------|
| Чипы цепочки | `moneytree_blue/red` (1024×374) | 45.7% высоты | Impact Bold |
| Банк (шайба) | `FIXED_NEW_BANK.png` (778×563) | 49.1% высоты | Impact Bold |
| Таймер | `FIXED_NEW_TIMER.png` (778×563) | 50.5% высоты | Impact Bold |
| Банк-оверлей | `overlay_bank.png` (1536×613) | 52.4% высоты | Impact Bold |

- Чёрный контур: `DropShadowEffect` (BlurRadius=2, ShadowDepth=0, Opacity=1.0)
- Красный/жёлтый цвет таймера — только при `GameState.Playing`
- `SyncBroadcastWindow()` добавлен в `PrepareRound()` для актуальных цифр

### 4. Размеры и расстояния цепочки

- Базовая ширина чипа: 200px (было 170)
- Canvas: 480px ширина
- bankGap: 0 (банк вплотную к цепочке)
- Банк привязан к позиции `lastChipTop + rowPitch` — расстояние от последнего чипа до банка равно расстоянию между чипами

### 5. Автозапуск BroadcastWindow

- При старте приложения автоматически открывается BroadcastWindow в полноэкранном режиме
- Убран автозапуск SidePanel (Монитор 2)
- Реализовано в `OperatorPanel_Loaded`

### 6. Fix: ChainCanvas layout pass

При переключении `ChainCanvas` из Collapsed в Visible, `ActualHeight` ещё 0 — WPF не пересчитал layout. `RebuildChain` откладывается на один layout pass через `Dispatcher.InvokeAsync` с приоритетом `Loaded`.

### 7. Дуэль-оверлей без финалистов

`SetForceDuelOverlay(true)` теперь показывает оверлей даже без назначенных финалистов (для тестирования).

### 8. Восстановлена навигация DirectorSidebarTabsHost

`RefreshRightPanelForContext()` безусловно ставил `Visibility.Collapsed` — навигационная полоска с табами скрывалась. Добавлен `Visibility.Visible` для режимов RoundControl и VotingControl.

### 9. Документация

- Обновлены `BROADCAST_WINDOW_DOCUMENTATION.md` и `BROADCAST_WINDOW_GRAPHICS.md`
- Дополнен `README.md`: VisualParity.cs, Mirror Views, система тем, уточнения по BroadcastWindow/AudienceScreen

---

## Файлы изменённые в сессии

| Файл | Что изменено |
|------|-------------|
| `Views/BroadcastWindow.xaml` | Таймер: размер, Viewbox, Impact Bold |
| `Views/BroadcastWindow.xaml.cs` | Force-флаги, автопереходы, позиционирование текста, layout pass fix |
| `Views/OperatorPanel.xaml` | Секция ТВ-оверлея (3 кнопки), Classic скрыт |
| `Views/OperatorPanel.xaml.cs` | `_broadcastForceRoundGraphics`, `_postEliminationBankTimer`, автозапуск BroadcastWindow |
| `Views/OperatorPanel.Broadcast.cs` | Обработчики кнопок Раунд/Банк/Дуэль, взаимоисключение |
| `Views/OperatorPanel.Gameplay.cs` | `PrepareRound()`: force round + SyncBroadcastWindow, `SchedulePostEliminationBankOverlay` |
| `Views/OperatorPanel.Voting.cs` | Сброс force-флагов при голосовании |
| `README.md` | Mirror Views, темы, VisualParity, уточнения |
| `DOCS FOR CODEX/BROADCAST_WINDOW_DOCUMENTATION.md` | Все новые секции |
| `DOCS FOR CODEX/BROADCAST_WINDOW_GRAPHICS.md` | Premium единственный стиль |

---

## Незакоммиченные изменения

Только документация (`BROADCAST_WINDOW_DOCUMENTATION.md`, `BROADCAST_WINDOW_GRAPHICS.md`). Исходный код закоммичен.

---

## Нерешённых проблем нет

Все задачи сессии завершены. Сборка чистая, тесты проходят.

---

## Важные правила (из опыта сессии)

1. **Pass = WrongAnswer** — это продуктовое решение, НЕ баг. Пас равнозначен неправильному ответу по правилам шоу
2. **BroadcastWindow** = ТВ-оверлей (графика поверх видеосъёмки в эфире), НЕ отдельное окно трансляции
3. **AudienceScreen** = экран статистики для игроков в студии (название класса исторически неточное)
4. **Приложение полностью полноэкранное** (borderless fullscreen)
5. **OperatorPanel** — утилитарное боевое окно. Аналитика и статистика — на Мониторе 2 (SidePanel)
6. При калибровке текста на шайбах — центр верхнего эллипса, НЕ геометрический центр всей текстуры
7. Пользователь предпочитает итеративную визуальную подгонку по скриншотам — не пытаться угадать с первого раза
