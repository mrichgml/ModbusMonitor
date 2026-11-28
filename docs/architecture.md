# Architecture

## Goals

- Cross-platform desktop (Windows + Linux) on **.NET 10**
- Modern UI (Avalonia + Fluent2)
- Modbus Poll–class master tooling
- **Per-document connections** (not a single shared connection)
- Extensible paywall (limited runtime first)

## Projects

```
ModbusMonitor.App ──► ModbusMonitor.Core
                 └──► ModbusMonitor.Licensing ──► ModbusMonitor.Core
ModbusMonitor.Tests ──► Core + Licensing
```

### Core

| Component | Responsibility |
|-----------|----------------|
| `ConnectionSettings` / `PollDefinition` | Per-window config models |
| `NModbusSession` | Transport (TCP/UDP/serial/framed) via NModbus |
| `PollEngine` | Periodic read loop, counters, cell updates |
| `RegisterFormatter` | Display / parse 16–64 bit formats + scaling |
| `TrafficLog` | Shared TX/RX/ERR ring buffer |
| `WorkspaceService` | JSON `.mmws` persistence |

### Licensing

`TrialLicenseService` tracks accumulated runtime in `%LocalAppData%/ModbusMonitor/license.json` (or `~/.local/share` equivalents via `SpecialFolder.LocalApplicationData`).

- **Trial**: usable until accumulated runtime ≥ limit (default 30 minutes)
- **Licensed**: keys starting with `MM-` (placeholder validation)
- UI blocks connect / new windows when expired

Swap `ILicenseService` for an online entitlement client without changing ViewModels.

### App (UI)

Tabbed MDI (`TabControl`) hosts `PollDocumentViewModel` instances. Each document:

1. Owns `ConnectionSettings` + `PollDefinition`
2. Owns a `PollEngine` / session
3. Can target a different physical link, TCP port, or slave ID

Dialogs: connection setup, read/write definition, write value.

## Polling model

```
UI timer / StartPolling
        │
        ▼
 PollEngine loop
        │  scanRate + delayBetweenPolls
        ▼
 IModbusSession.ReadAsync(definition)
        │
        ▼
 Register cells updated → DataGrid
        │
        ▼
 TrafficLog entry
```

Writes are on-demand from the selected cell (FC05/06/0F/10).

## Design decisions

1. **Avalonia over WPF/MAUI** — first-class Linux desktop + modern Fluent UI.
2. **NModbus** — mature master API covering the transports we need.
3. **Tabbed MDI** instead of classic Win32 MDI — clearer on multi-monitor / Wayland; still “multiple documents”.
4. **Per-window connection** — requested deviation from Modbus Poll’s shared connection.
5. **Runtime trial** — simplest paywall that maps to “try before buy” without online deps in MVP.

## Extension points

- Address scan / slave scan → new Core services + dialogs
- Charting → subscribe to `PollEngine.CellsUpdated`
- Data logging → sink on successful `PollResult`
- Stronger licensing → replace `TryActivate` with signed JWT / license server
