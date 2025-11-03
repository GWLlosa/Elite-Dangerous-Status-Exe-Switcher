# Elite Dangerous Status Exe Switcher

**Automatic Stream Deck profile switching for Elite Dangerous based on real-time game state**

A lightweight tool that enables Stream Deck's Smart Profile feature to automatically switch between context-specific button layouts as you play Elite Dangerous—without plugin limitations or complex workarounds.

## The Problem

Elite Dangerous has approximately **400 different keybinds and commands** spanning ship flight, combat, navigation, SRV driving, on-foot controls, and more. Meanwhile, your Stream Deck has between **6 and 32 physical buttons** depending on the model (Mini: 6, Standard/MK.2: 15, XL: 32, Plus: 8).

The commands you need change dramatically based on game context:
- **Docked at a station**: Refuel, repair, access markets, manage cargo, outfitting
- **In flight/combat**: Deploy hardpoints, shield cells, target management, flight assist
- **In supercruise**: Navigation, system scanning, throttle to destination
- **Driving an SRV**: Turret controls, cargo scoop, wave scanner, terrain navigation
- **On foot**: Weapon switching, scanning, inventory, suit abilities

You need different button layouts for each context, but you're forced to pick just 6-32 buttons total.

## The Solution

**Stream Deck's Smart Profiles** feature can automatically switch to different profiles when specific applications are detected running. However, Elite Dangerous runs as a single `EliteDangerous64.exe` process regardless of whether you're docked, in combat, or on foot—so Smart Profiles alone can't distinguish between game states.

**This tool bridges that gap.** It monitors Elite's `Status.json` telemetry file (which updates every few seconds with your current game state) and maintains lightweight "marker" executables that run only during specific states. For example:
- `Docked.exe` runs only when you're docked at a station
- `Supercruise.exe` runs only during supercruise
- `OnFootExterior.exe` runs only when on foot outside
- And so on...

These tiny marker processes give Stream Deck something to detect, triggering automatic profile switches as you transition between game states.

## How It Works

```
Elite Dangerous Status.json → StateWatcher monitors → Spawns/kills state EXEs → Stream Deck detects → Auto-switches profile
```

1. **StateWatcher.exe** monitors `C:\Users\<You>\Saved Games\Frontier Developments\Elite Dangerous\Status.json`
2. As your game state changes (detected via JSON flag bits), StateWatcher ensures exactly one state-specific marker exe is running
3. Stream Deck's Smart Profiles detect the marker exe and automatically switch to the corresponding profile
4. Your buttons instantly change to show controls relevant to your current context

### State Detection Example

When you dock at a station:
- Status.json updates with the "Docked" flag bit
- StateWatcher kills any running state exe (e.g., `Supercruise.exe`)
- StateWatcher launches `Docked.exe` (a tiny idle process)
- Stream Deck detects `Docked.exe` running
- Stream Deck switches to your "Docked" profile with refuel/repair/market buttons

The marker processes are extremely lightweight (~2-5MB each) and do nothing except exist—they're pure triggers for Stream Deck.

## Why This Approach?

### vs. Stream Deck Elite Plugin

The excellent [streamdeck-elite plugin](https://github.com/mhwlng/streamdeck-elite) offers deep Elite integration with dynamic buttons and automatic profile switching. However, due to Elgato SDK limitations, **the plugin can only switch to profiles that are "owned" by the plugin itself**. This means:
- You cannot use your existing Stream Deck profiles
- You must export profiles to the plugin directory
- You must manually edit manifest.json files
- Profile changes require deleting originals and reinstalling through the plugin

**Elite Status Exe Switcher** works with Stream Deck's native Smart Profiles feature, so:
- ✅ Use your existing profiles—no export/import needed
- ✅ No manifest.json editing or plugin ownership constraints
- ✅ Simple setup: just point Smart Profiles at the marker EXEs
- ✅ Works independently of Stream Deck plugins

### vs. Dummy App Workarounds

Some users create "dummy applications" with AppleScript/Keyboard Maestro that launch based on complex window detection or UI image scanning. **Elite Status Exe Switcher** is purpose-built for Elite Dangerous:
- ✅ Direct Status.json monitoring—no screen scraping or window title detection
- ✅ Instant state detection (updates every few seconds with the game)
- ✅ No additional automation software required (Keyboard Maestro, etc.)
- ✅ Supports all game states out of the box

## Features

- **Real-time Status.json monitoring** with FileSystemWatcher and debounce
- **Configurable state priority** and enabled/disabled states
- **Supports all major game states**: Docking, flight, supercruise, SRV, on-foot (station/exterior/hangar), FSD jumping, combat, and more
- **Extremely lightweight marker processes** (~2-5MB each, idle CPU usage)
- **Self-contained executables**: Single-file publish, no .NET runtime required
- **Simple JSON configuration**: No rebuilding or recompiling needed

## Quick Start

1. **Download** the latest release from the [Releases page](https://github.com/GWLlosa/Elite-Dangerous-Status-Exe-Switcher/releases)
2. **Extract** to a folder of your choice
3. **Edit** `statewatcher.json` and set `StatusPath` to your Status.json location:
   - Default: `C:\Users\<YourUsername>\Saved Games\Frontier Developments\Elite Dangerous\Status.json`
4. **Run** `StateWatcher.exe` (keep it running while playing)
5. **Configure** Stream Deck Smart Profiles to detect the marker EXEs (see [Stream Deck Setup](#stream-deck-setup))

## Installation Details

### Finding Your Status.json Path

Elite Dangerous writes Status.json to your Saved Games folder. The default location is:

```
C:\Users\<YourUsername>\Saved Games\Frontier Developments\Elite Dangerous\Status.json
```

If you've moved your save directory or use a different Windows user, check:
- Elite Dangerous → Options → Controls → Browse to see where your bindings are saved
- Status.json is in the same folder as your journal files

### First Run

When you first run `StateWatcher.exe`:
1. It will look for Status.json at the configured path
2. It will generate marker executables (Docked.exe, Supercruise.exe, etc.) in the same directory
3. It will begin monitoring Status.json and starting/stopping marker processes based on game state
4. A console window will show state changes in real-time

Keep this console window open while playing (you can minimize it).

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

### Prerequisites

1. Download and install this tool (see Installation above)
2. Run `StateWatcher.exe` once to generate the marker EXEs in the same directory
3. Keep `StateWatcher.exe` running while playing Elite Dangerous

### Configuring Smart Profiles

Stream Deck's **Smart Profiles** feature automatically switches profiles when specific applications are detected. Here's how to set it up:

1. **Open Stream Deck Preferences** (click the Stream Deck icon in system tray → Preferences)

2. **Create profiles for each game state you want**:
   - Right-click the profile switcher (top of Stream Deck software)
   - Create profiles like "Elite - Docked", "Elite - Supercruise", "Elite - On Foot", etc.
   - Configure buttons for each profile with relevant Elite commands

3. **Assign marker EXEs to profiles**:
   - In Preferences, go to the **Profiles** tab
   - Find each Elite profile you created
   - Click the **+ Application** button
   - Browse to your StateWatcher installation directory
   - Select the corresponding marker exe:
     - `Docked.exe` for your docking profile
     - `Supercruise.exe` for your supercruise profile
     - `OnFootExterior.exe` for your on-foot profile
     - And so on...

4. **Enable automatic switching**:
   - After assigning applications, **minimize the Stream Deck software** (this is required for Smart Profiles to work)
   - The software must be running but minimized to the system tray

5. **Test it**:
   - Launch Elite Dangerous and start playing
   - As you dock, enter supercruise, exit your ship, etc., your Stream Deck should automatically switch profiles
   - You'll see `StateWatcher.exe` output in the console showing state changes

### Example Profile Setup

| Game State | Stream Deck Profile Name | Assigned Application | Example Buttons |
|------------|-------------------------|---------------------|-----------------|
| Docked at station | Elite - Docked | `Docked.exe` | Refuel, Repair, Contacts, Outfitting, Market |
| Supercruise | Elite - Supercruise | `Supercruise.exe` | Nav Panel, System Map, Throttle 75%, FSD Jump |
| In combat | Elite - InShip | `InShip.exe` | Deploy Hardpoints, Shield Cell, Chaff, Heatsink |
| Driving SRV | Elite - SRV | `InSRV.exe` | Turret Mode, Cargo Scoop, Wave Scanner, Recall Ship |
| On foot outside | Elite - On Foot | `OnFootExterior.exe` | Primary Weapon, Tool, Scan, Flashlight |

### Troubleshooting

- **Profiles not switching?** Make sure Stream Deck software is **minimized** (not closed, not maximized—minimized to tray)
- **StateWatcher not detecting states?** Verify the `StatusPath` in `statewatcher.json` points to your correct Status.json location
- **Marker EXEs not found?** Make sure you ran `StateWatcher.exe` at least once to generate the stub executables

## Building from Source

Requires .NET 8.0 SDK or later.

```powershell
# Clone the repository
git clone https://github.com/GWLlosa/Elite-Dangerous-Status-Exe-Switcher.git
cd Elite-Dangerous-Status-Exe-Switcher

# Build
dotnet build

# Create release build (single-file executable)
dotnet publish StateWatcher/StateWatcher.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Build output will be in the per-project publish folder. To produce a single unified publish folder (recommended), use the provided `PublishAll.proj` which publishes StateWatcher and every state stub into a single folder under `artifacts`:

```powershell
dotnet msbuild PublishAll.proj -t:PublishAll -p:Configuration=Release -p:RuntimeIdentifier=win-x64
```

The unified output folder will be:

```
artifacts\publish\Release\net8.0-windows\win-x64\publish\
```

Copy that folder to your desired installation location, then follow the [Quick Start](#quick-start) instructions.

## Common Use Cases

### Exploration & Supercruise
When exploring systems or traveling between stations, you need:
- Navigation controls (galaxy map, system map)
- Throttle management (50%, 75%, 100%)
- Discovery scanner, FSS mode
- Heat sink for scooping stars

Automatically switch to your **Supercruise profile** with these buttons ready.

### Docked at Station
When docked, combat controls are useless. Instead you need:
- Station services (refuel, repair, restock)
- Market, outfitting, shipyard
- Contacts (missions, passenger lounge)
- Engineers (if at engineer base)

Automatically switch to your **Docked profile** with station-specific shortcuts.

### Combat & Flight
When flying in normal space or engaging enemies:
- Deploy/retract hardpoints
- Fire groups and weapon selection
- Shield cell banks, chaff, heatsinks
- Target management (next hostile, wingman targets)
- Flight assist toggle, boost

Automatically switch to your **InShip profile** optimized for combat.

### Surface Operations (SRV)
When driving an SRV on planets:
- Turret mode toggle
- Cargo scoop for materials
- Wave scanner
- Dismiss/recall ship
- Lights and night vision

Automatically switch to your **InSRV profile** with ground vehicle controls.

### On-Foot (Odyssey)
When exploring stations or settlements on foot:
- Weapon switching (primary, secondary, tool)
- Grenade selection
- Suit abilities (shield, cloak, etc.)
- Scanning and flashlight
- Mission-specific actions

Automatically switch to your **OnFoot profile** for first-person gameplay.

## Development Notes

- Built with .NET 8.0
- Uses FileSystemWatcher with debounce logic for efficient monitoring
- Single-file publish enabled for easy distribution
- Priority-based state evaluation (first matching state wins)
- Automated publish-time stub copying

## Command Line Options

- `--config <path>` - Use specific config file instead of statewatcher.json
- Set `STATEWATCHER_CONFIG` environment variable to override config path globally

## Community & Support

- **Issues & Bug Reports**: [GitHub Issues](https://github.com/GWLlosa/Elite-Dangerous-Status-Exe-Switcher/issues)
- **Discussions**: [GitHub Discussions](https://github.com/GWLlosa/Elite-Dangerous-Status-Exe-Switcher/discussions)
- **Contributing**: See [CONTRIBUTING.md](CONTRIBUTING.md)

## Related Projects

- [streamdeck-elite](https://github.com/mhwlng/streamdeck-elite) - Full-featured Stream Deck plugin for Elite Dangerous with dynamic buttons
- [Elite Dangerous Player Journal Docs](https://elite-journal.readthedocs.io/) - Official documentation for Status.json and journal files
- [EDRefCard](https://edrefcard.info/) - Elite Dangerous keybind reference

## License

MIT License - See [LICENSE](LICENSE) file for details

---

**o7 Commander** - Fly safe!