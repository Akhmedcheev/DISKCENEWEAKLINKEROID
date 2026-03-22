# Сложные сценарии и граничные случаи (оригинал)

**Источник:** `Core/GameState.cs`, `Core/GameEngine.cs`, `Views/OperatorPanel.xaml.cs` (обработчики таймера, голосования, финала), `Audio/AudioManager.cs` (косвенно через имена треков в логах).

**Предположение / вероятно** не используется ниже; если факт не выведен из кода — помечено «не подтверждено».

---

## Машина состояний

**Подтверждено:** `GameState` в `Core/GameState.cs`:

`Idle` → `IntroOpening` → `IntroNarrative` → `PlayerIntro` → `RulesExplanation` → `RoundReady` → `Playing` → `RoundSummary` → `Voting` → `Discussion` → `Reveal` → `Elimination` → … → `FinalDuel`.

---

## Round summary

- Переход в состояние, где показываются итоги раунда: логи вида «Таймер раунда остановлен. Показ итогов раунда» в `OnEngineStateChanged` / таймере — **подтверждено по строкам `Log` в `OperatorPanel.xaml.cs`**.  
- Банк раунда переносится в общий при переходе к следующему раунду — логика в `BtnNextRound_Click` / движке (**подтверждено по наличию сообщений лога** «Банк раунда перенесён…»).

---

## Голосование / обсуждение / вскрытие / вердикт

- Состояния `Voting`, `Discussion`, `Reveal`, `Elimination` заданы в `GameState`.  
- В `OperatorPanel.xaml.cs` есть методы с логами: запуск голосования, завершение по времени или по полным голосам, вскрытие, hot discussion, исключение, walk of shame — **подтверждено по именам методов и `Log("...")`**.  
- **Комментарий в коде:** `// Voting timer fields removed — voting system pending redesign` — **подтверждено:** часть таймерной логики голосования помечена как переработка; полное поведение **может быть неполным** относительно дизайна.

---

## Префинал / раунд с 2 игроками

**Подтверждено по `GameEngine.GetRoundDurationSeconds`:** если активных игроков **2**, длительность **90** сек (комментарий «Предфинал»).  
**Подтверждено по логам в `OperatorPanel.xaml.cs`:** сообщения про префинал, удвоение банка, отключение голосования — при `CurrentRound`/состоянии (искать «Префинальный»).

---

## Full bank (максимальная цепочка)

- `MaxRoundBank` = **50000** (`GameEngine`).  
- Событие `MaxBankReached` — **подтверждено**.  
- В UI: логи «МАКСИМАЛЬНЫЙ БАНК ДОСТИГНУТ!», вызовы `ShowFullBank` на экранах ведущего, трек `Full_Bank_End.mp3` — **подтверждено по `OperatorPanel.xaml.cs`**.

---

## Sudden death (финальная дуэль)

**Подтверждено по `GameEngine.CheckFinalStatus`:**

- После 5 пар ответов при равном счёте выставляется `IsSuddenDeath = true`, добавляются ячейки для дополнительных пар.  
- В sudden death после завершения пары при равенстве счёта добавляются ещё ячейки; при разном — `EndFinal`.

**Подтверждено по `OperatorPanel.xaml.cs`:** отдельная музыка `sudden_death_bed.mp3`, флаги `_isSuddenDeathMusicPlayed`, `_suddenDeathMessageSent`, сообщения HOST для sudden death.

---

## Финальная дуэль

- `StartFinalDuel`, `GetNextFinalQuestion`, `ProcessFinalAnswer` — **GameEngine**.  
- UI: `HeadToHeadPanel`, `BtnApplyDuel`, `BtnStartDuel`, `BtnDuelCorrect` / `BtnDuelWrong` — **XAML**.  
- Отправка `DUEL_UPDATE` по TCP — логи в `OperatorPanel.xaml.cs` — **подтверждено**.

---

## Принудительная остановка / сброс / аварийные переходы

**Подтверждено по поиску в `OperatorPanel.xaml.cs`:**

- `BtnDebugEndRoundTimer_Click` — отладочный принудительный конец.  
- Сообщения «ПАНИКА», «ЭКСТРЕННАЯ ОСТАНОВКА», «BREAK GAME» — в соответствующих обработчиках (точные имена методов — grep по файлу).  
- `LstLog.Items.Clear()` при закрытии сессии — сброс лога UI.

---

## Ничья при голосовании

**Подтверждено по логам:** сценарии «НИЧЬЯ (Сценарий А)» и «(Сценарий Б)» с разной логикой — строки `Log` в обработчике состояния/голосования.

---

## Особые комментарии к достоверности

- **Автопилот** (`RunFullAutoBotGameAsync` и др.) — сценарий тестовый; не смешивать с ручным эфиром.  
- **AI Host / Gemini** — отдельные ветки; не все пути покрыты в этом документе.

---

### Практическая ценность для clean-room

- Можно **восстановить порядок состояний** и критерии sudden death **точно** из `GameEngine`.  
- Для голосования сверять с текущим `OperatorPanel.xaml.cs` и комментариями про **pending redesign**.  
- **Не подтверждено без тестов:** времена таймеров голосования и все аудио-триггеры в железе.
