# 🔧 TROUBLESHOOTING & MAINTENANCE GUIDE
## Weakest Link - Antigravity Broadcast Suite

> [!IMPORTANT]
> **Версия:** GODDOCKS Troubleshooting Edition  
> **Дата:** 18 марта 2026  
> **Статус:** Production Ready

---

## 📋 СОДЕРЖАНИЕ

1. [Критические проблемы и решения](#1-критические-проблемы-и-решения)
2. [Диагностические команды](#2-диагностические-команды)
3. [Сетевые проблемы](#3-сетевые-проблемы)
4. [Аудио проблемы](#4-аудио-проблемы)
5. [UI/UX проблемы](#5-uiux-проблемы)
6. [Проблемы производительности](#6-проблемы-производительности)
7. [Проблемы сборки и развертывания](#7-проблемы-сборки-и-развертывания)
8. [Регулярное обслуживание](#8-регулярное-обслуживание)
9. [Экстренные процедуры](#9-экстренные-процедуры)
10. [Контактная информация и eskalation](#10-контактная-информация-и-eskalation)

---

## 1. КРИТИЧЕСКИЕ ПРОБЛЕМЫ И РЕШЕНИЯ

### 1.1 Проблема: Кнопка START исчезает

**Симптомы:**
- Кнопка START не видна на OperatorPanel
- Панель управления растягивается вертикально
- ScrollViewer появляется без необходимости

**Причина:**
Infinite Height + ScrollViewer конфликт в XAML layout

**Решение:**
```xml
<!-- В OperatorPanel.xaml найти Grid с кнопками -->
<Grid RowDefinition="Auto" Height="120">  <!-- Фиксированная высота -->
    <Button Name="BtnStart" Content="START O'CLOCK" 
            VerticalAlignment="Center" 
            Height="60" />
</Grid>
```

**Проверка:**
1. Открыть `Views/OperatorPanel.xaml`
2. Найти строку 2500-2600 (область кнопок)
3. Убедиться что `RowDefinition` имеет `Height="120"`
4. Проверить что кнопка имеет `VerticalAlignment="Center"`

---

### 1.2 Проблема: Зелёный артефакт в денежной цепочке

**Симптомы:**
- В BroadcastScreen появляется зелёное пятно
- Цепочка денег мерцает при анимации
- Анимация не останавливается

**Причина:**
Persistent animation leak с `RepeatBehavior=Forever`

**Решение:**
```xml
<!-- Найти анимацию цепочки в BroadcastScreen.xaml -->
<DoubleAnimation RepeatBehavior="1x"  <!-- Было Forever -->
                 Duration="0:0:0.3" />
```

**Проверка:**
1. Открыть `Views/BroadcastScreen.xaml`
2. Найти все `DoubleAnimation` для MoneyTree
3. Заменить `RepeatBehavior="Forever"` на `RepeatBehavior="1x"`
4. Пересобрать проект

---

### 1.3 Проблема: Ответ не отображается в Host Screen

**Симптомы:**
- Вопрос отображается нормально
- Ответ не появляется или пустой
- В OperatorPanel ответ виден

**Причина:**
Пробел в JSON ключе `" Answer"` вместо `"Answer"`

**Решение:**
```json
// Исправить в questions.json
{
    "Question": "В каком году была основана Москва?",
    "Answer": "1147",  // НЕ " Answer"
    "AcceptableAnswers": "1147, двенадцатый век"
}
```

**Проверка:**
1. Открыть `questions.json` в текстовом редакторе
2. Найти все вхождения `" Answer"` (с пробелом)
3. Заменить на `"Answer"` (без пробела)
4. Перезапустить приложение

---

### 1.4 Проблема: Broadcast Screen крешится при запуске

**Симптомы:**
- Приложение падает при открытии BroadcastScreen
- Exception: "Cannot locate resource"
- Stack trace указывает на загрузку изображений

**Причина:**
Relative URI не находит ассеты в broadcast

**Решение:**
```csharp
// Заменить в BroadcastScreen.xaml.cs
var img = new BitmapImage(
    new Uri("pack://siteoforigin:,,,/Assets/Images/GOOD.png",
            UriKind.Absolute));
```

**Проверка:**
1. Открыть `Views/BroadcastScreen.xaml.cs`
2. Найти все загрузки изображений
3. Убедиться что используется `pack://siteoforigin:,,,/`
4. Проверить что файлы существуют в `Assets/Images/`

---

### 1.5 Проблема: MSB3026 build lock

**Симптомы:**
- `dotnet build` выдаёт ошибку MSB3026
- Файл заблокирован другим процессом
- Сборка не может перезаписать .exe

**Причина:**
Zombie процесс WeakestLink.exe всё ещё работает

**Решение:**
```powershell
# Найти и убить процесс
tasklist | findstr WeakestLink
taskkill /F /IM WeakestLink.exe

# Или через PowerShell
Get-Process | Where-Object {$_.ProcessName -eq "WeakestLink"} | Stop-Process -Force

# Очистить и пересобрать
dotnet clean
dotnet build -c Release
```

---

### 1.6 Проблема: iPad просит логин и пароль

**Симптомы:**
- iPad показывает диалог аутентификации
- Браузер запрашивает учётные данные
- QR код не работает

**Причина:**
Missing Anonymous Authentication в HTTP сервере

**Решение:**
```csharp
// В WebRemoteController.cs
_httpListener = new HttpListener();
_httpListener.Prefixes.Add($"http://+:{port}/");
_httpListener.AuthenticationSchemes = AuthenticationSchemes.Anonymous; // Добавить эту строку
```

---

### 1.7 Проблема: AI Bot всегда пасует

**Симптомы:**
- Bot всегда отвечает "pass"
- В логах "HTTP 429 - Quota Exceeded"
- Gemini API не работает

**Причина:**
Rate limit exceeded на Gemini API

**Решение:**
```csharp
// В GeminiBotClient.cs увеличить задержку
private async Task<BotDecision> GetDecisionAsync(QuestionData question) {
    await Task.Delay(6000); // Было 1000, увеличить до 6000ms
    
    // Добавить обработку 429
    if ((int)response.StatusCode == 429) {
        return new BotDecision {
            Action = "pass",
            Text = "HTTP 429 - Rate Limited"
        };
    }
}
```

---

### 1.8 Проблема: ComboBox белый flash при наведении

**Симптомы:**
- ComboBox мигает белым при hover
- System Aero конфликтует с кастомным стилем
- UI выглядит непрофессионально

**Причина:**
System Aero переопределяет кастомный ControlTemplate

**Решение:**
```xml
<Style TargetType="ComboBox">
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="ComboBox">
                <!-- Полностью кастомный шаблон -->
                <Grid>
                    <ToggleButton x:Name="DropdownButton" .../>
                    <ContentPresenter x:Name="ContentSite" .../>
                    <Popup x:Name="PART_Popup" .../>
                </Grid>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

---

## 2. ДИАГНОСТИЧЕСКИЕ КОМАНДЫ

### 2.1 Системная диагностика

```powershell
# Проверка портов
netstat -ano | findstr ":8080"
netstat -ano | findstr ":8081" 
netstat -ano | findstr ":8888"

# Проверка процессов
tasklist | findstr WeakestLink
Get-Process | Where-Object {$_.ProcessName -like "*Weakest*"}

# Проверка сети
ipconfig | findstr "IPv4"
ping -n 4 127.0.0.1
telnet 127.0.0.1 8080

# Проверка дискового пространства
dir /s "I:\WEAKEST LINK SOPFTWARE AI TESTERING FINALE\*.*" | findstr "bytes"
```

### 2.2 HTTP API тестирование

```powershell
# Тест основного порта
curl -I http://127.0.0.1:8080/
curl http://127.0.0.1:8080/api/status

# Тест fallback порта
curl -I http://127.0.0.1:8081/

# Тест команд
curl "http://127.0.0.1:8080/api/command?action=STATUS"
curl "http://127.0.0.1:8080/api/command?action=BANK"
```

### 2.3 .NET диагностика

```powershell
# Проверка зависимостей
dotnet list package --outdated
dotnet list package --vulnerable

# Анализ производительности
dotnet-trace collect --process-id [PID] --output trace.nettrace
dotnet-counters monitor --process-id [PID]

# Проверка сборки
dotnet build --verbosity normal
dotnet build --verbosity diagnostic  # Детальный лог
```

### 2.4 Аудио диагностика

```powershell
# Проверка аудио устройств
powershell "Get-WmiObject Win32_SoundDevice"

# Тест NAudio
# (Запустить в Visual Studio Immediate Window)
# new NAudio.Wave.WaveOutEvent()
```

---

## 3. СЕТЕВЫЕ ПРОБЛЕМЫ

### 3.1 Порт уже используется

**Симптомы:**
```
System.Net.HttpListenerException: Access is denied
at System.Net.HttpListener.AddPrefix(String uriPrefix)
```

**Решение:**
```powershell
# Найти процесс использующий порт
netstat -ano | findstr ":8080"

# Убить процесс
taskkill /PID [PID] /F

# Или сменить порт в WebRemoteController.cs
private const int FALLBACK_PORT = 8081; // Изменить на 8082
```

### 3.2 iPad не может подключиться

**Диагностика:**
```powershell
# Проверить firewall
netsh advfirewall firewall show rule name="WeakestLink HTTP"

# Добавить правило если отсутствует
netsh advfirewall firewall add rule name="WeakestLink HTTP" dir=in action=allow protocol=TCP localport=8080

# Проверить IP адрес
ipconfig | findstr "IPv4"

# Тест с iPad
# Открыть Safari: http://[IP-адрес]:8080
```

### 3.3 TCP соединение отказывается

**Симптомы:**
```
System.Net.Sockets.SocketException: No connection could be made because the target machine actively refused it
```

**Решение:**
```csharp
// Проверить что GameServer запущен
if (_gameServer == null) {
    _gameServer = new GameServer();
    _gameServer.Start();
}

// Проверить правильность адреса
var client = new TcpClient();
client.Connect("127.0.0.1", 8888); // Не localhost
```

---

## 4. АУДИО ПРОБЛЕМЫ

### 4.1 Устройство не найдено

**Симптомы:**
```
NAudio.MmException: NoDefaultDeviceException at NAudio.Wave.WaveOutEvent..ctor()
```

**Решение:**
```csharp
// Проверить доступные устройства
for (int i = 0; i < WaveOut.DeviceCount; i++) {
    var capabilities = WaveOut.GetCapabilities(i);
    Console.WriteLine($"Device {i}: {capabilities.ProductName}");
}

// Использовать конкретное устройство
_waveOut = new WaveOutEvent() { DeviceNumber = 0 };
```

### 4.2 Аудио заикается

**Симптомы:**
- Музыка прерывается при кнопках
- Звуковые эффекты накладываются
- Воспроизведение не плавное

**Решение:**
```csharp
// Использовать Continuous Bed Pattern
public void PlaySoundOverBed(string filename) {
    var sound = new AudioFileReader(filename);
    var overlay = new WaveOutEvent();
    overlay.Init(sound);
    overlay.Play();
    
    // Не останавливать основную музыку
}
```

### 4.3 Файл не найден

**Симптомы:**
```
System.IO.FileNotFoundException: Could not find file 'Assets\Sounds\theme.mp3'
```

**Решение:**
```csharp
// Проверить путь к файлу
var soundPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sounds", filename);

if (!File.Exists(soundPath)) {
    throw new FileNotFoundException($"Sound file not found: {soundPath}");
}
```

---

## 5. UI/UX ПРОБЛЕМЫ

### 5.1 Окно не масштабируется

**Симптомы:**
- UI выглядит маленьким на 4K мониторе
- Текст не читается
- Элементы перекрываются

**Решение:**
```xml
<!-- Убедиться что используется Viewbox -->
<Viewbox Stretch="Uniform" StretchDirection="Both">
    <Grid Width="1920" Height="1080">
        <!-- UI контент -->
    </Grid>
</Viewbox>
```

### 5.2 Шрифты не загружаются

**Симптомы:**
- Текст отображается системным шрифтом
- Кастомные шрифты не работают

**Решение:**
```xml
<!-- Проверить что шрифты настроены как Content -->
<FontFamily x:Key="CustomFont">/Assets/Fonts/#CustomFontName</FontFamily>

<TextBlock FontFamily="{StaticResource CustomFont}" 
           Text="Test" />
```

### 5.3 Анимации не работают

**Симптомы:**
- Элементы не анимируются
- Переходы резкие

**Решение:**
```csharp
// Убедиться что анимация запускается
var animation = new DoubleAnimation {
    From = 0,
    To = 100,
    Duration = TimeSpan.FromMilliseconds(300)
};

myElement.BeginAnimation(WidthProperty, animation);
```

---

## 6. ПРОБЛЕМЫ ПРОИЗВОДИТЕЛЬНОСТИ

### 6.1 Высокое потребление памяти

**Симптомы:**
- Приложение использует > 1GB памяти
- Память растёт со временем
- GC работает постоянно

**Решение:**
```csharp
// Проверить утечки памяти
private void CheckMemoryUsage() {
    var memory = GC.GetTotalMemory(false);
    Console.WriteLine($"Memory usage: {memory / 1024 / 1024} MB");
    
    // Force GC для теста
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
}

// Исправлять утечки disposing
public void Dispose() {
    _audioManager?.Dispose();
    _gameServer?.Stop();
    _waveOut?.Dispose();
}
```

### 6.2 UI лагает

**Симптомы:**
- Интерфейс реагирует с задержкой
- Кнопки не нажимаются сразу
- Анимации тормозят

**Решение:**
```csharp
// Использовать async/await правильно
private async void BtnCorrect_Click(object sender, RoutedEventArgs e) {
    // Быстрое обновление UI
    _engine.ProcessAnswer(true);
    RefreshUI();
    
    // Тяжёлые операции в фоне
    await Task.Run(() => {
        // Обработка статистики, сохранение и т.д.
    });
}
```

---

## 7. ПРОБЛЕМЫ СБОРКИ И РАЗВЕРТЫВАНИЯ

### 7.1 Ошибки NuGet

**Симптомы:**
```
error NU1101: Unable to find package NAudio.2.2.1
error NU1301: Failed to retrieve information about remote package
```

**Решение:**
```powershell
# Очистить кэш NuGet
dotnet nuget locals all --clear

# Восстановить пакеты
dotnet restore

# Проверить источники
dotnet nuget list source
```

### 7.2 Отсутствуют ассеты в сборке

**Симптомы:**
- Изображения не загружаются после сборки
- Звуки не воспроизводятся
- JSON файлы не найдены

**Решение:**
```xml
<!-- В .csproj файле -->
<ItemGroup>
  <None Update="Assets\Images\*">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="Assets\Sounds\*">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="*.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

---

## 8. РЕГУЛЯРНОЕ ОБСЛУЖИВАНИЕ

### 8.1 Ежедневное обслуживание

```powershell
# Очистка логов (старше 7 дней)
Get-ChildItem "logs\*.txt" | Where-Object {$_.LastWriteTime -lt (Get-Date).AddDays(-7)} | Remove-Item

# Проверка свободного места
dir /s | findstr "bytes free"

# Бэкап важных файлов
copy "questions.json" "backup\questions_$(Get-Date -Format yyyyMMdd).json"
copy "final_questions.json" "backup\final_questions_$(Get-Date -Format yyyyMMdd).json"
```

### 8.2 Еженедельное обслуживание

```powershell
# Полная очистка сборки
dotnet clean
Remove-Item -Recurse -Force "obj\"
Remove-Item -Recurse -Force "bin\"

# Обновление зависимостей
dotnet list package --outdated
dotnet add package [PackageName]

# Проверка производительности
dotnet-trace collect --process-id [PID] --output weekly_trace.nettrace
```

### 8.3 Ежемесячное обслуживание

```powershell
# Архивирование логов
Compress-Archive -Path "logs\*.txt" -DestinationPath "archive\logs_$(Get-Date -Format yyyyMM).zip"

# Обновление документации
# Обновить GODDOCKS/*.md файлы

# Тестирование резервного восстановления
# Восстановить из бэкапа и проверить работоспособность
```

---

## 9. ЭКСТРЕННЫЕ ПРОЦЕДУРЫ

### 9.1 Полный сброс системы

**Когда использовать:**
- Система в неконсистентном состоянии
- Критическая ошибка в прямом эфире
- Неопределённое поведение

**Процедура:**
```csharp
// 1. Остановить всё
_audioManager.StopAll();
_roundTimer.Stop();
_gameServer?.Stop();

// 2. Сбросить движок
_engine.TransitionTo(GameState.Idle);
_engine.ResetAll();

// 3. Очистить UI
ClearAllScreens();
ResetUI();

// 4. Перезапустить компоненты
RestartComponents();

// 5. Логировать экстренный сброс
LogEmergencyReset();
```

### 9.2 Восстановление из бэкапа

```powershell
# 1. Остановить приложение
taskkill /F /IM WeakestLink.exe

# 2. Восстановить вопросы
copy "backup\questions_20260310.json" "questions.json"
copy "backup\final_questions_20260310.json" "final_questions.json"

# 3. Проверить целостность
# Открыть в JSON валидаторе

# 4. Перезапустить приложение
cd SuperDist
WeakestLink.exe
```

### 9.3 Пересоздание конфигурации

```powershell
# 1. Бэкап текущей конфигурации
copy "WeakestLink.exe.config" "backup\config_$(Get-Date -Format yyyyMMdd_HHmmss).config"

# 2. Создать новую конфигурацию по умолчанию
dotnet new console -n TempConfig
copy "TempConfig\appsettings.json" "WeakestLink.exe.config"

# 3. Настроить заново
# Отредактировать конфигурацию вручную
```

---

## 10. КОНТАКТНАЯ ИНФОРМАЦИЯ И ESKALATION

### 10.1 Уровни поддержки

| Уровень | Описание | Контакт |
|---|---|---|
| **L1** | Базовые проблемы, документация | GODDOCKS/*.md |
| **L2** | Сложные технические проблемы | Senior Developer |
| **L3** | Архитектурные проблемы, баги в коде | Lead Architect |

### 10.2 Информация для eskalation

**При обращении предоставить:**
1. **Версия приложения:** Из About окна
2. **ОС:** Windows версия и билд
3. **Ошибка:** Полный текст exception
4. **Шаги воспроизведения:** Детальная последовательность
5. **Логи:** Последние записи из `logs/`
6. **Конфигурация:** `WeakestLink.exe.config`

### 10.3 Шаблон отчёта о проблеме

```
SUBJECT: [PROBLEM] Краткое описание проблемы

ENVIRONMENT:
- OS: Windows 11 Pro 22H2
- App Version: 1.0.0.0
- Memory: 16GB
- Network: Ethernet

PROBLEM DESCRIPTION:
[Детальное описание проблемы]

STEPS TO REPRODUCE:
1. Запустить приложение
2. Открыть Host Screen
3. Нажать START
4. [Результат]

EXPECTED BEHAVIOR:
[Что должно произойти]

ACTUAL BEHAVIOR:
[Что произошло на самом деле]

ERROR MESSAGE:
[Полный текст ошибки]

LOGS:
[Последние 50 строк из логов]

ATTACHMENTS:
- Скриншот проблемы
- Лог файлы
- Конфигурация
```

---

## 📊 КОНТРОЛЬНЫЙ СПИСОК ДЛЯ ДИАГНОСТИКИ

### ✅ Быстрая проверка (5 минут)

- [ ] Приложение запускается без ошибок
- [ ] Все порты (8080, 8081, 8888) свободны
- [ ] Аудио устройства доступны
- [ ] Файлы вопросов существуют и валидны
- [ ] iPad может подключиться к Web Remote

### ✅ Полная проверка (30 минут)

- [ ] Все экраны открываются без ошибок
- [ ] TCP синхронизация работает
- [ ] Аудио воспроизводится без заиканий
- [ ] Анимации плавные
- [ ] Статистика корректно рассчитывается
- [ ] AI Bot отвечает (не всегда пасует)
- [ ] OBS захватывает Broadcast оверлей
- [ ] Горячие клавиши работают
- [ ] Emergency buttons функциональны
- [ ] Логи не содержат критических ошибок

---

## 🎯 КЛЮЧЕВЫЕ ВЫВОДЫ

1. **Большинство проблем** связаны с конфигурацией сети и ресурсов
2. **Регулярное обслуживание** предотвращает критические сбои
3. **Логирование** необходимо для быстрой диагностики
4. **Резервные копии** вопросов обязательны
5. **Тестирование перед эфиром** критически важно

---

**Помните:** Система спроектирована для работы в условиях прямого эфира. Профилактика и регулярное обслуживание ключи к стабильной работе.

---

*Troubleshooting Guide GODDOCKS Edition, 18 марта 2026*
