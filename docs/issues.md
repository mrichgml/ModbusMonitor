# Issues & backlog

Track known gaps and follow-ups. Prefer linking PRs when closing items.

## Open

| ID | Severity | Area | Description |
|----|----------|------|-------------|
| — | — | — | *(none)* |

## Resolved

| ID | Resolved | Notes |
|----|----------|-------|
| I-035 | 2026-12-23 | Help headings follow the active theme, including Midnight; clicking a contents heading stays in help instead of crashing |
| I-034 | 2026-11-29 | Review grids: wider Time/Direction/Connection columns, sort off (glyph was clipping “Dir”→“Di”), window ≥960px |
| I-033 | 2026-11-29 | Win11 popup rounding: `OverlayPopups=true` + `DwmSetWindowAttribute(DWMWCP_DONOTROUND)` / `Win32Properties.DoNotRound` on windows and PopupRoot |
| I-032 | 2026-11-29 | Address-scan columns widened; slave exceptions show “Illegal data address”; review columns/min widths + filtered row count; Display→format selects Name cell on focus and reformats Value immediately |
| I-031 | 2026-11-29 | Simulator pattern ticks posted from each slave VM (not only the mounted selected view) so background tabs keep animating |
| I-030 | 2026-11-29 | Drag-fill copies source/dest indices before `Capture(null)` / `EndFillDrag` so fill write still runs |
| I-029 | 2026-11-29 | Squared PopupRoot / MenuItem / ComboBox popup borders so menu and combo drop-downs match classic chrome |
| I-028 | 2026-11-29 | Value column widened to 120; traffic RX logs full register/coil payload; Excel Value written as number when parseable |
| I-027 | 2026-11-29 | Simulator PointSource BeforeRead/Write reject addresses ≥ configured size with IllegalDataAddress |
| I-026 | 2026-11-29 | Debug DevTools rebound to Ctrl+Shift+F12 so F12 stays real-time chart |
| I-025 | 2026-11-29 | Write… pre-fills `FormattedValue` (raw formatted) instead of value-name labels |
| I-024 | 2026-11-29 | CornerRadius=0 on TextBox/ComboBox/NumericUpDown and menu/combo flyout presenters |
| I-023 | 2026-11-29 | Pattern ticks seed from DataStore (not stale UI) so master writes on unpatterned HRs survive Animate HR |
| I-022 | 2026-11-29 | Show traffic `IsChecked` binding Mode=TwoWay |
| I-021 | 2026-11-29 | Window.KeyBindings for Ctrl+N/W, Ctrl+Shift+U/D, F6; MenuItem.InputGesture for gesture text |
| I-014 | 2026-11-28 | Loopback Modbus/TCP slave integration tests (read/write holdings, coils, PollEngine) |
| I-013 | 2026-11-28 | `scripts/publish.ps1` single-file self-contained win-x64 + linux-x64; docs/publishing.md |
| I-011 | 2026-11-28 | Enron/Daniel mode: Quantity×2 wire words, stride-2 cell mapping; Setup → Advanced poll options |
| I-010 | 2026-11-28 | Help (F1) + About; File → Export/Print register grid (CSV / printable HTML) |
| I-009 | 2026-11-28 | TcpIpSecure (TLS 1.2/1.3) via SslStream + Modbus IP framing; UI defaults port 802 |
| I-001 | 2026-11-28 | Address scan (Alt+A) — probe address range, OK/fail + values |
| I-002 | 2026-11-28 | Slave scan (Alt+S) — probe slave ID range on current connection |
| I-003 | 2026-11-28 | CSV data logging of polled register samples (View → Start data logging) |
| I-004 | 2026-11-28 | Real-time chart (up to 12 series) via Functions → Real-time chart |
| I-005 | 2026-11-28 | Value names + conditional colors (Display → Value names & colors) |
| I-006 | 2026-11-28 | Advanced FCs: 08/16/17/43 via Functions → Advanced functions |
| I-008 | 2026-11-29 | Licensing removed — app is MIT open source (was HMAC `MM-1.` / trial) |
| I-012 | 2026-11-28 | SerialPortGate prevents two documents opening the same COM port |
| I-007 | 2026-11-28 | Explicit DOCUMENT TABS strip; Undock (⧉ / double-click / Ctrl+Shift+U) opens owned floating window; Redock returns to tabs |
| I-015 | 2026-11-29 | Superseded — licensing UI removed with open-source release |
| I-016 | 2026-11-28 | Classic light theme + DataGrid spreadsheet register view |
| I-017 | 2026-11-29 | Superseded — licensing UI removed with open-source release |
| I-018 | 2026-11-28 | NumericUpDown fields (Slave ID, etc.) were too narrow; value text clipped by spinners |
| I-019 | 2026-11-28 | Traffic pane Start/Stop recording to logfile + Save snapshot |
| I-020 | 2026-11-28 | Serial data bits / parity / stop / handshake / RTS / DTR on document panel |

## Process

1. Log bugs/gaps here when discovered during development or review.
2. Move items to **Resolved** with date + short note when fixed.
3. Summarize meaningful closures in `progress.md`.
