# Handoff: Claude → Codex

**Дата:** 23.03.2026
**Ветка:** `claude-rebuild`
**Сборка:** 0 ошибок, 0 предупреждений
**Тесты:** 25/25 пройдено

---

## Почему Claude подхватил проект

Codex стал временно недоступен. Пользователь попросил Claude продолжить rebuild по спецификации `CLAUDE_REBUILD_SPEC.md` — действуя как Codex, по порядку чеклиста (раздел 11 спецификации).

---

## Что было до Claude

Codex реализовал основу проекта (коммит `95ed7b3`):
- 53 файла `.cs`, 8 файлов `.xaml`
- GameEngine, StatsAnalyzer, QuestionProvider, AudioManager — ядро
- GameServer (TCP 8888), GameClient, WebRemoteController (HTTP 9000)
- OperatorPanel с 7 partial classes, 5 контекстов (Setup/Play/Analytics/Editor/Settings)
- HostScreenPremium, SidePanel, AudienceScreen
- 7 тестовых наборов (25 тестов)
- Obsidian Design System (стили, палитра)

---

## Что сделал Claude (2 коммита)

### Коммит `bcc49cf` — feat: Settings page, Service panel, hotkeys, Web Remote

**Новый файл:** `Views/OperatorPanel.Settings.cs` (partial class)

**SettingsContext** (полная замена старого, который был только со статусами):
- Toggle языка RU/EN
- Checkbox «Пропустить вступление» (`_skipIntro`)
- Checkbox «Подзвучивать события» (`_soundEvents`) — управляет SFX
- Слайдеры громкости: Музыка (`_musicVolume`) / Эффекты (`_sfxVolume`) 0–100
- Хромакей-пресеты (зелёный, синий, розовый) → Broadcast CHROMAKEY
- PIN-код Web Remote + сброс
- Блок диагностики (TCP, Host, Web Remote, Monitor 2, Audio)

**Секция «Сервис»** в правой панели «Пульт режиссёра» (XAML):
- Стоп аудио
- Перезапуск раунда
- Close Session
- **! ПАНИКА !** (красная кнопка, аварийная остановка — Broadcast PANIC|EMERGENCY_STOP)

**Горячие клавиши** (Window_KeyDown, только в Playing/FinalDuel):
- `→` Right = CORRECT
- `←` Left = WRONG
- `Space` = BANK

**Web Remote** — 7 новых команд: `votestart`, `reveal`, `verdict`, `eliminate`, `nextround`, `panic`, `stopaudio`

**HostScreenPremium** — новые обработчики:
- `CHROMAKEY` — смена Background
- `PANIC` — оверлей «АВАРИЙНАЯ ОСТАНОВКА»
- `RESET_GAME` — полный сброс дисплея

**Громкость** подключена ко всем Play/PlaySfx вызовам:
- PRE-GAME треки (Opening, Intro 1/2, Rules) → `_musicVolume`
- Game bed → `_musicVolume`
- SFX (correct, wrong, bank) → `_sfxVolume`, только если `_soundEvents == true`

**Walk of Shame** — аудио при выбывании игрока

**NEXT ROUND** — кнопка в аналитике рядом с ELIMINATE + CLEAR_ELIMINATION при переходе

### Коммит `20c05ad` — feat: audio cues for voting, final duel, victory, full bank

- Voting start → `voting_start.mp3`
- Reveal → `voting_reveal.mp3`
- Final duel start → `final_duel_start.mp3`
- Victory → `victory.mp3`
- Full bank (50 000) → `full_bank.mp3` (SFX)
- `Assets/Audio/AUDIO_MAP.md` — полная карта всех нужных MP3

---

## Изменённые файлы (суммарно)

| Файл | Что изменилось |
|------|---------------|
| `Views/OperatorPanel.xaml` | SettingsContext переписан, секция Сервис добавлена, NEXT ROUND кнопка, KeyDown |
| `Views/OperatorPanel.Settings.cs` | **НОВЫЙ** — partial class для настроек, горячих клавиш, панели сервис |
| `Views/OperatorPanel.xaml.cs` | Web Remote: +7 команд |
| `Views/OperatorPanel.Gameplay.cs` | SFX через `_soundEvents`/`_sfxVolume`, final duel audio+log |
| `Views/OperatorPanel.Session.cs` | PRE-GAME треки через `_musicVolume` |
| `Views/OperatorPanel.Voting.cs` | Voting/reveal audio, walk of shame, NEXT ROUND handler, CLEAR_ELIMINATION |
| `Views/OperatorPanel.Shell.UI.cs` | Victory audio, full bank SFX, улучшенный лог |
| `Views/HostScreenPremium.xaml.cs` | CHROMAKEY, PANIC, RESET_GAME |
| `Assets/Audio/AUDIO_MAP.md` | **НОВЫЙ** — карта MP3 файлов |

---

## Что ещё НЕ сделано (GAP с эталоном)

### ВЫСОКИЙ приоритет
1. **FilmVotingPanel** (съёмочное голосование) — stepper ОТБИВКА → МОТОР → ТАБЛИЧКИ → ОБСУЖДЕНИЕ. В XAML нет, в code-behind нет.
2. **UI финальной дуэли на пульте** — в PlayContext нет визуального табло дуэли (имена, счёт, точки). HostScreen показывает дуэль, пульт — нет.
3. **TransitionOverlay** между раундами — overlay не реализован.

### СРЕДНИЙ приоритет
4. **Полная локализация** — `_currentLang` заведён, но тексты UI не переключаются.
5. **SidePanel** — синхронизация 6 Bento-карт внизу (ФОНД, НЕВЕРНО, ЦО ПРАВДА, ОБЩИЙ БАНК, В ЦЕПИ) не проверена.
6. **AudienceScreen** — обработка CHROMAKEY, PANIC, RESET_GAME не добавлена (только на HostScreen).
7. **Аудиофайлы** — папка `Assets/Audio/` пуста (MP3 авторские, не в репо). AudioManager gracefully логирует.

### НИЗКИЙ приоритет
8. **Web Remote порт** — 9000 в коде, на скриншотах 8080/8081. Решить с пользователем.
9. **Пульсация таймера** при ≤10 секунд — в HostScreen красный текст есть, анимации пульса нет.
10. **TCP fallback** портов 8889–8892 — по спецификации нужен, в коде только один порт.

---

## Замечание пользователя

> «Раунд всегда начинается с того что 1000 уже выделена в цепочке — выделение это не выигранная сумма, а target сумма.»

**Статус:** уже реализовано корректно. `RefreshBankChainVisuals()` использует `Math.Max(1, CurrentChainIndex)` — 1000₽ подсвечена с самого начала как target. То же на HostScreen.

---

## Как собрать и запустить

```bash
cd I:/NEWEAKLINKEROID
dotnet build -c Debug
dotnet test Tests/WeakestLink.Tests.csproj
cmd.exe /c "start bin\Debug\net10.0-windows\WeakestLink.exe"
```
