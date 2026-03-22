# CURRENT_UI_MAP_ORIGINAL_RU.md

## Карта UI‑элементов панели оператора

| [x:Name](file:///I:/WEAKEST%20LINK%20SOPFTWARE%20AI%20TESTERING%20FINALE%20REFACTORED/Views/OperatorPanel.xaml.cs#4559-4568)                     | Тип элемента | Краткое назначение / расположение |
|------------------------------|--------------|-----------------------------------|
| BtnTitleQR               | Button     | Кнопка‑иконка в правом‑верхнем углу‑заголовка, открывает QR‑код для подключения iPad‑remote |
| BtnTakeSelfie            | Button     | Делает скриншот текущего экрана (Ctrl + Q) |
| BtnTitleSettings         | Button     | Открывает окно настроек |
| TglExtendedMode          | ToggleButton| Переключает «расширенный режим» UI |
| BtnTitleMinimize         | Button     | Свернуть окно |
| BtnTitleMaximize         | Button     | Развернуть окно |
| BtnTitleClose            | Button     | Закрыть приложение |
| TxtTitleBarMode          | TextBlock  | Текст «Оператор» в заголовке |
| TitleSessionPill         | Border     | Индикация статуса сессии (активна/неактивна) |
| TitleModeBadge           | Border     | Индикация режима (репетиция / эфир) |
| TxtTitleMode             | TextBlock  | Текст режима (например, «Репетиция») |
| TxtTitleGameState        | TextBlock  | Текущее состояние игры (Ожидание, Игра, Финальная дуэль) |
| BtnLangRU / BtnLangEN    | Button     | Скрытые кнопки переключения языка (RU/EN) |
| TxtNavLabel              | TextBlock  | Текст «НАВИГАЦИЯ» (скрытый, используется в код‑бихайнд) |
| TxtStatsLabel            | TextBlock  | Текст «СТАТИСТИКА» (скрытый) |
| NavTxtSetup / NavTxtPlay / NavTxtStats / NavTxtEditor | TextBlock | Тексты для навигационных кнопок (Лобби, Игра, Аналитика, Редактор) |
| NavBtnSetup              | Button     | Навигация к экрану «Лобби» |
| NavBtnPlay               | Button     | Навигация к экрану «Игра» |
| NavBtnStats              | Button     | Навигация к экрану «Аналитика» |
| NavBtnEditor             | Button     | Навигация к экрану «Редактор» |
| BtnScreenPremium         | Button     | Открывает старый экран ведущего (OLD) |
| BtnScreenModPremium      | Button     | Открывает новый экран ведущего (NEW) |
| BtnScreenBroadcast       | Button     | Открывает экран трансляции |
| BtnScreenAudience        | Button     | Открывает экран зрителей |
| BtnAddSidePanel          | Button     | Добавить дополнительный «Монитор 2» (вкладка) |
| PopupAddSidePanel        | Popup      | Выпадающее меню для выбора типа дополнительного монитора |
| BtnShowParticipants      | Button     | Показать список участников |
| BtnToggleQuestionEditor  | Button     | Открыть/закрыть редактор вопросов |
| BtnToggleAnalytics       | Button     | Открыть/закрыть панель аналитики |
| BtnSelfTest              | Button     | Запустить самотест (тестовый режим) |
| BtnDebugTestFinal        | Button     | Тестировать финальную дуэль |
| BtnDebugTestRound7       | Button     | Тестировать раунд 7 |
| BtnTestTeam1             | Button     | Загрузить тестовую команду |
| BtnExportCSV2            | Button     | Экспортировать данные в CSV |
| BtnExportHTML2           | Button     | Экспортировать данные в HTML |
| TxtCurrentBank           | TextBlock  | Текущий банк (отображается в заголовке) |
| TxtTotalBank             | TextBlock  | Общий банк (отображается в заголовке) |
| GameStateBadge           | Border     | Индикатор текущего состояния игры (цветовой кружок + текст) |
| TxtGameStateBadge        | TextBlock  | Текстовое описание состояния (Ожидание, Игра, Финальная дуэль) |
| TxtPreviousBanked        | TextBlock  | Скрытый элемент, хранит предыдущее значение банка |
| RoundIcon1 … RoundIcon7  | Border (с TextBlock) | Иконки‑круги, отображающие номер текущего раунда |
| PlayerListItems          | ItemsControl| Список игроков (динамически заполняется) |
| ServiceSidePanel         | Border     | Левая боковая панель с инструментами (по умолчанию скрыта) |

> **Примечание** – Эта таблица содержит все элементы, найденные в текущих отрывках XAML‑файла. При необходимости её можно дополнить, просмотрев оставшиеся строки файла.
