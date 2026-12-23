# Cat Pet Desktop

![Cat Pet Desktop](docs/banner.png)

A lazy black cat that lives on your Windows 10/11 desktop — built as a native C# application with zero Electron overhead (~220 KB, ~25–35 MB RAM). It walks around, naps, plays with a ball, perches on active windows, reminds you to hydrate and rest, and doubles as a fast local desktop assistant for launching apps, managing schedules, and setting timers.

Supports **English** (default) and **Indonesian**, plus customizable **neural voices** for any language via `edge-tts` with automatic offline Windows SAPI fallback.

---

## Quick Start

Download [`dist/CatPet.exe`](dist/CatPet.exe) and double-click to run. No installation required.

- **Chat / Command:** click the cat, or press `Ctrl+Alt+M`
- **Pet:** move your cursor back and forth over its head
- **Pick up / toss:** hold left-click and drag
- **Menu & Settings:** right-click the cat or its system tray icon (play, configure reminders, size Mini–Large, *Start with Windows*)
- **Ball:** grab and toss it around

![Cat poses](docs/poses.png)

---

## Assistant & Desktop Widget

![Chat and widget](docs/asisten.png)

Type naturally in **English or Indonesian**. Everyday commands run 100% locally without AI (web searches open in your default browser):

| Example command | Result |
| --- | --- |
| `open chrome and spotify` | Launches Start menu apps or popular websites |
| `what's my schedule today` | Lists today's events (`tomorrow`, `friday`, `this week`) |
| `ingetin rapat besok jam 10` | Schedules a reminder (10 min before + on time) |
| `timer 25 minutes` | Starts a countdown timer |
| `search pasta recipe on youtube` | Searches directly in your browser |
| `volume down`, `pause`, `lock` | Quick PC media & lock controls |

- **Desktop Schedule Widget:** displays this week's agenda beneath other windows. Drag from the top bar, or toggle via menu > *Settings*.
- **Optional AI (Google Gemini):** click the sparkle icon in chat and paste an API key from [Google AI Studio](https://aistudio.google.com/apikey) for free-form conversation and complex requests (defaults to `gemini-3.8-flash`, switchable to `gemini-3.5-flash-lite`). AI can only launch apps/URLs, manage schedules, and trigger cat animations — it cannot read files or run shell commands.

---

## Multi-Language & Neural Voice

- **Language (`lang`):** defaults to `en` (English). Switch to Indonesian (`id`) or customize in `%APPDATA%\CatPet\settings.ini`:
  ```ini
  lang=en
  ```
- **Neural Voice (`edge-tts`, optional, requires internet):** if [`edge-tts`](https://github.com/rany2/edge-tts) is installed on `PATH` or in Python `Scripts`, the cat speaks asynchronously using:
  - `en-US-AndrewNeural` (when `lang=en`)
  - `id-ID-ArdiNeural` (when `lang=id`)
  - Or **any** `edge-tts` voice worldwide (e.g. `ja-JP-KeitaNeural`, `es-ES-AlvaroNeural`, `fr-FR-HenriNeural`) via `settings.ini`:
    ```ini
    voiceName=en-US-AndrewNeural
    voiceRate=+0%
    voicePitch=+0Hz
    ```
- **Offline Fallback (Windows SAPI):** when offline or without `edge-tts`, it automatically falls back to Windows built-in SAPI voices (preferring male voices when available).
- **Voice Dictation:** click the microphone icon in chat to trigger Windows voice typing (`Win+H`).

---

## Health Reminders

| Reminder | Default interval |
| --- | --- |
| Drink water | Every 45 min |
| Rest eyes (20s rule) | Every 30 min |
| Stand & stretch | Every 60 min |
| Same app focus | 90 min |
| Bedtime | 23:00–04:00, every 40 min |

The cat walks to your active window (perching on the top edge when space allows, or peeking from the bottom when maximized). Automatically hides during fullscreen apps (games, movies, presentations) and resets rest timers after 5 minutes of AFK.

---

## Performance & Privacy

- **Ultra-lightweight:** single native C# binary (~220 KB), ~25–35 MB RAM, *Below Normal* process priority.
- **Adaptive FPS:** 60 fps in motion, 30 fps while glancing, 8–20 fps idle/sleeping, 0 fps when hidden.
- **Privacy:** without AI or `edge-tts`, zero data leaves your PC. Local data lives in `%APPDATA%\CatPet\` (`jadwal.tsv`, `settings.ini`, and DPAPI-encrypted `ai.key`).

---

## Build from Source

Uses the built-in Windows C# compiler (`csc.exe`, .NET Framework 4.x) — no Visual Studio required:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
