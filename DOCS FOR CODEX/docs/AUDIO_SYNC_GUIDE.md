# AUDIO_SYNC_GUIDE

## Назначение

Этот документ фиксирует взаимосвязь:

- кнопок пульта;
- игровых событий;
- саундтреков;
- музыки раундов;
- синхронизации с таймерами;
- различий между авторским каноном, текущей реализацией и историческими слоями проекта.

Главная цель документа: больше не смешивать разные поколения аудиосистемы между собой.

## Приоритет источников

При конфликте источников использовать такой порядок:

1. Пояснения автора проекта и авторские скриншоты.
2. Актуальный визуальный и сценарный замысел шоу.
3. Свежие документы внутри `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs`.
4. Legacy-код и decompiled-слои только как reference поведения.
5. Текущий код рабочей ветки, если он не расходится с пунктами выше.

## Ключевые правила

- `READY` привязан верно: это подготовка раунда с запуском `playgame_with_general_bed.mp3`.
- `START O'CLOCK / Запуск` не равен `READY` и не должен бездумно повторять тот же трек.
- `CORRECT`, `WRONG`, `BANK` — это короткие SFX, они не должны разрушать основной bed без необходимости.
- В текущем авторском дизайне **съёмочное голосование не имеет таймера**.
- Для film-voting есть отдельная сценическая линейка `VOTING TRACKS/1..5`.
- Треки `new_voting_system*.mp3` — это отдельный слой, который нельзя автоматически считать основными stepper-треками film-voting.
- Старый режим `VOTING START / VOTING END` с таймерами `29с / 15с` — исторический, не равен текущему съёмочному голосованию.

## Аудиослои проекта

### 1. PRE-GAME / intro

- `main_theme_full.mp3`
- `intro_track_1st.mp3`
- `intro_track_2nd.mp3`
- `intro_track_3rd.mp3`
- `lets_play.mp3`

### 2. Раунд / play

- `playgame_with_general_bed.mp3`
- `general_bed.mp3`
- `Round_bed_(230).mp3`
- `Round_bed_(220).mp3`
- `Round_bed_(210).mp3`
- `Round_bed_(200).mp3`
- `Round_bed_(150).mp3`
- `Round_bed_(140).mp3`
- `Round_bed_(130).mp3`

### 3. Игровые SFX

- `CORRECT.mp3`
- `WRONG.mp3`
- `BANK.mp3`
- `Full_Bank_End.mp3`

### 4. Film-voting сценические треки

- `VOTING TRACKS/1_sting4_motor_off.mp3`
- `VOTING TRACKS/2_sting4_motor_on.mp3`
- `VOTING TRACKS/3_voting_reveal.mp3`
- `VOTING TRACKS/4_voting_discussion.mp3`
- `VOTING TRACKS/5_walkofshame+after.mp3`

### 5. Отдельные manual / utility voting-треки

- `new_voting_system v3START.mp3`
- `new_voting_system_revealing.mp3`
- `new_voting_system_before_walkshame.mp3`
- `updated_walk_of_shame_bed.mp3`
- `after_walk_of_shame_bed.mp3`
- `general_bed_revealing.mp3`
- `Voting_Bed.mp3`
- `Voting_over_with_general_bed.mp3`
- `voting_dictor_part.mp3`
- `voting_host_part.mp3`
- `voting_dictor_kiseleva.mp3`

### 6. Финал

- `final_round_prestart.mp3`
- `final_round_start.mp3`
- `sudden_death_bed.mp3`
- `duel_winner.mp3`

## Подозрительные и спорные файлы

Эти файлы существуют в `Assets`, но их нельзя автоматически считать частью канона без контекста.

| Файл | Что это значит |
|---|---|
| `Rouwnd_bed_(220).mp3` | Явная опечатка в имени; не использовать как отдельную авторитетную дорожку |
| `general_bed_revealing.mp3` | Отдельный вариант bed для вскрытия; не равен автоматически основному reveal-сценарию |
| `updated_walk_of_shame_bed.mp3` | Историческая / промежуточная версия ухода; не подменяет автоматически `VOTING TRACKS/5_walkofshame+after.mp3` |
| `Voting_Bed.mp3` | След старого timed-voting слоя; не равен текущему film-voting stepper |
| `Voting_over_with_general_bed.mp3` | След старой схемы завершения голосования с подложкой |
| `voting_dictor_part.mp3` | Старый timed-voting режим |
| `voting_host_part.mp3` | Старый timed-voting режим |

## Каноническая карта: кнопки, события, музыка

Ниже таблица не просто про текущий код, а про то, **как система должна быть устроена**.

| Зона | Кнопка / событие | Канон | Тип | Связь с таймером | Состояние в текущем коде |
|---|---|---|---|---|---|
| Pre-Game | `Открытие шоу` | `main_theme_full.mp3` | one-shot / intro | Без таймера раунда | Совпадает |
| Pre-Game | `Intro 1` | `intro_track_1st.mp3` | one-shot / intro | Без таймера раунда | Совпадает |
| Pre-Game | `Intro 2` | `intro_track_2nd.mp3` | one-shot / intro | Без таймера раунда | Совпадает |
| Pre-Game | `Правила` | `intro_track_3rd.mp3` в текущей ветке; `lets_play.mp3` лежит в assets как отдельный кандидат | one-shot / intro | Без таймера раунда | Частично определено; в коде сейчас `intro_track_3rd.mp3` |
| Раунд | `READY` | `playgame_with_general_bed.mp3` | pre-round bed / cue | Готовит раунд, но не запускает отсчёт | Подтверждено как верное |
| Раунд | `START O'CLOCK / Запуск` | Запуск таймера раунда + старт раундовой timed-bed-дорожки | timed round bed | Именно здесь начинается отсчёт раунда | Совпадает |
| Игра | `CORRECT` | `CORRECT.mp3` | SFX | Поверх раундовой музыки | Совпадает |
| Игра | `WRONG` | `WRONG.mp3` | SFX | Поверх раундовой музыки | Совпадает |
| Игра | `BANK` | `BANK.mp3` | SFX | Поверх раундовой музыки | Совпадает |
| Раунд | Достижение полного банка | `Full_Bank_End.mp3` | accent / result | Обычно завершает активный play-блок | Совпадает |
| Раунд | Конец времени раунда | Аудио определяется сценарием перехода, а не отдельным voting-timer | state transition | Конец round-timer | Частично зависит от дальнейшей сцены |
| Voting (film) | `1. ОТБИВКА` | `VOTING TRACKS/1_sting4_motor_off.mp3` | scene cue | **Без voting-timer** | Совпадает |
| Voting (film) | `2. МОТОР` | `VOTING TRACKS/2_sting4_motor_on.mp3` | scene cue | **Без voting-timer** | Совпадает |
| Voting (film) | `3. ТАБЛИЧКИ / Reveal` | `VOTING TRACKS/3_voting_reveal.mp3` | scene cue | **Без voting-timer** | Совпадает |
| Voting (film) | `4. ОБСУЖДЕНИЕ` | `VOTING TRACKS/4_voting_discussion.mp3` | scene cue / discussion bed | **Без voting-timer** | Совпадает |
| Voting (film) | `ИСКЛЮЧИТЬ` | `VOTING TRACKS/5_walkofshame+after.mp3` | elimination cue with after-bed | После выбора выбывающего | Совпадает |
| Финал | Старт финальной дуэли | `final_round_start.mp3` | one-shot / state intro | Не связан с round-timer обычных раундов | Совпадает |
| Финал | Подготовка к финалу | `final_round_prestart.mp3` | pre-final cue | До дуэли | Asset есть, но в текущем коде не привязан |
| Финал | Победа | `duel_winner.mp3` | winner cue | После завершения дуэли | Совпадает |
| Сервис | `Стоп аудио` | `StopAll()` | emergency utility | Останавливает звук, но не обязан менять state machine | Совпадает |
| Авария | `ПАНИКА` | `StopAll()` + stop timers + panic broadcast | emergency utility | Срубает аудио и таймеры | Совпадает по смыслу |

## START O'CLOCK и музыка раундов

Это один из самых важных пунктов документа.

### Авторский смысл

- `READY` подготавливает раунд.
- `START O'CLOCK` запускает сам раунд.
- Значит, начиная с `START O'CLOCK`, система должна жить уже в логике живого раунда, а не в логике pre-round cue.

### Legacy / reference-модель timed beds

В reference-слоях `START O'CLOCK` выбирал отдельный трек по номеру раунда:

| Раунд | Трек |
|---|---|
| R1 | `Round_bed_(230).mp3` |
| R2 | `Round_bed_(220).mp3` |
| R3 | `Round_bed_(210).mp3` |
| R4 | `Round_bed_(200).mp3` |
| R5 | `Round_bed_(150).mp3` |
| R6 | `Round_bed_(140).mp3` |
| R7 | `Round_bed_(130).mp3` |

Это означает:

- `READY` и `START O'CLOCK` не должны играть одно и то же в одном и том же смысле;
- раундовая музыка должна быть отдельным синхронизированным слоем;
- timed-bed должен соответствовать длительности конкретного раунда.

### Текущее состояние ветки

Сейчас в `I:\NEWEAKLINKEROID`:

- `READY` запускает `playgame_with_general_bed.mp3`;
- `START O'CLOCK` переводит игру в `Playing`, стартует `DispatcherTimer` и выбирает timed-bed по номеру раунда;
- film-stepper съёмочного голосования живёт на `VOTING TRACKS/1..5`;
- автоматический запуск `new_voting_system v3START.mp3` из film-voting убран, потому что это manual-слой, а не сценическая кнопка.

Следствие:

- основная точка расхождения `READY -> START O'CLOCK -> film-voting stepper` в текущей ветке закрыта;
- manual voting-аудио остаётся отдельным слоем и не подменяет stepper-кнопки.

## Съёмочное голосование: канон

### Главное правило

**В съёмочном голосовании таймера нет.**

Если в старых документах встречаются:

- `45 секунд`,
- `29 секунд`,
- `15 секунд`,
- `VOTING START / VOTING END`,

то это относится к старому или промежуточному режиму голосования, а не к текущему film-voting-дизайну.

### Правильная структура film-voting

1. `ОТБИВКА`
2. `МОТОР`
3. `ТАБЛИЧКИ`
4. `ОБСУЖДЕНИЕ`
5. `ИСКЛЮЧИТЬ`

### Правильная аудиолинейка film-voting

| Шаг | Кнопка | Трек |
|---|---|---|
| 1 | `ОТБИВКА` | `VOTING TRACKS/1_sting4_motor_off.mp3` |
| 2 | `МОТОР` | `VOTING TRACKS/2_sting4_motor_on.mp3` |
| 3 | `ТАБЛИЧКИ` | `VOTING TRACKS/3_voting_reveal.mp3` |
| 4 | `ОБСУЖДЕНИЕ` | `VOTING TRACKS/4_voting_discussion.mp3` |
| 5 | `ИСКЛЮЧИТЬ` | `VOTING TRACKS/5_walkofshame+after.mp3` |

### Что нельзя путать с film-voting

Следующие файлы не надо автоматически привязывать к stepper-кнопкам 1–5:

- `new_voting_system v3START.mp3`
- `new_voting_system_revealing.mp3`
- `new_voting_system_before_walkshame.mp3`
- `updated_walk_of_shame_bed.mp3`

Они относятся к другому слою системы:

- либо к ручным аудиокнопкам;
- либо к старому сценарию;
- либо к промежуточной версии звуковой режиссуры.

## Старый timed-voting режим

Этот слой всё ещё встречается в документации, поэтому его нужно явно отделить.

### Историческая модель

| Действие | Трек | Таймер |
|---|---|---|
| `VOTING START` | `voting_dictor_part.mp3` | `29с` |
| `VOTING END` | `voting_host_part.mp3` | `15с` |
| Завершение / crossfade | `general_bed.mp3` | fade-in в конце трека |
| Исключение | `updated_walk_of_shame_bed.mp3` | без отдельного voting timer |

### Статус

- Это **не** текущий канон съёмочного голосования.
- Этот режим полезен как исторический reference.
- Его нельзя смешивать с film-stepper `1..5`.

## Manual-аудиокнопки

В старых слоях проекта существовали отдельные ручные кнопки запуска аудио.

Их смысл:

- быстро вручную подать нужный трек;
- не путать это с основной кнопкой игрового сценария.

Примеры manual-треков:

| Manual-кнопка / смысл | Трек |
|---|---|
| Ручной старт voting-cue | `new_voting_system v3START.mp3` |
| Ручной reveal-cue | `new_voting_system_revealing.mp3` |
| Ручной verdict-cue | `new_voting_system_before_walkshame.mp3` |
| Ручной general bed | `general_bed.mp3` |
| Ручной after-shame / after-interview bed | `after_walk_of_shame_bed.mp3` |

Именно путаница между manual-аудио и сценическими кнопками часто ломает правильную привязку.

## Синхронизация с таймерами

## Раундовый таймер

- Источник правды по длительности: `Core/GameEngine.cs`, метод `GetRoundDuration()`.
- `READY` выставляет новый раунд, вопрос и стартового игрока.
- `START O'CLOCK` запускает `DispatcherTimer` раунда.
- Если timed-bed-модель раундов восстановлена, то именно на `START O'CLOCK` должен стартовать соответствующий `Round_bed_(X).mp3`.

## Таймер голосования

- Для текущего film-voting-дизайна — **отсутствует**.
- Любые UI-подписи или countdown в film-voting считаются неверными.

## Финальный таймер / sudden death

- `sudden_death_bed.mp3` лежит в assets как отдельный слой для финала.
- В текущей ветке прямой привязки к нему ещё нет.
- `final_round_start.mp3` уже используется как старт финальной дуэли.

## Известные конфликтные точки

### 1. `READY` vs `START O'CLOCK`

- `READY` подтверждён как корректно привязанный к `playgame_with_general_bed.mp3`.
- Начиная с `START O'CLOCK`, текущая ветка ещё не соответствует полному канону.

### 2. Film-voting vs timed-voting

- Film-voting: `VOTING TRACKS/1..5`, без таймера.
- Timed-voting: `voting_dictor_part / voting_host_part`, с таймерами `29с / 15с`.
- Это две разные системы.

### 3. Film-voting vs manual cues

- `new_voting_system*.mp3` нельзя автоматически считать stepper-треками.

### 4. Full bank

- Канон полного банка: `Full_Bank_End.mp3`.
- Старые упоминания `round_full_bank.mp3` и `round_full_bank_general_bed.mp3` относятся к другому поколению звуковой схемы.

### 5. Инвентаризация файлов не равна смысловой привязке

- Сам факт, что файл лежит в `Assets/Audio`, ещё не делает его канонической дорожкой для текущей кнопки.
- Особенно это касается voting-слоя, где рядом лежат:
  - текущие film-stepper треки,
  - старый timed-voting набор,
  - ручные utility-файлы,
  - промежуточные замены и варианты.
- Поэтому любая новая привязка должна сверяться не только с inventory, но и со сценарием кнопки.

## Практическое правило для будущих правок

Перед любым аудио-фиксом проверять:

1. Это сценическая кнопка или ручная аудиокнопка?
2. Это текущий film-voting или старый timed-voting?
3. Этот трек живёт поверх таймера, вместе с таймером или вне таймера?
4. Это подтверждено автором проекта или только старой документацией?

Если ответов нет, не привязывать трек автоматически.

## Файлы-ориентиры

- Текущая ветка:
  - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Session.cs`
  - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Gameplay.cs`
  - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Voting.cs`
  - `I:\NEWEAKLINKEROID\Views\OperatorPanel.Shell.UI.cs`
  - `I:\NEWEAKLINKEROID\Audio\AudioManager.cs`
  - `I:\NEWEAKLINKEROID\Core\GameEngine.cs`
- Документация:
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\Project_Status_Report.md`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\Project_Progress_Detailed.md`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\ROUND_FLOW_EDGE_CASES_RU.md`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\VOTING_AND_STATS_SYSTEM.md`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\ИНСТРУКЦИЯ_СОЗДАНИЕ_ПРОЕКТА_С_НУЛЯ.md`
  - `I:\NEWEAKLINKEROID\DOCS FOR CODEX\docs\OPERATORPANEL_CONTROL_MATRIX_RU.md`
- Legacy/reference:
  - `I:\WEAKEST LINK SOPFTWARE AI TESTERING FINALE REFACTORED\Views\OperatorPanel.Gameplay.cs`
  - `I:\WEAKEST LINK SOPFTWARE AI TESTERING FINALE REFACTORED\_ilspy_out\WeakestLink.Views\OperatorPanel.cs`

## Вывод

Аудиосистема проекта состоит не из одной линейки файлов, а минимум из четырёх разных слоёв:

1. PRE-GAME / intro.
2. Раундовые bed-треки и игровые SFX.
3. Текущий film-voting stepper без таймера.
4. Старые timed-voting и manual-аудиотреки.

Главная ошибка при восстановлении — смешивать эти слои.

Этот документ фиксирует, что:

- `READY` уже определён правильно;
- `START O'CLOCK` должен жить на timed-bed раунда и уже так работает в текущей ветке;
- film-voting должен жить на `VOTING TRACKS/1..5`;
- timer-based voting и manual voting-audio — это отдельные режимы, не равные текущему дизайну.
