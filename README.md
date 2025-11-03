# Elite Dangerous Status Exe Switcher

A tool that monitors Elite Dangerous' Status.json and maintains exactly one state-specific executable running at a time. Built to support Stream Deck integration through process-existence triggers.

## Overview

When playing Elite Dangerous, this tool:
1. Watches the game's Status.json telemetry file
2. Detects your current state (Docked, Supercruise, On Foot, etc.)
3. Ensures exactly one state-specific exe is running (e.g., `Docked.exe` when docked)
4. Automatically switches between states as you play

This lets you use the Stream Deck's "Application" or "Process" triggers to show different button layouts based on your in-game state.

## Features

- Monitors Elite's Status.json file in real-time
- Configurable state priority and enabled/disabled states
- Supports all major game states (docking, flight, SRV, on-foot)
- Extremely lightweight marker processes (tiny memory footprint)
- Self-contained executables (no runtime dependencies)
- Configuration via JSON (no rebuilding needed)

## Installation

1. Download the latest release
2. Extract to a folder of your choice
3. Edit `statewatcher.json` to set your Elite Dangerous Status.json path
4. Run `StateWatcher.exe`

## Configuration

Edit `statewatcher.json` to configure:

```json
{
  "StatusPath": "C:\\Users\\YourUser\\Saved Games\\Frontier Developments\\Elite Dangerous\\Status.json",
  "States": [
    { "Name": "OnFootExterior", "Enabled": true },
    { "Name": "Supercruise", "Enabled": true },
    { "Name": "Docked", "Enabled": true }
    // ... add/remove/reorder states as needed
  ]
}
```

- **StatusPath**: Path to Elite's Status.json file
- **States**: List of states in priority order (first matching state wins)
  - **Name**: State name (must match internal names)
  - **Enabled**: Whether this state is considered

### Available States

- `OnFootExterior` - On foot outside
- `OnFootStation` - On foot in a station
- `OnFootHangar` - On foot in a ship hangar
- `OnFoot` - On foot (general)
- `FsdJump` - Jumping between systems
- `Supercruise` - In supercruise
- `FsdCharging` - FSD is charging
- `MassLocked` - Mass locked by nearby objects
- `Docked` - Docked at a station
- `Landed` - Landed on a planet
- `InSRV` - In an SRV
- `InFighter` - In a fighter
- `InShip` - In main ship
- `Unknown` - Fallback state

## Stream Deck Setup

1. Add "Application" or "Process Running" triggers to your Stream Deck
2. Set them to watch for specific state EXEs (e.g., "Docked.exe")
3. Configure different button layouts for each state
4. The tool automatically switches states as you play

## Building from Source

Requires .NET 8.0 SDK or later.

```powershell
# Clone the repository
git clone https://github.com/YourUsername/Elite-Dangerous-Status-Exe-Switcher

# Build
dotnet build

# Create release build
dotnet publish -c Release -r win-x64 --self-contained true
```

Build output will be in `StateWatcher/bin/Release/net8.0/win-x64/publish/`.

## Development Notes

- Built with .NET 8.0
- Uses FileSystemWatcher with debounce
- Single-file publish enabled
- Priority-based state evaluation
- Automated publish-time stub copying

## Command Line Options

- `--config <path>` - Use specific config file
- Set `STATEWATCHER_CONFIG` environment variable to override config path

## License

MIT License - See LICENSE file for details