# Changelog

All notable changes to Modbus Monitor are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.1.1] — 2026-12-23

### Fixed

- Help headings and contents links use the active theme colors, including Midnight and other dark themes
- Clicking a help heading or contents link stays in the help window instead of closing the app

## [1.1.0] — 2026-12-23

### Added

- Help → Contents and F1 open the shipped user manual inside the app
- Windows installer that upgrades a previous install
- In-app check for a newer GitHub release, with a status-bar link
- Buy Me a Coffee funding link
- Cybersecurity TARA for the desktop app
- CI and Release GitHub Actions; Keep a Changelog; `docs/releasing.md`

### Changed

- `docs/tara.md` describes Help → Contents and F1 as opening the embedded user manual

## [1.0.0] — 2026-12-16

First public open-source release (MIT). Tag `v1.0.0` points at themes, watch, clocks, and stale-reply skip.

### Added

- Cross-platform Modbus master / monitor (Avalonia + .NET 10)
- Per-document connections: TCP, UDP, Serial RTU/ASCII, RTU/ASCII over TCP/UDP, Modbus/TCP Security (TLS)
- Tabbed MDI with undock / redock floating windows
- Periodic polling, FC 01–04 read, FC 05/06/15/16 write, advanced FC 08/16/17/43
- Display formats (16/32/64-bit), Enron/Daniel mode, scale/offset, value names, conditional colors
- Traffic log (live + file), CSV/Excel data logging, recording review
- Workspace save/load (`.mmws`) with docked vs floating restoration
- Address scan, slave scan, real-time charting
- Built-in multi-tab Modbus slave simulator (patterns, bind conflict checks)
- Appearance themes, custom colors, fonts, classic/modern style
- Watch a register value and pause polling
- Connection time and run time on the poll toolbar
- Single-file self-contained publish for `win-x64` and `linux-x64`
- MSTest unit and loopback integration tests
- User manual, architecture, and publishing documentation

[Unreleased]: https://github.com/mrichgml/ModbusMonitor/compare/v1.1.1...HEAD
[1.1.1]: https://github.com/mrichgml/ModbusMonitor/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/mrichgml/ModbusMonitor/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.0.0
