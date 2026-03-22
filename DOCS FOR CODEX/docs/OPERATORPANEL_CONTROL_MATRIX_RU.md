# Матрица управления OperatorPanel (оригинал)

**Источник:** `Views/OperatorPanel.xaml` (разметка, `Click=`), `Views/OperatorPanel.xaml.cs` (обработчики).  
Частичные классы в этом репозитории **не используются** для `OperatorPanel` — логика в одном `OperatorPanel.xaml.cs` (очень большой файл).

**Состояние/контекст** указаны кратко; точное включение кнопок — в `UpdateButtonStates` и связанных методах (поиск по `OperatorPanel.xaml.cs`).

---

## Старт раунда / часы

| Блок UI | Надпись (Content) | x:Name | Обработчик | Контекст | Что делает (по коду) |
|---------|-------------------|--------|------------|----------|----------------------|
| Нижняя панель игры | «Готов» / динамика | `BtnStartRound` | `BtnReady_Click` | Игра | Подготовка раунда (READY) |
| Нижняя панель | «Старт» / иконка | `BtnPlay` | `BtnPlay_Click` | `RoundReady` → запуск таймера | Старт раунда |
| Нижняя панель | «Завершить» | `BtnNextRound` | `BtnNextRound_Click` | Переход после раунда | Завершение раунда / сценарий next |
| Отладка | «FORCED END» | `BtnDebugEndRoundTimer` | `BtnDebugEndRoundTimer_Click` | `Visibility="Collapsed"` по умолчанию | Принудительный конец |

**Подтверждено по XAML:** строки с `BtnStartRound` / `BtnPlay` / `BtnNextRound` (~2550 в `OperatorPanel.xaml`).

---

## Игровые действия (основной раунд)

| Надпись | x:Name | Обработчик | Примечание |
|---------|--------|------------|------------|
| (play) | `BtnPlay` | `BtnPlay_Click` | Дублирует смысл «старт часов» в шапке |
| WRONG | `BtnWrong` | `BtnWrong_Click` | Неверный ответ |
| BANK | `BtnBank` | `BtnBank_Click` | Банк |
| CORRECT | `BtnCorrect` | `BtnCorrect_Click` | Верно |
| Следующий вопрос | `BtnNextQuestion` | `BtnNextQuestion_Click` | `LoadNextQuestion()` |

Клавиатура: `OnKeyDown` — Space/C → BANK; Right/A → CORRECT; Left/B/Down → WRONG; Enter → в зависимости от состояния Play или Next Question.

**Кнопки PASS в XAML нет** — действие «пас» на веб-пульте в `HandleRemoteCommand` привязано к `BtnWrong_Click` (см. `NETWORK_AND_SCREENS_ORIGINAL_RU.md`).

---

## Финальная дуэль

| Надпись | x:Name | Обработчик |
|---------|--------|------------|
| ПРИМЕНИТЬ | `BtnApplyDuel` | `BtnApplyDuel_Click` |
| СТАРТ ДУЭЛИ | `BtnStartDuel` | `BtnStartDuel_Click` |
| ВЕРНО | `BtnDuelCorrect` | `BtnDuelCorrect_Click` |
| НЕВЕРНО | `BtnDuelWrong` | `BtnDuelWrong_Click` |

---

## Голосование / съёмка / исключение (фрагменты XAML)

| Надпись | Обработчик | Примечание |
|---------|------------|------------|
| Старт голосования | `BtnStartVoting_Click` | В разметке `IsEnabled="False"` — зависит от логики включения |
| Конец голосования | `BtnEndVoting_Click` | |
| Вскрытие | `BtnReveal_Click` | |
| Hot Discussion | `BtnHotDiscussion_Click` | |
| Подтвердить голоса | `BtnConfirmVotes_Click` | |
| Исключить | `BtnEliminate_Click` | |
| К финалу | `BtnToFinal_Click` | `Visibility="Collapsed"` по умолчанию |

Съёмочные кнопки: `BtnFilmSting_Click`, `BtnFilmMotor_Click`, `BtnFilmReveal_Click`, `BtnFilmDiscussion_Click`, `BtnFilmEliminate_Click`.

Аудио: `BtnMusicReveal_Click`, `BtnMusicVerdict_Click`, `BtnGeneralBed_Click`, `BtnAfterInterviewBed_Click`, `BtnStopAudio_Click`.

---

## QR / монитор 2 / экраны

| Элемент | x:Name | Обработчик | Поведение |
|---------|--------|------------|-----------|
| QR в title | `BtnTitleQR` | (нет в XAML) | — |
| QR в игре | `BtnShowQr` | `BtnShowQr_Click` | **Пустой TODO в .cs** — попап не открывается кодом |
| Монитор 2 (шапка) | `BtnHeaderMonitor2` | `BtnHeaderMonitor2_Click` | Открытие SidePanel |
| Монитор 2 (инструменты) | `BtnAddSidePanel` | `BtnAddSidePanel_Click` | Меню вкладок |

Экраны ведущего / трансляция / зрители — см. панель `ServiceSidePanel` в `CURRENT_UI_MAP_ORIGINAL_RU.md`.

---

## Редактор / аналитика / настройки

| Надпись | x:Name | Обработчик |
|---------|--------|------------|
| ✎ РЕДАКТОР ВОПРОСОВ | `BtnToggleQuestionEditor` | `BtnToggleQuestionEditor_Click` |
| 📊 АНАЛИТИКА | `BtnToggleAnalytics` | `BtnToggleAnalytics_Click` |
| 🧪 САМОТЕСТ | `BtnSelfTest` | `BtnSelfTest_Click` |
| Настройки (title) | `BtnTitleSettings` | `BtnTitleSettings_Click` |

Экспорт CSV/HTML: `BtnExportCSV` / `BtnExportHTML` (и дубли `BtnExportCSV2` в боковой панели — проверить актуальность в XAML).

---

## Логи

| Надпись | x:Name | Обработчик |
|---------|--------|------------|
| `[>_] Логи` / `[>_] Скрыть` | `TxtLogToggleLabel` | — |
| Кнопка | `BtnToggleLogs` | `BtnToggleLogs_Click` |

---

## Лобби

| Надпись | x:Name | Обработчик |
|---------|--------|------------|
| Утвердить состав | `BtnRosterConfirm` | `BtnRosterDone_Click` |
| Старт сессии | `BtnStartSession` | `BtnStartSession_Click` |
| Заполнить случайно | контекстное меню / кнопки | `BtnFillRandom_Click` |

## Заглушки в code-behind (регион «Stub handlers»)

В конце `OperatorPanel.xaml.cs` помечены **пустые** обработчики (только для компиляции ссылок XAML):

- `BtnShowQr_Click`
- `BtnCloseVotePopup_Click`
- `TxtEditorSearch_TextChanged`
- `BtnEditorSearchClear_Click`
- `BtnEditorFilter_Click`
- `BtnFilmResetVoting_Click`

**Подтверждено по коду:** строки ~7683–7689. Для этих элементов заявленное в XAML поведение по клику **не реализовано**.

---

### Практическая ценность для clean-room

- Таблица пригодна для **чеклиста** переноса: каждая строка — кандидат на тест.  
- Особые места: **PASS** (веб), **QR** (пустой обработчик), **включение** голосования.  
- **Не подтверждено по коду:** полная таблица `IsEnabled` для каждого `GameState` без чтения всего `UpdateButtonStates`.
