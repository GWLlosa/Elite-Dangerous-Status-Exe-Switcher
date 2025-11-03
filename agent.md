# Agents.md — EliteStatusStateSwitcher Context Guide

## Purpose
This document captures everything necessary to reenter and continue development of the Elite Dangerous **Status Watcher** project in Visual Studio Code or any other IDE. It describes the architecture, files, logic flow, and debugging steps for the system that tracks `Status.json` and maintains one active `<state>.exe` process based on in-game conditions.

---

## Overview
The project automates the activation of specific dummy state processes (`Docked.exe`, `Supercruise.exe`, etc.) depending on the player's current state in Elite Dangerous. The watcher monitors the game's live telemetry file (`Status.json`) and ensures only one such state process runs at a time.

This enables Stream Deck's Smart Profiles feature to automatically switch between context-specific button layouts by detecting which marker executable is currently running.

**Components:**
1. **StateWatcher** — long-running process that monitors the status file, decodes flags, applies a deterministic priority order, and manages state EXEs.
2. **StateStub** — a lightweight idle process acting as a visible marker for the active state.

**Path monitored:**
`C:\Users\<Username>\Saved Games\Frontier Developments\Elite Dangerous\Status.json` (configurable via `statewatcher.json`)

---

## Architecture Summary
- **Language/Framework:** C# (.NET 8)
- **Runtime Type:** Console app (can be promoted to Windows Service if desired)
- **Primary Mechanism:** `FileSystemWatcher` with debounce and JSON parsing.
- **Decision Logic:** `StateRule[]` array in `Program.cs` defines priority-based rules.
- **Concurrency Safety:** Global mutex ensures a single watcher instance.
- **Process Management:** Uses `System.Diagnostics.Process` to start/stop dummy executables.

---

## File Structure
```
EliteStatusStateSwitcher/
├─ StateWatcher/
│  ├─ Program.cs           → main logic and event handling
│  ├─ Config.cs            → configuration loading from statewatcher.json
│  ├─ Models.cs            → flag enums and rule structure
│  ├─ Debounce.cs          → helper to prevent multiple triggers
│  ├─ StateWatcher.csproj  → project configuration
│  ├─ statewatcher.json    → runtime configuration (Status.json path, enabled states)
│
└─ StateStub/
   ├─ Program.cs           → idle process stub
   ├─ StateStub.csproj     → build configuration
```

---

## Rule Definition
`Rules` is a priority-ordered array of `StateRule` objects. The first matching rule determines which `<state>.exe` is started.

Each `StateRule` specifies:
- **FlagsHas / Flags2Has**: Bits that *must* be set.
- **FlagsNot / Flags2Not**: Bits that *must not* be set.

Example:
```csharp
new StateRule("Supercruise", (uint)ShipFlags.Supercruise, 0, 0, 0)
```
To adjust priority, reorder rules in the array (higher in list = higher priority).

---

## Execution Flow
1. **Startup:** `StateWatcher` launches and reads initial `Status.json`.
2. **Watch:** Sets up `FileSystemWatcher` on the target file.
3. **Debounce:** Waits 120ms after a change event to avoid double reads.
4. **Read & Parse:** Extracts `Flags` and `Flags2` values from JSON.
5. **Evaluate:** Iterates through `Rules`, picking the first match.
6. **Switch State:**
   - Kills any existing state stubs not matching the new state.
   - Launches the correct `<state>.exe` if not already running.
7. **Idle:** Waits for the next file change.

---

## Debugging & Testing
**To simulate conditions:**
1. Make a copy of the current `Status.json`.
2. Manually edit `Flags`/`Flags2` bits to emulate a target state.
3. Replace the live file while watcher is running.
4. Observe log output and running processes.

**Console output includes:**
- State change logs (`<none> → Docked`)
- JSON parsing issues
- Process start/kill results

**Tools useful for inspection:**
- Task Manager → verify only one `<state>.exe` is running.
- PowerShell → `Get-Process <name>` for validation.

---

## Typical Issues
| Issue | Cause | Fix |
|-------|-------|-----|
| Watcher doesn't respond | Wrong file path | Verify `StatusPath` in `statewatcher.json` |
| Permission denied on read | Elite overwrote file mid-read | Built-in retry handles it; adjust delay if frequent |
| Stub processes not found | Missing `<state>.exe` | Ensure all required stubs are in same folder as watcher |
| Rapid toggling | Conflicting rules | Adjust rule priority or add `FlagsNot` constraints |

---

## Extending the Project
**Possible improvements:**
- ✅ ~~Load rules dynamically from config~~ (Implemented via `statewatcher.json`)
- Log state transitions to Windows Event Log or a rolling text log
- Turn `StateWatcher` into a Windows Service using `WorkerService` template
- Add graceful shutdown via named pipe or event signaling instead of `Kill()`
- GUI configuration tool for `statewatcher.json` setup
- Support for composite state rules (e.g., "Hardpoints deployed while in supercruise")
- Cross-platform version (Linux/macOS using platform-specific file watching)

---

## Environment Setup
**Build Requirements:**
- .NET 8 SDK or later (`dotnet --version` ≥ 8.0)
- Visual Studio Code or Visual Studio 2022+

**Build Commands:**
```bash
dotnet build ./StateWatcher

dotnet build ./StateStub
```

**Deployment:**
- Place watcher and stubs in same directory.
- Copy/rename `StateStub.exe` into multiple `<state>.exe` variants matching your rules.

---

## Next Steps for Developer
1. Open `StateWatcher/Program.cs` and tune the `Rules` ordering for desired behavior.
2. Add logging to file (optional `Serilog` or built-in `TraceListener`).
3. Test with live Elite Dangerous telemetry.
4. If stable, consider packaging as a Windows Service.

---

## Maintenance Checklist
- [ ] Verify `Status.json` path matches user environment.
- [ ] Validate rule order with multi-flag conditions.
- [ ] Keep dummy EXEs lightweight and identical.
- [ ] Test transitions across at least: Docked → Supercruise → FSDJump → OnFoot.
- [ ] Commit and tag build once verified.

---

*Maintainer:* Guillermo Llosa  
*Project Alias:* EliteStatusStateSwitcher  
*Scope:* Elite Dangerous telemetry → process signaling framework.
