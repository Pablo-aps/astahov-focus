# ASTAHOV FOCUS

**Portable focus and break timer for Windows.** Keep a countdown above your other windows, switch to a compact view, and choose how the app alerts you when time is up. It runs offline and stores preferences locally.

[Download for Windows x64](https://github.com/Pablo-aps/astahov-focus/releases/latest/download/AstahovFocus.exe) · [Release notes](https://github.com/Pablo-aps/astahov-focus/releases/latest) · [Русский](#русский)

![ASTAHOV FOCUS running on Windows with a 25-minute countdown and four quick duration buttons](docs/screenshot.png)

## English

### Quick start

1. Download [AstahovFocus.exe](https://github.com/Pablo-aps/astahov-focus/releases/latest/download/AstahovFocus.exe) to a folder where you want to keep it. The portable Windows x64 build includes the .NET runtime.
2. Run the file. Choose a preset or enter a duration from 1 to 180 minutes, then select **Начать фокус** (Start focus).
3. Use the pin button to keep the timer above other windows. Select **Компактный режим** (Compact mode) to save screen space.

### How it works

| Feature | Behavior |
| --- | --- |
| Focus sessions | Four editable duration presets, a custom countdown, pause, resume, and reset. |
| Break timer | A separate duration, started manually from the main window or after a focus session. |
| End-of-session alerts | The sound and completion window can be toggled independently. |
| Windows startup | Enable **Запускать при входе в Windows** in settings to open the app when you sign in. |

The app interface is in Russian. Preferences are stored on your PC. Accounts and an internet connection are unnecessary for using the timer.

### Build from source

Use Windows and the .NET 8 SDK. Run these commands from the repository root.

```powershell
dotnet run --project PolarFocus.Checks -c Release
dotnet run --project PolarFocus -c Release
dotnet publish PolarFocus -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o dist
```

The ready-to-run file is `dist/AstahovFocus.exe`. The app uses C# and WPF. Countdown logic, preferences, and the Windows startup registration are separate from the window code.

To report a bug, include the app version, your Windows version, and the steps to reproduce it. [Open an issue](https://github.com/Pablo-aps/astahov-focus/issues/new).

## Русский

**ASTAHOV FOCUS** — портативный таймер фокуса и перерывов для Windows. Выберите длительность, закрепите отсчёт поверх рабочих окон и решите, как таймер сообщит о завершении.

### Как запустить

1. Скачайте [AstahovFocus.exe для Windows x64](https://github.com/Pablo-aps/astahov-focus/releases/latest/download/AstahovFocus.exe) в удобную папку. Среда .NET уже включена в файл.
2. Откройте приложение, выберите быстрый вариант или введите от 1 до 180 минут и нажмите **Начать фокус**.
3. Нажмите на булавку, чтобы закрепить окно поверх остальных. В **Компактном режиме** видны время, прогресс и кнопки управления.

### Что умеет таймер

| Возможность | Как работает |
| --- | --- |
| Сессии фокуса | Четыре настраиваемые длительности, своё время, пауза, продолжение и сброс. |
| Перерывы | Отдельная длительность. Запуск вручную с главного экрана или после завершения фокуса. |
| Уведомления | Звук и окно завершения включаются независимо. |
| Автозапуск | В настройках можно включить запуск при входе в Windows. Если перенесёте файл, выключите и снова включите автозапуск из новой папки. |

Таймер работает офлайн. Настройки остаются на вашем компьютере, аккаунт для запуска не требуется.

Для сборки на Windows нужен .NET 8 SDK. [Команды сборки и проверок](#build-from-source) приведены выше.

### Планы

- Собрать обратную связь о первом запуске, закреплении окна и настройках уведомлений.
- Добавить необязательную локальную историю сессий и итоги за день и неделю.
- Улучшить восстановление таймера и размещение компактного окна на нескольких мониторах.

При сообщении об ошибке укажите версию приложения, версию Windows и шаги, на которых она возникает. [Сообщить об ошибке](https://github.com/Pablo-aps/astahov-focus/issues/new).
