# Change Log
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2024-01-10
### Added
- Initial release
- Real-time monitoring of Elite Dangerous Status.json
- Configurable state priorities and executable paths
- Automatic process switching based on game state
- Lightweight process stub for maintaining state
- JSON configuration support
- File system watching with debouncing
- Support for all major game states (Combat, FSS, SAA, MainShip, OnFoot)
- Command line configuration override options
- Automated stub deployment during build