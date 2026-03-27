# Таблица последовательности включения/выключения кнопок для Codex X

| Этап (состояние) | Кнопки, **включённые** | Кнопки, **выключенные** |
|------------------|------------------------|--------------------------|
| **1. Инициализация / Idle** | `BtnStartRound`, `BtnStartSession` | все остальные |
| **2. Запуск раунда** | `BtnStartVoting` (если режим *Express*), `BtnStartRound` (для перехода в `RoundSummary`) | `BtnStartSession`, `BtnStartVoting` (в *Full*), `BtnEndVoting`, `BtnReveal`, `BtnHotDiscussion`, `BtnEliminate` |
| **3. RoundSummary** (показ итогов раунда) | `BtnStartVoting` (оранжевый), `BtnStartSession` (если требуется) | `BtnEndVoting`, `BtnReveal`, `BtnHotDiscussion`, `BtnEliminate` |
| **4. Voting – Express** (шаг 1) | `BtnStartVoting` (активна) | `BtnEndVoting`, `BtnReveal`, `BtnHotDiscussion`, `BtnEliminate` |
| **5. Voting – Express** (шаг 2) – после нажатия **Vote** | `BtnEndVoting` | `BtnStartVoting`, `BtnReveal`, `BtnHotDiscussion`, `BtnEliminate` |
| **6. Voting – Express** (шаг 3) – после **End** | `BtnReveal` | `BtnStartVoting`, `BtnEndVoting`, `BtnHotDiscussion`, `BtnEliminate` |
| **7. Voting – Express** (шаг 4) – после **Reveal** | `BtnHotDiscussion` | `BtnStartVoting`, `BtnEndVoting`, `BtnReveal`, `BtnEliminate` |
| **8. Discussion** (обсуждение) | `BtnEliminate`, `BtnHotDiscussion` (может оставаться активной) | `BtnStartVoting`, `BtnEndVoting`, `BtnReveal` |
| **9. Elimination** (исключение) | `BtnStartRound` (для следующего раунда) | все остальные |
| **10. Префинал (2 игрока, без голосования)** | `BtnToFinal` (перейти к финалу) | `BtnStartVoting`, `BtnEndVoting`, `BtnReveal`, `BtnHotDiscussion`, `BtnEliminate` |
| **11. Финал** | `BtnEndShow` (завершить шоу) | все остальные |

*Примечания*
1. **Express‑режим** – последовательный степпер `BtnStartVoting → BtnEndVoting → BtnReveal → BtnHotDiscussion` (см. `Views/OperatorPanel.xaml`).
2. **Full‑режим** (STATS) – после заполнения таблицы голосов активируется `BtnConfirmVotes`, затем `BtnEliminate`.
3. В режиме **Film** логика аналогична Full, но управляется через `FilmVotingPanel`.
4. Кнопка **Pass** удалена; её функции теперь покрывает `BtnWrong`.
5. При переходе в `Discussion` панель `VotingBorder` становится видимой, позволяя сразу нажать `BtnEliminate`.
