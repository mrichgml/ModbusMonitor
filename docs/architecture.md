# Architecture

## Goals

- Cross-platform desktop (Windows + Linux) on **.NET 10**
- Desktop UI on Avalonia + Fluent2, with a user-chosen classic or modern style and color theme (steel classic by default)
- Full-featured Modbus master / monitoring tooling
- **Per-document connections** (not a single shared connection)
- Open source (MIT)

## Projects

```
ModbusMonitor.App ──► ModbusMonitor.Core
                 └──► ModbusMonitor.Simulator.Core
ModbusMonitor.Tests ──► Core + Simulator.Core
```

### Core

| Component | Responsibility |
|-----------|----------------|
| `ConnectionSettings` / `PollDefinition` | Per-window config models |
| `NModbusSession` | Transport (TCP/UDP/serial/framed) via NModbus. Modbus TCP ignores a reply whose transaction id is older than the request, so a server resumed from a debugger does not desynchronise the session |
| `PollEngine` | Periodic read loop, counters, cell updates. Tracks connection time and polling run time for the toolbar. A cell watch (`RegisterWatch`) stops the loop after a matching read and raises `WatchHit`; the session stays connected |
| `RegisterFormatter` | Display / parse 16–64 bit formats + scaling |
| `TrafficLog` | Shared TX/RX/ERR ring buffer + optional append-to-file recording |
| `RecordFileLoader` | Parse traffic `.log` / data CSV / Excel for the review window |
| `ModbusScanner` | Address range + slave ID probing over a live session |
| `WorkspaceService` | JSON `.mmws` persistence |
| `AppearanceSettings` / `AppearanceStore` | Per-user theme, custom palettes, fonts and density in `%AppData%/ModbusMonitor/appearance.json` (not the workspace). Built-in palettes stay fixed; **Edit colors** stores a `CustomTheme` copy |
| `ReleaseCatalog` | Reads the latest GitHub release and accepts only links on this project's release pages and installer downloads |
| `HelpManualDocument` / `HelpLink` | Splits the embedded user manual into help topics, maps `#heading` links to those topics, and classifies help hyperlinks so fragments stay in the app |

### App (UI)

Document MDI with a **Documents** tab strip (`DockedDocuments`) plus optional **floating** owned windows:

1. Each `PollDocumentViewModel` owns `ConnectionSettings` + `PollDefinition` + `PollEngine`
2. Docked tabs live in the main window; **Undock** shows the same view-model in a `PollDocumentWindow` owned by `MainWindow`
3. **Redock** returns the document to the tab strip without disposing the session
4. Can target a different physical link, TCP port, or slave ID per document

Dialogs: connection setup, read/write definition, write value.

Windows UI: `OverlayPopups` embeds menu/ComboBox popups. `Win32SquareCorners` sets DWM `DoNotRound` for the classic style and `Round` for the modern style (Win11). `AppearanceApplicator` writes palette, font and corner resources into `App.axaml` DynamicResource keys and switches the Fluent theme variant to Dark for Midnight and for any custom theme marked as dark chrome.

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

Each cell can store a watch string. After a successful read, `RegisterWatch` compares it with the displayed value (and the formatted number, so `1` and `1.0` match). A hit breaks the poll loop before the next delay. The watch is kept and written to the workspace with the other per-cell fields.

## Design decisions

1. **Avalonia over WPF/MAUI** — first-class Linux desktop. The default chrome is classic steel over Fluent2; View → Appearance can switch theme, fonts and classic versus modern corners without a second theme engine.
2. **NModbus** — mature master API covering the transports we need.
3. **Tabbed MDI** instead of classic Win32 MDI — clearer on multi-monitor / Wayland; still “multiple documents”.
4. **Per-window connection** — each document owns its session so different links and slave IDs can run side by side.
5. **MIT open source** — no runtime paywall; fork and extend freely.

## Extension points

- Address scan / slave scan → new Core services + dialogs
- Charting → subscribe to `PollEngine.CellsUpdated`
- Data logging → sink on successful `PollResult`
