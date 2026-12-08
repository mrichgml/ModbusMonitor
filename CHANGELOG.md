# Changelog

All notable changes to Modbus Monitor are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.1.0] — 2026-12-08

### Added

- In-app help system (F1 / Help → Contents…) embeds `docs/user-manual.md` with chapter list, filter, screenshots, and selectable markdown rendering
- MSTest coverage for help-manual parsing and image-path rewriting
- CI and Release GitHub Actions; Keep a Changelog; `docs/releasing.md`

### Changed

- Help window upgraded from a short shortcut sheet to the full user manual

## [1.0.0] — 2026-12-08

First public open-source release (MIT).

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
- Single-file self-contained publish for `win-x64` and `linux-x64`
- MSTest unit and loopback integration tests
- User manual, architecture, publishing, and release documentation

[Unreleased]: https://github.com/mrichgml/ModbusMonitor/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.1.0
[1.0.0]: https://github.com/mrichgml/ModbusMonitor/releases/tag/v1.0.0
