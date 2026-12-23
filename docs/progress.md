# Progress

Living log of what landed. Newest entries at the top.

## 2026-12-23 — Release 1.1.1

### Delivered

- Product version is `1.1.1` in `Directory.Build.props`
- Changelog section for the help heading colors and contents-link crash fix
- GitHub Release assets: Windows installer plus `win-x64` and `linux-x64` single-file builds

---


## 2026-12-23 — Help headings follow the theme

### Delivered

- Help markdown headings and contents links use the active appearance colors, including Midnight and custom dark themes
- Clicking a contents heading or in-manual link jumps to that chapter and does not close the app

---


## 2026-12-23 — Release 1.1.0

### Delivered

- Product version is `1.1.0` in `Directory.Build.props`
- Changelog section for the merged help, installer, update check, funding link, TARA, and ship workflows
- GitHub Release assets: Windows installer plus `win-x64` and `linux-x64` single-file builds

---


## 2026-12-23 — TARA help description

### Delivered

- `docs/tara.md` now says Help → Contents and F1 open the embedded user manual

---


## 2026-12-23 — Installer and update check

### Delivered

- Windows installer (`scripts/build-installer.ps1`) installs per user and, when run again, replaces the previous copy in the same folder
- User data stays in the profile across an upgrade
- The app checks the latest GitHub release at startup and from **Help → Check for updates…**
- When a newer version exists, the status bar shows a clickable link to the installer download, or to the release page

---


## 2026-12-17 — User manual in Help

### Delivered

- **Help → Contents…** and **F1** open the user manual inside the app
- Chapter list with a filter, plus the full manual, rendered from the embedded `docs/user-manual.md` and its screenshots

---


## 2026-12-16 — Connect and Disconnect show the session state

### Delivered

- **Connect** is blue while the tab is disconnected, and **Disconnect** is faded
- After the session is up, **Disconnect** is blue and **Connect** fades
- Both buttons stay clickable

---


## 2026-12-16 — Connection time and run time

### Delivered

- The poll toolbar shows **Conn** (time since connect) and **Run** (time polling has been active) next to Tx, errors and the last response time
- Both clocks advance once a second while the tab is connected. Run pauses when polling stops and continues when it starts again
- Disconnect freezes the times. The next connect starts them from zero

---


## 2026-12-16 — Late replies from a paused server

### Delivered

- Modbus TCP skips a response whose transaction id is older than the request and keeps reading until the current reply arrives or the read times out
- Pausing the server in a debugger no longer leaves polling stuck on "expected transaction ID" errors. The connection stays open
- A transaction-id error that still surfaces says the server answered an older request

---


## 2026-12-16 — Watch a register value

### Delivered

- **Display → Watch value…**, cell properties (F2), or the grid right-click menu sets a value to watch
- When a successful read matches, polling pauses, the connection stays open, and a message names the address and value
- The watch stays armed and is saved in the workspace. **Read once** reports a match without starting the poll loop
- The watch is stored on the group head for 32-bit and 64-bit values

---


## 2026-12-16 — Midnight value text contrast

### Delivered

- Register values with no color rule use the theme text color
- The old default `#1A1A1A` no longer forces near-black digits on Midnight

---


## 2026-12-16 — Editable color themes

### Delivered

- **View → Appearance → Edit colors…** copies a built-in theme or updates one you already saved
- Each color is a hex value and the app repaints while the editor is open
- Custom themes are stored in `appearance.json` with the other appearance settings. Built-in themes stay unchanged
- **Delete theme** removes a saved theme. Appearance **Cancel** discards theme edits from that visit

---


## 2026-12-16 — Appearance: themes, fonts, classic and modern

### Delivered

- **View → Appearance…** sets color theme (Steel, Paper, Forest, High contrast, Midnight), classic or modern corners, interface and register fonts, and row density
- Choices apply immediately, persist in `%AppData%\ModbusMonitor\appearance.json`, and are not part of the workspace
- Cancel restores the look from when the dialog opened; Reset returns the steel classic defaults

---


## 2026-12-16 — Register format on the grid context menu

### Delivered

- Right-click a register cell → **Format** (same 16/32/64 choices as the Display menu)
- The click selects that cell first, so the format applies to the register under the pointer

---


## 2026-11-29 — Multi-word formats act as one register group

### Delivered

- 32-bit formats occupy 2 registers and 64-bit formats (including double) occupy 4
- The value is shown on the first address; the rest of the group stays blank
- Display → format, cell properties, and Write apply to the whole group

---


## 2026-11-29 — Closed I-033 / I-034

### Delivered

- **I-033** `Win32PlatformOptions.OverlayPopups` + DWM `DoNotRound` / Avalonia `Win32Properties` so Win11 cannot round menu and ComboBox popups
- **I-034** Review recordings: Time 240px (keeps `.fff`), Direction header, Connection 260px; sorting disabled so the glyph cannot clip headers

---


## 2026-11-29 — Manual retest campaign 3

### Outcome

- Retested 6 Untested cases after I-029 … I-032 fixes
- **4 Pass, 2 Fail**: M-001b (popups still rounded), M-008d (review columns still clipped)
- Logged I-033, I-034 in [issues.md](issues.md)

---


## 2026-11-29 — Closed I-029 … I-032

### Delivered

- **I-029** Square PopupRoot / menu / ComboBox popup borders
- **I-030** Drag-fill copies indexes before `Capture(null)` / `EndFillDrag`
- **I-031** Each simulator slave VM posts its own pattern ticks (background tabs keep animating)
- **I-032** Address-scan headers + “Illegal data address”; review column widths + filtered counts; Display→format works from Name cell and refreshes Value

---


## 2026-11-29 — Manual retest campaign (fixes + new features)

### Outcome

- Retested 15 Untested cases (I-021…I-028 fixes, drag-fill, line colours, multi-slave simulator, docked/floating workspace, recording viewer)
- **12 Pass, 3 Fail**: M-001b (menu/combo popups still rounded), M-005d (drag-fill never writes), M-006g (background slave tab stops animating)
- Logged I-029 … I-032 in [issues.md](issues.md)

---


## 2026-11-29 — Built-in recording viewer

### Delivered

- View → Review recordings… (also Review… on the traffic pane)
- Opens traffic `.log` / `.txt` and data `.csv` / `.xlsx` in a filterable table
- Last traffic / last data log shortcuts after a session has recorded

---


## 2026-11-29 — MSTest coverage for recent features

### Delivered

- PollEngine: FormattedValue vs value-name labels, highlight preserve on rebuild, WriteAsync
- Workspace: legacy JSON defaults docked; `isFloating` / `cellBackgrounds` already round-tripped
- Simulator: illegal-address write, full RX traffic payload, bind-conflict empty set
- Excel FormattedValue numeric cells; UInt32 write parse; line-color presets; fill indexes skip empty slots

---


## 2026-11-29 — Workspace restores docked vs floating tabs

### Delivered

- `.mmws` stores `isFloating` per document
- Open workspace re-creates floating windows for undocked tabs; docked tabs stay in the strip

---


## 2026-11-29 — Undocked windows sized to show all panes

### Delivered

- Floating poll documents open large enough for connection, poll definition, toolbar, and a usable register table, then clamp to the screen
- Undocked simulator slaves use the same 1240×980 / working-area fit as the simulator host window

---


## 2026-11-29 — Per-line register highlight colors

### Delivered

- Right-click the grid: **Color selected line(s)** (Shift-select multiple visual rows) or **Color this register**
- Presets Yellow / Green / Cyan / Pink / Orange / Lavender + Clear; also Display menu and Cell properties
- Stored in workspace (`cellBackgrounds`)

---


## 2026-11-29 — Excel-style drag-fill on the register grid

### Delivered

- Fill handle on the current Name / Value / Fmt cell; drag a rectangle to copy
- Value fill writes the source payload to each target address (requires connect); Name and format copy locally
- Layout math covered by MSTest (`RegisterGridLayout.FillIndexes`)

---


## 2026-11-29 — Multi-tab undockable simulator slaves

### Delivered

- Simulator window is a document MDI (tabs, ⧉ undock, redock, close) with one `ModbusSimulatorHost` per slave
- New tabs pick the next free TCP port; Start refuses overlapping TCP/UDP binds (`0.0.0.0` vs specific) and serial ports (including monitor `SerialPortGate`)
- Same unit ID on different endpoints is allowed

---


## 2026-11-29 — Fmt column header no longer clipped

### Delivered

- Widened the register-grid **Fmt** column (92 / min 76) so the header and abbreviations like `U32 BE↔` fit
- Hid unused DataGrid sort-glyph space that was clipping “Fmt” to “Fm”

---


## 2026-11-29 — Simulator window fits all panes on open

### Delivered

- Replaced the simulator `ScrollViewer` stack with a fill layout (connection + patterns + stretching register/graph tabs)
- On open, window grows toward 1240×980 then clamps to the screen working area so it stays fully on-screen
- Same treatment for the optional standalone simulator

---


## 2026-11-29 — Closed open issues I-021 … I-028

### Delivered

- **I-021** Window.KeyBindings + MenuItem.InputGesture so Ctrl+N / F6 / undock shortcuts fire and show gesture text
- **I-022** Show traffic TwoWay binding
- **I-023** Simulator pattern ticks seed from DataStore so Animate HR no longer wipes master writes
- **I-024** Square corners on TextBox / ComboBox / NumericUpDown and flyout presenters
- **I-025** Write… pre-fills formatted raw value, not value-name labels
- **I-026** DevTools moved to Ctrl+Shift+F12 (F12 stays chart)
- **I-027** Simulator rejects reads/writes past configured map size (IllegalDataAddress)
- **I-028** Wider Value column; full RX payload in traffic; Excel Value as number when parseable

---


## 2026-11-29 — Manual test campaign (full pass)

### Outcome

- Ran all 31 cases in [manual-tests.md](manual-tests.md) on Debug build (Windows, built-in simulator on TCP 502) plus win-x64 publish smoke
- **26 Pass, 5 Fail**: M-001b (rounded input corners), M-002a (Ctrl+N), M-003c (F6), M-004c (Show traffic), M-007d (writes lost while sim animates)
- Logged I-021 … I-028 in [issues.md](issues.md); pre-release checklist blocked on M-001b only (M-003/M-004a/b/M-006/M-008a pass)

---


## 2026-11-29 — Manual test document

### Delivered

- Added [docs/manual-tests.md](manual-tests.md) for UI/dogfood cases that MSTest cannot verify
- Linked from README; maintenance rules + pre-release checklist included

---


## 2026-11-29 — Classic steel-blue colour refresh

### Delivered

- Light industrial palette (steel blue chrome, blue grid headers, alternating rows)
- Kept square corners / classic desktop feel — not modern Fluent purple UI

---


## 2026-11-29 — Fix blank register grid while polling

### Delivered

- `PollEngine.Configure` no longer replaces cell instances when layout is unchanged (Connect was orphaning DataGrid VMs)
- Poll document rebinds VMs if cell references diverge
- Regression tests for stable cells across reconnect Configure

---


## 2026-11-29 — Simulator pattern via grid context menu

### Delivered

- Holding/Input grids: multi-select + right-click **Configure pattern…** / **Clear pattern**
- Dialog configures one register or a contiguous group (min–max of selection)
- Pattern column shows active kind per register

---


## 2026-11-29 — Open source (MIT); remove licensing

### Delivered

- Removed `ModbusMonitor.Licensing`, trial paywall, activate/deactivate UI, and license tests
- Added root `LICENSE` (MIT, Copyright 2026 Mark Richardson)
- Docs/help/about updated for open-source status

---


## 2026-11-29 — Independent simulator pattern rules

### Delivered

- Pattern engine applies **multiple independent rules** (own tick/jump state each)
- Simulator UI: add/remove rules; set table, address, count, kind, and params per rule
- Config persists `holdingPatterns` / `inputPatterns` lists (legacy single pattern migrated on load)

---


## 2026-11-28 — Integrated simulator + trending

### Delivered

- Slave simulator lives inside Modbus Monitor (**Functions → Slave simulator / F11**) — one distributeable for monitor and/or simulate
- Pattern engine: sine, sawtooth, triangle, square, random, ramp, ASCII, timed jump, etc. + live graph tab
- Monitor chart: pause/resume trending + configurable history depth

---


## 2026-11-28 — Formats, scaling, Excel log

### Delivered

- Display menu exposes full 16/32/64-bit format set (endian + byte-swap)
- Cell properties (F2): name, format, scale, offset; saved in `.mmws`
- Write-value encode covers remaining 32/64-bit formats
- Excel data logging (`.xlsx`) via ClosedXML; View → Start Excel logging

---


## 2026-11-28 — Modbus Slave Simulator app

### Delivered

- `ModbusMonitor.Simulator` Avalonia desktop app (TCP / UDP / serial RTU)
- `ModbusMonitor.Simulator.Core` — `ModbusSimulatorHost`, JSON config, datastore seeding
- `docs/simulator.md`; loopback tests refactored to shared host

---

## 2026-11-28 — Loopback integration tests (I-014)

### Delivered

- In-process NModbus TCP slave on loopback (`LoopbackModbusSlave`)
- MSTest coverage: holding read/write, coils, and `PollEngine` cell updates

---

## 2026-11-28 — Single-file publish (I-013)

### Delivered

- `scripts/publish.ps1` publishes self-contained single-file builds for `win-x64` and `linux-x64`
- `docs/publishing.md` documents the workflow; outputs under `artifacts/publish/`

---

## 2026-11-28 — Enron/Daniel mode (I-011)

### Delivered

- `RegisterAddressMode.EnronDaniel` on poll definitions
- Wire reads use Quantity×2 words; grid cells map with stride 2 (addresses still +1 per cell)
- Advanced poll options exposes the mode; enabling it prefers Float32 display

---

## 2026-11-28 — Help / export / print (I-010)

### Delivered

- Help → Contents (F1) shortcut reference window
- Help → About with assembly version
- File → Export register grid… (CSV) and Print register grid… (HTML + browser print)

---

## 2026-11-28 — Modbus/TCP Security (I-009)

### Delivered

- New `ConnectionType.TcpIpSecure` — MBAP over TLS 1.2/1.3 (`SslStream` + NModbus IP transport)
- Selecting TcpIpSecure defaults the port to **802**
- `AcceptInvalidCertificates` (default true) for typical industrial self-signed certs

---

## 2026-11-28 — Readable NumericUpDown widths

### Fixed

- Global `NumericUpDown` style sets explicit width/height so spinner buttons no longer crush the value text
- Connection + poll definition rows use a wrapping layout; **Display columns** (1–8) is labeled clearly next to Quantity

### Verify

Restart the app (close any running instance first), then confirm Slave ID / Address / Quantity / Display columns show their numbers.

---

## 2026-11-28 — Serial port mutex (I-012)

### Delivered

- `SerialPortGate` process-wide lock keyed by COM port name
- Serial connect fails clearly if another document already holds the port

---

## 2026-11-28 — Signed licenses (I-008)

### Delivered

- Offline HMAC license format `MM-1.{payload}.{signature}`
- `SignedLicenseValidator.Issue/TryValidate`; `MM-DEV-` remains for local testing
- Legacy unsigned `MM-PROD-…` keys rejected

---

## 2026-11-28 — Advanced function codes (I-006)

### Delivered

- Session APIs for mask write (FC16), read/write multiple (FC17), diagnostics (FC08), device ID (FC43)
- **Functions → Advanced functions…** dialog
- FC08/16/43 invoke via reflection when the NModbus build exposes them

---

## 2026-11-28 — Value names & conditional colors (I-005)

### Delivered

- Per-document value→name map and min/max color rules on `PollDefinition`
- Grid Value cells show resolved names and foreground colors
- **Display → Value names & colors…** editor

---

## 2026-11-28 — Real-time charting (I-004)

### Delivered

- Chart series buffers (max 12) with ring history
- **Functions → Real-time chart…** (F12): pick cells, apply selection, plot while polling

---

## 2026-11-28 — CSV data logging (I-003)

### Delivered

- `DataLogger` appends polled cell samples to CSV (timestamp, document, connection, slave, address, name, value, format)
- **View → Start data logging… / Stop data logging**
- Rows written on each document `SamplesUpdated` while logging is active

---

## 2026-11-28 — Slave scan (I-002)

### Delivered

- **Functions → Slave scan…** (Alt+S) probes a slave ID range on the active connection
- Reuses `ModbusScanner.ScanSlavesAsync` with live OK/Fail results

---

## 2026-11-28 — Address scan (I-001)

### Delivered

- `ModbusScanner.ScanAddressesAsync` probes each address on a live session
- **Functions → Address scan…** (Alt+A) dialog with live OK/Fail results
- Unit tests via `FakeModbusSession`

---

## 2026-11-28 — Address scan + slave scan

### Delivered

- **Functions → Address scan…** (Alt+A): probe inclusive address range on the active connection
- **Functions → Slave scan…** (Alt+S): probe slave ID range with a fixed address/function
- Results show OK/Fail, values (hex or bits), errors, and duration; polling pauses while the dialog is open
- Core `ModbusScanner` + MSTest coverage via fake session

---

## 2026-11-28 — Editable tab names

### Delivered

- Each document has a **Tab name** field; the tab strip shows that name plus connection subtitle
- Names persist via workspace `Title` / connection display name (no longer overwritten on every edit)

---

## 2026-11-28 — Always create first poll tab

### Fixed

- Expired trial no longer leaves the shell with **zero** tabs (and a dead **+** button)
- First document is always allowed; additional tabs still require an active trial/license
- Successful Activate creates a tab if none exist

---

## 2026-11-28 — Inline serial line settings

### Delivered

- Serial documents expose **data bits, parity, stop bits, handshake, RTS, DTR** on the connection panel (not only Advanced)
- Connection summary shows classic `8N1`-style mode for serial

---

## 2026-11-28 — Traffic recording to logfile

### Delivered

- Communication traffic pane: **Start recording…** / **Stop** / **Save snapshot…** / Clear
- Start recording picks a `.log` file and appends TX/RX/ERR lines until Stop
- Save snapshot dumps the current in-memory ring buffer without starting a session

---

## 2026-11-28 — License banner hide + dev deactivate

### Delivered

- Real license (`MM-…` but not `MM-DEV-…`) hides the activation banner
- Development keys (`MM-DEV-…`) keep a strip with **Deactivate** only
- Trial/expired still show key entry + Activate

---

## 2026-11-28 — Classic UI + spreadsheet grid + license entry

### Delivered

- Light classic chrome (flat borders, Segoe UI, blue accent) instead of dark Fluent styling
- Register values shown in a **DataGrid** with full grid lines (Addr / Name / Value / Fmt groups)
- License strip for trial/expired activation (later refined: hide when licensed)

### Verify

```bash
dotnet run --project src/ModbusMonitor.App
```

Confirm the yellow license strip accepts keys while trial is still active, and the register area looks like a spreadsheet.

---

## 2026-11-28 — Multi-column register grid

### Delivered

- Register view supports 1–8 side-by-side **Addr / Name / Value / Format** groups via **Display columns**
- Name column width reduced; layout fills down each group then across
- Removed redundant toolbar **+ New tab** (tab-strip **+** remains)

---

## 2026-11-28 — Dialog Cancel + less duplication

### Fixed

- **Cancel** now closes connection/poll dialogs (was a no-op because `DialogResult` stayed `false`)
- Advanced dialogs only show settings **not** already on the document panel

---

## 2026-11-28 — Inline connection settings

### Delivered

- Each poll document now shows a **CONNECTION** panel with transport (Ethernet/Serial), host/IP, port or COM/baud, and timeout
- **POLL DEFINITION** fields (slave ID, function, address, quantity, scan rate) sit on the same panel
- Advanced dialogs remain available via **More settings…** / **More poll options…**

### Verify

Open a tab — IP/port controls are visible above the register grid without opening a menu.

---

## 2026-11-28 — Clearer MDI tabs + undock

### Delivered

- Replaced ambiguous `TabControl` with a labeled **DOCUMENT TABS** strip
- Each tab shows short title + connection status; close (✕) and undock (⧉) actions
- **Undock** opens an owned floating window inside the app (double-click tab, toolbar, or Window menu)
- **Redock** returns a floating document to the tab strip; title-bar close also redocks
- Menu/toolbar commands target the **active** document (docked or floating)

### Verify

```bash
dotnet run --project src/ModbusMonitor.App
```

Open two tabs, undock one, confirm both poll sessions stay independent.

---

## 2026-11-28 — Initial scaffold

### Delivered

- Solution targeting **.NET 10**
- Avalonia 12 MVVM desktop app (Fluent2, dark industrial theme)
- Core library with NModbus transports:
  - Serial RTU / ASCII
  - Modbus TCP / UDP
  - RTU/ASCII over TCP / UDP
- Poll engine with configurable **scan rate** (periodic submits/reads)
- Tabbed MDI; **each window has its own connection**
- Read FC 01–04; write FC 05, 06, 15, 16
- Display formats: U16, S16, Hex, Binary, ASCII-Hex, Int32/UInt32/Float32 (endian variants), Int64/UInt64/Double (subset), Boolean
- Traffic pane
- Workspace save/open (`.mmws`)
- Trial license service (30-minute accumulated runtime) + activate UI
- MSTest coverage for formatter, workspace, license, poll cell setup
- Docs: README, architecture, progress, issues, features

### How to verify

```bash
dotnet test
dotnet run --project src/ModbusMonitor.App
```

Point a window at a Modbus slave (or simulator on `127.0.0.1:502`), set definition, Connect.

### Notes

- Dev license keys: prefix `MM-` (example `MM-DEV-TEST-KEY`)
- Trial state stored under local application data (`ModbusMonitor/license.json`)
