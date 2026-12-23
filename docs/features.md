# Features & roadmap

Legend: ✅ done · 🟡 partial · ❌ planned · ➖ out of scope for MVP

| Capability | Status | Notes |
|------------|--------|-------|
| Multiple data windows (tabbed MDI) | ✅ | Labeled document tabs + undockable floating windows |
| Per-window connection | ✅ | Each window owns its own serial/TCP/UDP session and slave ID |
| Serial RTU / ASCII | ✅ | |
| Modbus TCP/IP | ✅ | |
| Modbus UDP/IP | ✅ | |
| RTU/ASCII over TCP/UDP | ✅ | |
| Modbus/TCP Security | ✅ | TcpIpSecure — TLS on typical port 802 |
| FC 01–04 read | ✅ | |
| FC 05, 06, 15, 16 write | ✅ | |
| FC 08, 16 (22), 17 (23), 43 | ✅ | Functions → Advanced functions (NModbus capability dependent) |
| Scan rate / periodic poll | ✅ | Toolbar shows connection time, run time, Tx, errors and last response. Late replies after a paused server are skipped; polling stays connected |
| Read/write once | ✅ | |
| Disable on error | ✅ | |
| Display formats 16/32/64 | ✅ | Display menu, F2, or grid right-click → Format; 32-bit uses 2 registers and 64-bit uses 4 as one value |
| Enron/Daniel 32-bit mode | ✅ | Setup → Advanced poll options |
| Scaling | ✅ | Cell properties (F2): scale + offset; persisted in workspace |
| Name cells | ✅ | Name column + Cell properties (F2); persisted in workspace |
| Write from value cell | ✅ | Write dialog; Excel-style fill handle copies Name / Value / Fmt |
| Traffic monitoring | ✅ | Live pane + optional logfile recording; View → Review recordings |
| Workspace save/open | ✅ | `.mmws` JSON; restores docked vs floating tabs |
| Appearance | ✅ | View → Appearance: color theme, editable custom themes, classic/modern style, fonts, row density. Per user, not in the workspace |
| Context help / export / print | ✅ | F1 / Help → Contents opens the embedded user manual; heading colors follow the theme; contents links jump inside help; CSV export; printable HTML grid |
| Address scan | ✅ | Functions → Address scan (Alt+A) |
| Slave scan | ✅ | Functions → Slave scan (Alt+S) |
| Real-time charting | ✅ | Up to 12 series; Functions → Real-time chart (F12) |
| Conditional colors | ✅ | Display → Value names & colors (by value); per-register/line highlight via grid context menu |
| Watch value | ✅ | Display, cell properties, or grid right-click. A matching read pauses polling and notifies; the watch stays set and is saved in the workspace |
| Value names | ✅ | Display → Value names & colors |
| CSV data logging | ✅ | View → Start/Stop data logging; review in the same viewer |
| Excel logging | ✅ | View → Start Excel logging (`.xlsx` via ClosedXML) |
| OLE/Automation | ➖ | Out of scope for Avalonia MVP |
| MIT open source | ✅ | No trial/paywall; see `LICENSE` |
| Single-file publish | ✅ | `scripts/publish.ps1` → win-x64 / linux-x64 |
| Windows installer | ✅ | `scripts/build-installer.ps1` → setup that installs over a previous copy |
| Update check | ✅ | Startup and Help → Check for updates; status-bar link when a newer release exists |
| Modbus slave simulator | ✅ | Built into App (F11); multi-tab undockable slaves + bind/serial conflict checks; optional standalone; see [simulator.md](simulator.md) |
| Data trending / chart | ✅ | Functions → Real-time chart (F12); pause + history depth |
| Loopback integration tests | ✅ | TCP slave in-process; read/write + PollEngine |

## Design choices

1. **Per-window connections** — monitor different physical links, TCP ports, and slave IDs simultaneously without a global connection dialog.
2. **Cross-platform** — Linux and Windows via Avalonia; no Win32 OLE.
3. **MIT open source** — no runtime paywall; manual UI checks live in [manual-tests.md](manual-tests.md).
