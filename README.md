# Modbus Monitor

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-ffdd00?style=flat&logo=buy-me-a-coffee&logoColor=black)](https://buymeacoffee.com/mrichardsons)

Cross-platform Modbus master / monitoring tool built with **.NET 10** and **Avalonia**.  
**Each MDI window owns its own connection** (serial port, host/port, or slave ID), so you can poll different links and devices side by side.

## Features (MVP)

| Area | Status |
|------|--------|
| Document tabs (labeled MDI strip) | Done |
| Undock / redock floating windows | Done |
| Per-window Modbus connection | Done |
| TCP / UDP / Serial RTU & ASCII | Done |
| RTU/ASCII over TCP/UDP | Done |
| Periodic polling (scan rate, connection time, run time) | Done |
| FC 01–04 read, 05/06/15/16 write | Done |
| Display formats (U16/S16/Hex/Float32/Int32/…) | Done |
| Multi-column register groups (1–8) | Done |
| Communication traffic log | Done (live pane + file recording) |
| Workspace save/load (`.mmws`) | Done |
| Address / slave scan | Done |
| Real-time charting | Done |
| CSV data logging | Done |
| Conditional colors / value names | Done |
| Watch a value and pause polling | Done |
| Modbus/TCP Security (TLS) | Done |
| Enron/Daniel 32-bit mode | Done |
| Help / grid export & print | Done (F1 opens the user manual) |
| Appearance (theme, custom colors, fonts, classic/modern) | Done |
| Single-file publish (win/linux) | Done |
| Windows installer (upgrades a previous install) | Done |
| Update check with a link to a newer release | Done |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)
- Windows or Linux desktop

## Build & run

```bash
dotnet restore
dotnet build
dotnet run --project src/ModbusMonitor.App
dotnet run --project src/ModbusMonitor.Simulator
```

Tests (MSTest):

```bash
dotnet test
```

Publish single-file self-contained builds (`win-x64` + `linux-x64`):

```powershell
./scripts/publish.ps1
```

See [docs/publishing.md](docs/publishing.md).

Windows installer (installs over a previous copy):

```powershell
./scripts/build-installer.ps1
```

## Quick start

1. Launch the app — one poll tab opens with a **CONNECTION** panel at the top.
2. Choose transport (e.g. `TcpIp` or `SerialRtu`), set **IP/host + port** or **COM + baud**, then **Connect**.
3. Adjust **Slave ID / function / address / quantity / scan rate** on the same panel.
4. Use **More settings…** for serial parity, RTS/DTR, and other advanced options.
5. **+ New tab** — open another document aimed at a different host, COM port, or slave ID.

## License

Open source under the [MIT License](LICENSE).

## Documentation

- [User manual](docs/user-manual.md) — how to use the app, with screenshots
- [Architecture](docs/architecture.md)
- [Progress](docs/progress.md)
- [Issues / backlog](docs/issues.md)
- [Features & roadmap](docs/features.md)
- [Manual tests](docs/manual-tests.md) — UI / dogfood cases MSTest cannot cover
- [Publishing](docs/publishing.md) — single-file builds and the Windows installer
- [Releasing](docs/releasing.md)
- [Changelog](CHANGELOG.md)
- [Slave simulator](docs/simulator.md)
- [Threat analysis and risk assessment](docs/tara.md) — assets, threats, and mitigations for the desktop app

## Solution layout

```
src/ModbusMonitor.Core            Modbus transport, polling, formatting, workspace
src/ModbusMonitor.App             Avalonia MVVM UI
src/ModbusMonitor.Simulator       Avalonia Modbus slave simulator UI
src/ModbusMonitor.Simulator.Core  Simulator host, config, datastore setup
tests/ModbusMonitor.Tests         MSTest unit tests
docs/                             Progress, issues, design notes
```

## Support
If you find this useful, you can [buy me a coffee](https://buymeacoffee.com/mrichardsons) ☕
