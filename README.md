<p align="center">
  <img src="Assets/ColdBlocker.png" width="110" alt="ColdBlocker logo">
</p>

<h1 align="center">ColdBlocker</h1>

<p align="center">
  A local-first distraction blocker and focus manager for Windows.
</p>

---

## What it is

ColdBlocker helps you stay off distracting sites and apps, plan your study time, and see how much you actually focus.

I built it because I wanted a blocker whose code, storage and behaviour I could read and change myself. Everything stays on your machine. No account, no cloud, no analytics.

It's made of four parts: a WPF desktop app, a Chrome extension, a native messaging bridge, and a local SQLite database.

## Features

**Blocking**
- Custom website blocklists
- App blocking by minimizing the foreground window
- Chrome Manifest V3 extension, including protection for already-open YouTube tabs
- A custom "restricted" page
- Configurable focus durations

**Two focus modes**
- **Soft Block:** pause, resume or end a session whenever you want.
- **Hard Block:** pause and reset are disabled. To quit early, you either pass a typing challenge you set yourself or wait out a three-hour countdown.

**Planning**
- Study planner and scheduled sessions
- Session objectives
- Pomodoro cycles with short and long breaks
- Daily habits, streaks and focus goals

**Stats**
- Daily and monthly focus time
- Weekly chart and activity heatmap
- Session history
- Current streak and best day

**Desktop touches**
- System tray
- Optional launch at sign-in
- Single instance
- Session restore
- Installer and uninstaller

## Built with

C# and .NET 10, WPF, SQLite, JavaScript for the Chrome extension, Chrome Native Messaging, the Windows API, PowerShell for builds, and Inno Setup 6 for the installer.

## Getting started

You'll need Windows x64, the .NET 10 SDK and Google Chrome. Inno Setup 6 is only needed if you want to build the installer.

**Run the app**

```powershell
dotnet restore ColdBlocker.csproj
dotnet run --project ColdBlocker.csproj
```

Website blocking also needs the extension and the native bridge (below).

**Set up the extension**

1. Open `chrome://extensions/` and turn on Developer mode.
2. Click Load unpacked and choose the `BrowserExtension` folder.
3. Copy the extension ID Chrome shows.
4. Don't move the folder afterwards. The ID can change if you do.

**Build the installer**

```powershell
.\build.ps1 -ExtensionId "YOUR_CHROME_EXTENSION_ID"
```

This publishes both executables, generates the native messaging manifest and compiles the installer. You'll find the output in `Installer/Output/`:

```text
ColdBlocker-Setup.exe
SHA256SUMS.txt
```

Run the installer, choose Chrome integration, then reload the extension.

## Project structure

```text
ColdBlocker/
├── Assets/
├── Bridge/
├── BrowserExtension/
├── Installer/
├── Models/
├── Services/
├── Views/
├── App.xaml
├── MainWindow.xaml
├── ColdBlocker.csproj
└── build.ps1
```

## Privacy

Your data lives in `%LOCALAPPDATA%\ColdBlocker`: sessions, blocklists, tasks, habits, preferences, recovery info and typing challenges.

It isn't encrypted, so anyone with enough Windows permissions can read it. Personal config and database files are kept out of this repo.

## Limitations

- Hard Block is a commitment tool, not a lock. Someone with enough Windows permissions can get around it.
- App blocking only minimizes windows, and some protected or packaged apps aren't supported.
- Website blocking needs the Chrome extension and the native bridge.
- Scheduled sessions only start while the desktop app is running.
- Pomodoro progress isn't restored after a restart.
- The installer is unsigned.

## Roadmap

- More browsers
- Better support for packaged apps
- Recurring study schedules
- Pomodoro restore after restart
- Deeper analytics
- Automated integration tests

## Status

Version 0.9.0 (beta). Still being tested and improved.