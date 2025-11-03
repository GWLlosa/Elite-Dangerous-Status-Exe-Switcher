# Change Log
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2025-11-03

### Added
- **Initial release** - Elite Dangerous Status Exe Switcher for Stream Deck automatic profile switching
- Real-time monitoring of Elite Dangerous `Status.json` file via FileSystemWatcher
- Lightweight marker executables that run based on current game state (Docked.exe, Supercruise.exe, etc.)
- Support for all major game states:
  - **Ship states**: InShip, InFighter, Supercruise, FsdJump, FsdCharging, MassLocked, Docked, Landed
  - **SRV states**: InSRV
  - **On-foot states**: OnFoot, OnFootExterior, OnFootStation, OnFootHangar
  - **Fallback**: Unknown state
- Configurable state priority system (first matching state wins)
- JSON configuration file (`statewatcher.json`) for easy setup
- File system watching with debounce logic to prevent rapid state flickering
- Command line options:
  - `--config <path>` to specify custom config file
  - `STATEWATCHER_CONFIG` environment variable support
- Automated stub executable deployment during build process
- Self-contained single-file executable (no .NET runtime installation required)
- Comprehensive documentation:
  - Detailed README with problem statement, solution explanation, and setup guide
  - Stream Deck Smart Profiles configuration walkthrough
  - Common use case examples (exploration, combat, docking, SRV, on-foot)
  - Contributing guidelines and Code of Conduct
  - Security policy

### Technical Details
- Built with .NET 8.0
- Uses priority-based state evaluation for predictable behavior
- Minimal memory footprint for marker processes (~2-5MB each)
- Compatible with all Stream Deck models (Mini, Standard, MK.2, XL, Plus)
- Windows-only (Elite Dangerous Status.json location is Windows-specific)
