# Modbus Monitor

Cross-platform Modbus master / monitoring tool built with **.NET 10** and **Avalonia**.  
Inspired by [Modbus Poll](https://www.modbustools.com/mbpoll-user-manual.html), with an important difference: **each MDI window owns its own connection** (serial port, host/port, or slave ID).

## Features (MVP)

| Area | Status |
|------|--------|
| Document tabs (labeled MDI strip) | Done |
| Undock / redock floating windows | Done |
| Per-window Modbus connection | Done |
| TCP / UDP / Serial RTU & ASCII | Done |
| RTU/ASCII over TCP/UDP | Done |
| Periodic polling (scan rate) | Done |
| FC 01–04 read, 05/06/15/16 write | Done |
| Display formats (U16/S16/Hex/Float32/Int32/…) | Done |
| Multi-column register groups (1–8) | Done |
| Communication traffic log | Done (live pane + file recording) |
| Workspace save/load (`.mmws`) | Done |
| Trial runtime paywall hook | Done (30 min default) |
| Address / slave scan | Planned |
| Real-time charting | Planned |
| CSV / Excel logging | Planned |
| Conditional colors / value names | Planned |
| Modbus/TCP Security | Planned |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or newer)
- Windows or Linux desktop

## Build & run

```bash
dotnet restore
dotnet build
dotnet run --project src/ModbusMonitor.App
```

Tests (MSTest):

```bash
dotnet test
```

## Quick start

1. Launch the app — one poll tab opens with a **CONNECTION** panel at the top.
2. Choose transport (e.g. `TcpIp` or `SerialRtu`), set **IP/host + port** or **COM + baud**, then **Connect**.
3. Adjust **Slave ID / function / address / quantity / scan rate** on the same panel.
4. Use **More settings…** for serial parity, RTS/DTR, and other advanced options.
5. **+ New tab** — open another document aimed at a different host, COM port, or slave ID.

## Licensing (paywall stub)

Unlicensed sessions accumulate a **30-minute trial runtime** (persisted under the local app data folder).  
Keys with prefix `MM-` activate the licensed state. Use `MM-DEV-…` for development (banner keeps **Deactivate**); other `MM-…` keys hide the banner. Replace validation before any paid release — see `docs/architecture.md`.

## Documentation

- [Architecture](docs/architecture.md)
- [Progress](docs/progress.md)
- [Issues / backlog](docs/issues.md)
- [Feature parity vs Modbus Poll](docs/feature-parity.md)

## Solution layout

```
src/ModbusMonitor.Core        Modbus transport, polling, formatting, workspace
src/ModbusMonitor.Licensing   Trial / license service
src/ModbusMonitor.App         Avalonia MVVM UI
tests/ModbusMonitor.Tests     MSTest unit tests
docs/                         Progress, issues, design notes
```
