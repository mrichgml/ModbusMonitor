# Feature parity vs Modbus Poll

Reference: [Modbus Poll User Manual](https://www.modbustools.com/mbpoll-user-manual.html)

Legend: ✅ done · 🟡 partial · ❌ not yet · 🔀 intentional difference

| Modbus Poll capability | Status | Notes |
|------------------------|--------|-------|
| MDI multiple data windows | ✅ | Labeled document tabs + undockable floating windows |
| Shared connection for all windows | 🔀 | **Each window has its own connection** |
| Serial RTU / ASCII | ✅ | |
| Modbus TCP/IP | ✅ | |
| Modbus UDP/IP | ✅ | |
| RTU/ASCII over TCP/UDP | ✅ | |
| Modbus/TCP Security | ❌ | I-009 |
| FC 01–04 read | ✅ | |
| FC 05, 06, 15, 16 write | ✅ | |
| FC 08, 11, 17, 22, 23, 43 | ❌ | I-006 |
| Scan rate / periodic poll | ✅ | |
| Read/write once | ✅ | |
| Disable on error | ✅ | |
| Display formats 16/32/64 | 🟡 | Major formats; more endian combos possible |
| Scaling | 🟡 | Model supports; UI edit limited |
| Name cells | 🟡 | Editable Name column |
| Write from value cell | ✅ | Write dialog |
| Traffic monitoring | ✅ | |
| Workspace save/open | ✅ | `.mmws` JSON |
| Address scan | ❌ | I-001 |
| Slave scan | ❌ | I-002 |
| Real-time charting | ❌ | I-004 |
| Conditional colors | ❌ | I-005 |
| Value names | ❌ | I-005 |
| CSV / Excel logging | ❌ | I-003 |
| OLE/Automation | ❌ | Out of scope for Avalonia MVP |
| 30-day evaluation license | 🔀 | Runtime-minute trial instead of calendar days |

## Intentional differences

1. **Per-window connections** — monitor different physical links, TCP ports, and slave IDs simultaneously without juggling a global connection dialog.
2. **Cross-platform** — Linux and Windows via Avalonia; no Win32 OLE.
3. **Paywall model** — accumulated runtime (configurable) rather than calendar evaluation, easier to wire to future online entitlements.
