# Handoff: Monitor 2 Mirrors

## Контекст

Этот документ нужен для передачи в новый чат после неудачной серии правок по `Monitor 2`.

Проект:
- `I:\NEWEAKLINKEROID`

Главная проблема:
- я перепутал `реальные аппаратные выходы` и их `зеркала в окне Monitor 2`;
- из-за этого начал ломать правильную архитектуру.

## Что пользователь хотел на самом деле

Есть 3 реальных отдельных экранных вывода:
- `Трансляция` (`TV overlay / broadcast screen`)
- `Студийная статистика`
- `Ведущий`

Они запускаются кнопками в блоке `Запуск экранов` на операторском пульте.

Но одновременно эти же экраны должны **зеркалиться внутри окна `Монитор 2`** на вкладках:
- `Трансляция`
- `Студийная статистика`
- `Ведущий`

Смысл:
- оператор смотрит в `Monitor 2` и видит, что реально происходит на аппаратных экранах;
- оператор не должен бегать по площадке, чтобы проверять физические экраны.

## Ключевое правило архитектуры

Правильная модель:

1. Кнопки:
- `Трансляция`
- `Студийная статистика`
- `Ведущий`

должны запускать **реальные отдельные экраны**.

2. Окно `Monitor 2`:
- не заменяет эти реальные экраны;
- не является их единственным местом отображения;
- только показывает их зеркала на вкладках.

3. Кнопка `+ Экраны`:
- открывает `Monitor 2` / дополнительные preview-окна;
- не должна ломать отдельные аппаратные выходы.

## Что сейчас сломано / в каком состоянии код

Сейчас в коде кнопки:
- `BtnOpenBroadcast_Click`
- `BtnOpenAudience_Click`
- `BtnLaunchHostScreen_Click`

были временно перепривязаны к `ShowMonitor2Tab(...)`, то есть переключают вкладки `Monitor 2`, а не поднимают отдельные окна.

Это неправильно.

Файлы с этой ошибкой:
- [OperatorPanel.Broadcast.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Broadcast.cs)
- [OperatorPanel.Audience.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Audience.cs)
- [OperatorPanel.Shell.UI.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Shell.UI.cs)
- [OperatorPanel.Session.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Session.cs)

Дополнительно:
- во вкладке `Host` в `Monitor 2` сейчас стоит **упрощённый старый layout**, а не полноценный экран ведущего.

Это находится в:
- [SidePanel.xaml](I:\NEWEAKLINKEROID\Views\SidePanel.xaml)
- блок `HostView`

## Что должно быть после исправления

### 1. Реальные экраны

Нужно вернуть прежнюю модель:

- `BtnOpenBroadcast_Click` открывает/закрывает отдельное окно `BroadcastWindow`
- `BtnOpenAudience_Click` открывает/закрывает отдельное окно `AudienceScreen`
- `BtnLaunchHostScreen_Click` открывает/активирует отдельное окно `HostScreenPremium`

То есть фактически вернуть поведение отдельных экранов.

### 2. Mirror в Monitor 2

В `SidePanel` нужно оставить вкладки:
- `Broadcast`
- `StudioStats`
- `Host`

Но их содержимое должно быть зеркалом реальных экранов.

### 3. Самое важное требование пользователя

Во вкладке `Host` внутри `Monitor 2` надо:
- убрать текущий упрощённый карточный `HostView`;
- вставить туда экран ведущего, который уже был сделан раньше;
- ориентир по виду: полноценный layout из `HostScreenPremium`.

То есть большая область внутри `Monitor 2` должна показывать не заменитель, а нормальный экран ведущего.

## Откуда брать правильный экран ведущего

Источник:
- [HostScreenPremium.xaml](I:\NEWEAKLINKEROID\Views\HostScreenPremium.xaml)
- [HostScreenPremium.xaml.cs](I:\NEWEAKLINKEROID\Views\HostScreenPremium.xaml.cs)

Нужно не удалять отдельное окно ведущего, а переиспользовать его визуальную структуру / стиль для вкладки `Host` в `Monitor 2`.

## Что НЕ надо делать

Не надо:
- убирать отдельные экраны;
- заменять отдельные экраны вкладками `Monitor 2`;
- делать `Monitor 2` единственным местом показа `Ведущего`, `Студийной статистики` или `Трансляции`;
- открывать эти 3 режима как полноэкранные замены `Monitor 2`.

## Практический план для нового чата

1. Открыть и проверить:
- [OperatorPanel.Broadcast.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Broadcast.cs)
- [OperatorPanel.Audience.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Audience.cs)
- [OperatorPanel.Shell.UI.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Shell.UI.cs)
- [OperatorPanel.Session.cs](I:\NEWEAKLINKEROID\Views\OperatorPanel.Session.cs)
- [SidePanel.xaml](I:\NEWEAKLINKEROID\Views\SidePanel.xaml)
- [SidePanel.xaml.cs](I:\NEWEAKLINKEROID\Views\SidePanel.xaml.cs)
- [HostScreenPremium.xaml](I:\NEWEAKLINKEROID\Views\HostScreenPremium.xaml)
- [HostScreenPremium.xaml.cs](I:\NEWEAKLINKEROID\Views\HostScreenPremium.xaml.cs)

2. Вернуть отдельные реальные экраны для 3 кнопок.

3. Оставить вкладки `Broadcast / StudioStats / Host` в `Monitor 2`.

4. Перестроить `HostView` в `SidePanel.xaml`:
- вместо текущего упрощённого блока встроить полноценный mirror-вид экрана ведущего.

5. Проверить, что:
- отдельный `HostScreenPremium` всё ещё открывается отдельно;
- вкладка `Host` в `Monitor 2` показывает его зеркало;
- аналогично не поломаны `Broadcast` и `StudioStats`.

6. Прогнать сборку:

```powershell
dotnet build "I:\NEWEAKLINKEROID\WeakestLink.csproj" -c Release --no-restore -v:minimal
```

## Важная формулировка для нового чата

Если кратко, задача звучит так:

> Кнопки `Трансляция`, `Студийная статистика`, `Ведущий` должны запускать реальные отдельные экраны.  
> В окне `Monitor 2` эти экраны должны зеркалиться на одноимённых вкладках.  
> Во вкладке `Ведущий` нужно заменить текущий упрощённый блок на полноценный встроенный mirror экрана из `HostScreenPremium`.

