# Сеть и экраны (оригинальный проект)

**Подтверждено по коду:** `Network/WebRemoteController.cs`, `Network/GameServer.cs`, `Network/GameClient.cs`, `Views/OperatorPanel.xaml.cs`, `Views/BroadcastWindow.xaml.cs`, `Views/HostScreen*.xaml.cs`, `Views/AudienceScreen.xaml.cs`, `Views/SidePanel.xaml.cs`, `Core/Services/Win32Screens.cs`.

---

## TCP (`GameServer` / `GameClient`)

| Параметр | Значение |
|----------|----------|
| Порт по умолчанию | **8888** (`GameServer` конструктор) |
| Fallback при занятости | **8889, 8890, 8891, 8892** (цикл в `Start()`) |
| Роль | Рассылка строковых сообщений подключённым клиентам (`Broadcast`) |
| Клиенты | `GameClient("127.0.0.1", 8888)` в окнах Host / Broadcast / Audience (жёстко **8888** в коде клиентов — **не подтверждено**, что клиенты подхватывают другой `BoundPort`, если сервер ушёл на 8889+) |

**Критично для интеграции:** если сервер слушает не 8888, клиенты с захардкоженным 8888 **могут не подключиться** — **подтверждено по чтению `GameClient` в окнах**.

---

## HTTP Web Remote (`WebRemoteController`)

| Параметр | Значение |
|----------|----------|
| Порт | **8080**, при ошибке «already in use» — **8081** (`OperatorPanel.xaml.cs`) |
| Префиксы | `localhost`, `127.0.0.1`, опционально IP машины, попытка `http://+:{port}/` (может требовать админа) |
| Статические ответы | `/`, `/index.html` — HTML пульта; `/host` — host HTML; `/api/state` — JSON; `/api/host-state` — JSON; `/api/command?action=...` — команды; `/test` — текст |

### Команды GET `/api/command`

Обрабатывается `action` (регистр в колбэке приводится к верхнему).  
Ограничение: для действий `BANK`, `CORRECT`, `WRONG`, `PASS` если в состоянии `isActive == false` — ответ **403** и тело `IGNORED_IN_WAIT_STATE` (**подтверждено** в `WebRemoteController.cs`).

**Маппинг в `HandleRemoteCommand` (`OperatorPanel.xaml.cs`):**

| action | Поведение |
|--------|-----------|
| BANK | `BtnBank_Click` если виден `PlayContext` |
| CORRECT | Дуэль или `BtnCorrect_Click` |
| WRONG | Дуэль или `BtnWrong_Click` |
| PASS | **`BtnWrong_Click`** (не отдельный пас) |
| NEXT | `BtnNextQuestion_Click` или `BtnStartDuel_Click` в финале |

Файлы логов Web Remote: `web_remote_requests.txt`, `web_remote_status.txt`, `web_remote_error.txt` (append при ошибках) — **подтверждено** в `WebRemoteController.cs`.

---

## QR

- URL для QR: `http://{localIp}:{preferredPort}` после успешного старта Web Remote.  
- Генерация изображения: `GenerateQrCode` в `OperatorPanel.xaml.cs` → `QrCodeImage`.  
- **Проблема UI:** см. `CURRENT_UI_MAP_ORIGINAL_RU.md` — кнопка показа QR может не открывать `QrPopup` из-за пустого `BtnShowQr_Click`.

---

## Окна вывода

| Окно | Файл | Подключение к TCP |
|------|------|---------------------|
| Host (несколько вариантов) | `HostScreen.xaml`, `HostScreenModern`, `HostScreenPremium`, `HostScreenModernPremium` | `GameClient` 127.0.0.1:8888 |
| Трансляция | `BroadcastWindow.xaml` | `GameClient` 127.0.0.1:8888 |
| Зрители | `AudienceScreen` | `GameClient` 127.0.0.1:8888 |
| Монитор 2 | `SidePanel` | Наследник `Window`, позиционирование через `Win32Screens`, на вторичный монитор при ≥2 экранах |

**Monitor 2 / SidePanel:** при загрузке операторского окна вызывается `TryAutoOpenSidePanelOnLoad` — если мониторов ≥ 2, `OpenNewSidePanel()` и логирование. При одном мониторе — сообщение в лог нажать «М2» или «＋ МОНИТОР 2».

**Чем отличаются (кратко, по назначению файлов):**

- **Host*** — суфлёр/тайминг/цепочка для ведущего (несколько визуальных тем).  
- **Broadcast** — оформление «трансляции» (оверлеи в XAML, в т.ч. логотип).  
- **Audience** — экран зала.  
- **SidePanel** — дополнительный монитор оператора/команды (цепочка, статистика, настройки — см. `SidePanel.xaml.cs`).

**Не подтверждено по коду в этом документе:** полный список TCP-сообщений по типам экранов (нужен поиск `Broadcast`/`GameServer.Broadcast` по решению).

---

## Сравнение с clean-room (выборочно)

**Код (NEWEAKLINKEROID):** `WebRemoteController` по умолчанию порт **9000**; другая структура класса.  
**Риск:** несовпадение портов и контрактов API без явной спецификации.

---

### Практическая ценность для clean-room

- Зафиксировать **порты**: Web 8080/8081, TCP 8888+; **не смешивать** с дефолтом 9000 без миграции.  
- Явно решить семантику **PASS** на пульте.  
- Проверить **соответствие порта** `GameServer.BoundPort` и `GameClient` во всех окнах.  
- **Пробел:** полный каталог строк TCP-трансляции.
