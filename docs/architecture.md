# Architecture

## Goals

- Cross-platform desktop (Windows + Linux) on **.NET 10**
- Classic light desktop UI (Avalonia + Fluent2 base, spreadsheet-style DataGrid)
- Full-featured Modbus master / monitoring tooling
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
| `TrafficLog` | Shared TX/RX/ERR ring buffer + optional append-to-file recording |
| `ModbusScanner` | Address range + slave ID probing over a live session |
| `WorkspaceService` | JSON `.mmws` persistence |

### Licensing

`TrialLicenseService` tracks accumulated runtime in `%LocalAppData%/ModbusMonitor/license.json` (or `~/.local/share` equivalents via `SpecialFolder.LocalApplicationData`).

- **Trial**: usable until accumulated runtime ≥ limit (default 30 minutes)
- **Licensed**:
  - `MM-DEV-…` = development/test → strip stays with **Deactivate**
  - `MM-1.{payload}.{hmac}` = offline HMAC-signed license (`SignedLicenseValidator`) → banner hides
- UI blocks connect / new windows when expired
- License strip shows key entry during trial/expired; disappears after a real activation

Swap `ILicenseService` / signing key for an online purchase entitlement client without changing ViewModels.

### App (UI)

Document MDI with a **Documents** tab strip (`DockedDocuments`) plus optional **floating** owned windows:

1. Each `PollDocumentViewModel` owns `ConnectionSettings` + `PollDefinition` + `PollEngine`
2. Docked tabs live in the main window; **Undock** shows the same view-model in a `PollDocumentWindow` owned by `MainWindow`
3. **Redock** returns the document to the tab strip without disposing the session
4. Can target a different physical link, TCP port, or slave ID per document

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

1. **Avalonia over WPF/MAUI** — first-class Linux desktop; classic light chrome over Fluent2.
2. **NModbus** — mature master API covering the transports we need.
3. **Tabbed MDI** instead of classic Win32 MDI — clearer on multi-monitor / Wayland; still “multiple documents”.
4. **Per-window connection** — each document owns its session so different links and slave IDs can run side by side.
5. **Runtime trial** — simplest paywall that maps to “try before buy” without online deps in MVP.

## Extension points

- Address scan / slave scan → new Core services + dialogs
- Charting → subscribe to `PollEngine.CellsUpdated`
- Data logging → sink on successful `PollResult`
- Stronger licensing → replace `TryActivate` with signed JWT / license server
