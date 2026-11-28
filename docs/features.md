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
| Scan rate / periodic poll | ✅ | |
| Read/write once | ✅ | |
| Disable on error | ✅ | |
| Display formats 16/32/64 | ✅ | Display menu 16/32/64 + Cell properties (F2); write encode for all |
| Enron/Daniel 32-bit mode | ✅ | Setup → Advanced poll options |
| Scaling | ✅ | Cell properties (F2): scale + offset; persisted in workspace |
| Name cells | ✅ | Name column + Cell properties (F2); persisted in workspace |
| Write from value cell | ✅ | Write dialog |
| Traffic monitoring | ✅ | Live pane + optional logfile recording |
| Workspace save/open | ✅ | `.mmws` JSON |
| Context help / export / print | ✅ | F1 help; CSV export; printable HTML grid |
| Address scan | ✅ | Functions → Address scan (Alt+A) |
| Slave scan | ✅ | Functions → Slave scan (Alt+S) |
| Real-time charting | ✅ | Up to 12 series; Functions → Real-time chart (F12) |
| Conditional colors | ✅ | Display → Value names & colors |
| Value names | ✅ | Display → Value names & colors |
| CSV data logging | ✅ | View → Start/Stop data logging |
| Excel logging | ✅ | View → Start Excel logging (`.xlsx` via ClosedXML) |
| OLE/Automation | ➖ | Out of scope for Avalonia MVP |
| Trial licensing | ✅ | Accumulated runtime minutes (default 30), not calendar days |
| Single-file publish | ✅ | `scripts/publish.ps1` → win-x64 / linux-x64 |
| Modbus slave simulator | ✅ | Built into App (F11) + optional standalone; patterns + graph; see [simulator.md](simulator.md) |
| Data trending / chart | ✅ | Functions → Real-time chart (F12); pause + history depth |
| Loopback integration tests | ✅ | TCP slave in-process; read/write + PollEngine |

## Design choices

1. **Per-window connections** — monitor different physical links, TCP ports, and slave IDs simultaneously without a global connection dialog.
2. **Cross-platform** — Linux and Windows via Avalonia; no Win32 OLE.
3. **Paywall model** — accumulated runtime (configurable) rather than calendar evaluation, easier to wire to future online entitlements.
