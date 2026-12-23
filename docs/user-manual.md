# Modbus Monitor — User Manual

Modbus Monitor is a Windows desktop Modbus **master** (client). On Windows, install it with `ModbusMonitor-Setup-<version>.exe`. A self-contained `ModbusMonitor.App.exe` is also published for a copy-and-run install, and Linux uses the single-file `ModbusMonitor.App`. It polls slaves over serial, TCP or UDP, shows their registers in a live grid, and logs and charts what it sees. A built-in **slave simulator** lets you try everything without real hardware.

Each tab in the app is an independent Modbus session with its own connection, slave ID and poll settings, so you can watch several devices or links side by side.

---

## Contents

1. [Getting started](#1-getting-started)
2. [The main window](#2-the-main-window)
3. [Connecting to a device](#3-connecting-to-a-device)
4. [Setting up a poll](#4-setting-up-a-poll)
5. [Working with the register grid](#5-working-with-the-register-grid)
6. [Writing values](#6-writing-values)
7. [Tabs and floating windows](#7-tabs-and-floating-windows)
8. [Communication traffic](#8-communication-traffic)
9. [Data logging and reviewing recordings](#9-data-logging-and-reviewing-recordings)
10. [Real-time chart](#10-real-time-chart)
11. [Scanning for addresses and slaves](#11-scanning-for-addresses-and-slaves)
12. [Advanced Modbus functions](#12-advanced-modbus-functions)
13. [Workspaces, export and print](#13-workspaces-export-and-print)
14. [The slave simulator](#14-the-slave-simulator)
15. [Keyboard shortcuts](#15-keyboard-shortcuts)
16. [Appearance](#16-appearance)
17. [Menu reference](#17-menu-reference)
18. [Troubleshooting](#18-troubleshooting)

---

## 1. Getting started

### Install

The Windows installer is `ModbusMonitor-Setup-<version>.exe`. It does not need a separate .NET install. It installs for the current user, under `%LocalAppData%\Programs\ModbusMonitor` unless you choose another folder, and adds a Start menu shortcut.

1. Run the setup program.
2. Accept the folder, or pick another one.
3. Finish, and optionally start Modbus Monitor.

Running a newer setup on a PC that already has Modbus Monitor installs over that copy. The setup reuses the previous folder, replaces the program files, and leaves workspaces, logs, appearance and the simulator config where they are. Those settings live in the user profile, not in the install folder.

You can also copy the self-contained `ModbusMonitor.App.exe` to any folder you can write to and run it. To update that copy, replace the file. The first start unpacks native libraries into a temporary cache and can take a few seconds.

### Updates

The app checks the latest GitHub release when it starts. If a newer version is published, the status bar shows a link such as **Version 1.1.0 is available**. Click it to open the installer download, or the release page when that release has no installer. **Help → Check for updates…** runs the same check and shows the result. A failed check stays quiet at startup.

### In-app help

Press **F1** (or **Help → Contents…**) to open this manual inside the app. The help window lists every chapter on the left. Type in the filter box to jump to a chapter. Contents entries and other in-manual links open that chapter. Heading and link colors follow the appearance theme, including Midnight. The same markdown and screenshots in `docs/` are embedded in the build.

If Windows SmartScreen says the app is unrecognized, choose **More info**, then **Run anyway**, when you trust the copy you were given.

### First launch

The app opens with one tab, **Poll 1**, set up for Modbus TCP to `127.0.0.1:502`, slave ID 1, reading 10 holding registers from address 0.

![Modbus Monitor on first launch](images/01-first-launch.png)

### Five-minute tour with the simulator

1. Press **F11** to open the **Slave Simulator**, then click **Start**. It listens on TCP port 502 as unit ID 1.
2. Back in the main window, click **Connect**. Polling starts straight away because **Auto poll** is ticked.
3. The grid fills with live values and the traffic pane shows each request (TX) and response (RX).

![Polling the simulator](images/02-polling.png)

---

## 2. The main window

From top to bottom:

| Area | What it does |
|------|--------------|
| **Menu bar** | File, Connection, Setup, Display, Functions, View, Window, Help — see the [menu reference](#16-menu-reference). |
| **Toolbar** | **Undock** floats the active tab in its own window; **Write…** writes to the selected register. |
| **Documents strip** | One entry per tab, showing its name, connection and slave ID. Use ⧉ to undock, ✕ to close, **+** for a new tab. |
| **Connection card** | Tab name, transport, address/port or serial settings, **Connect** / **Disconnect**, and the connection state (Disconnected, Polling, Connected (idle)). |
| **Poll definition card** | Slave ID, function, start address, quantity, display columns, scan rate and **Auto poll**. |
| **Poll toolbar** | **Start polling**, **Stop**, **Read once**, plus statistics: **Conn** (how long this connection has been open), **Run** (how long polling has been active), Tx (requests sent), Err (errors) and the last response time. |
| **Register grid** | Address, Name, Value and Fmt (format) for each register, split into 1–8 column groups. |
| **Communication traffic** | Live TX/RX log with recording, snapshot, review and clear buttons. Drag the bar above it to make it taller or shorter. |
| **Status bar** | Hints and status messages. |

---

## 3. Connecting to a device

### Choose a transport

Pick a **Transport** on the connection card:

![Transport options](images/03-transport-list.png)

| Transport | Use for |
|-----------|---------|
| `SerialRtu` | RS-232/RS-485 devices using Modbus RTU (the most common serial form). |
| `SerialAscii` | Serial devices using Modbus ASCII. |
| `TcpIp` | Modbus TCP — Ethernet devices, gateways, PLCs. Default port 502. |
| `UdpIp` | Modbus over UDP. |
| `RtuOverTcp` / `AsciiOverTcp` | RTU or ASCII frames tunnelled through a TCP socket (e.g. serial-to-Ethernet converters in transparent mode). |
| `RtuOverUdp` / `AsciiOverUdp` | As above, over UDP. |
| `TcpIpSecure` | Modbus/TCP Security (TLS). Usually port 802. |

### Network settings

For TCP and UDP transports, enter the **IP address / host**, **Port** and **Timeout (ms)**.

### Serial settings

For serial transports the card shows the **COM port**, **baud rate**, data bits, parity, stop bits, handshake and RTS/DTR. Each serial port can only be opened by one tab at a time; the app tells you if another tab already has it.

### Advanced connection settings

Click **Advanced…** on the connection card (or **Connection → Advanced connection…**, **F3**) for the connect timeout and the delay between polls.

![Advanced connection settings](images/22-advanced-connection.png)

### Connect and disconnect

Click **Connect**. With **Auto poll** ticked, polling starts as soon as the connection is up. The connection fields are greyed out while connected — click **Disconnect** to change them.

**Connect** is blue and **Disconnect** is faded while the tab is disconnected. Once the session is up, **Disconnect** turns blue and **Connect** fades. Both buttons stay clickable.

---

## 4. Setting up a poll

The **Poll definition** card controls what each poll reads:

| Field | Meaning |
|-------|---------|
| **Slave ID** | The unit ID of the device to talk to (1–247; 0 is broadcast). |
| **Function** | `ReadCoils` (FC01), `ReadDiscreteInputs` (FC02), `ReadHoldingRegisters` (FC03) or `ReadInputRegisters` (FC04). |
| **Address** | First register or coil to read (0-based protocol address unless PLC addressing is on — see below). |
| **Quantity** | How many registers or coils to read. You can change this while polling; the grid resizes immediately. |
| **Display columns** | How many column groups the grid uses (1–8). |
| **Scan rate (ms)** | Time between polls. |
| **Auto poll** | Start polling automatically on Connect. |

**Start polling** and **Stop** control continuous polling. **Read once** (**F6**, or **Setup → Read once**) sends a single request. The toolbar counts **Conn** from the moment the tab connects, and **Run** only while polling is active. Run pauses when you stop, and continues from that time when you start again. Disconnect leaves both times on screen; the next connect starts them over. A watch pauses polling when the watched value is read; the connection stays open. See [Watching a value](#watching-a-value).

### Advanced poll options

Click **Advanced…** on the poll card (or **Setup → Advanced poll options…**, **F8**):

![Advanced poll options](images/23-advanced-poll-options.png)

- **Default display format** — the format new cells start with.
- **Register address mode** — `Standard`, or **Enron/Daniel**, where each address is one 32-bit value (the app reads Quantity × 2 words).
- **Disable polling on error** — stop polling after a failed request instead of retrying.
- **Show PLC addresses (base 1)** — show addresses as 1-based PLC numbers rather than 0-based protocol addresses.

---

## 5. Working with the register grid

### Naming registers

Double-click a **Name** cell and type a name, or use **Cell properties** (F2). Names are saved with the workspace and appear in logs, exports and the chart.

### Display formats

Select a register (its Value or Name cell), then choose a format from **Display → 16-bit / 32-bit / 64-bit**, or right-click the cell and use **Format**:

![Display menu](images/06-display-menu.png)

| Group | Formats |
|-------|---------|
| 16-bit | Unsigned 16, Signed 16, Hex 16, Binary 16, ASCII / Hex |
| 32-bit | Int32, UInt32 and Float32 — each big-endian (BE) or little-endian (LE), with or without byte swap (↔) |
| 64-bit | Int64, UInt64 and Double — BE or LE |

32-bit formats use the selected register and the next one (2 registers). 64-bit formats, including double, use four registers. Those registers act as **one value**: the number is shown on the first address, the following addresses in the group stay blank, and changing the format or writing a value applies to the whole group. The **Fmt** column shows the format on the first address (e.g. `U16`, `Hex`, `F64 BE`).

### Cell properties (F2)

Select a register and press **F2** (or **Display → Cell properties…**):

![Cell properties](images/07-cell-properties.png)

- **Name** and **Display format**.
- **Scale** and **Offset** — the value shown is *raw × scale + offset*. For example, scale `0.01` turns a raw `17653` into `176.53`.
- **Line color** — highlight the register's line (see below).
- **Watch value** — see below.

### Watching a value

Set a watch when you want polling to stop on a particular reading (a debug code, a fault value, a coil turning on).

1. Select the register.
2. Choose **Display → Watch value…**, right-click the cell and choose **Watch value…**, or type the value in **Cell properties** (F2).
3. Enter the value the way it appears in the **Value** column. `1`, `1.0` and `1.00` match the same number. Hex `2A` matches `002A`. For a coil, `1`, `0`, `true` and `false` all work. Leave the box empty, or choose **Clear watch**, to remove it.

On the next successful read that matches, polling pauses and a message names the address and the value. The connection stays open, and the watch stays set, so **Start polling** will pause again if the value is still there. **Read once** reports a match and does not start the poll loop. Watches are saved in the workspace. On a 32-bit or 64-bit group the watch belongs to the first address, the one that shows the value.

### Copying with the fill handle

When a cell is selected, a small square appears at its bottom-right corner. Drag it down or across to copy the cell into neighbouring registers, like Excel's fill handle:

![Drag-fill in progress](images/08-drag-fill.png)

- Dragging a **Value** cell **writes** that value to every target register on the device.
- Dragging a **Name** or **Fmt** cell copies the name or format locally (nothing is sent to the device).

### Line and register colours

Right-click the grid to colour rows:

![Line colour menu](images/09-line-colour-menu.png)

- **Color selected line(s)** tints whole visual lines across every column group. Shift-select to colour several lines at once.
- **Color this register** tints just one register.
- **Clear** removes the colour.

The same choices are under **Display → Line color**. Colours are saved in the workspace.

### Value names and conditional colours

**Display → Value names & colors…** sets rules for the whole tab:

![Value names and colours](images/11-value-names-colours.png)

- **Value names** — one per line as `value=Name`, e.g. `0=Off`. Matching values show the name instead of the number.
- **Conditional colors** — one per line as `min:max:#RRGGBB`; use `*` for an open bound (e.g. `1000:*:#1565C0` colours anything 1000 or above). The first matching rule wins.

---

## 6. Writing values

Select a register's Value cell and click **Write…** on the toolbar (or **Functions → Write selected value…**). The box is pre-filled with the current raw value; enter the new value in the cell's display format and click **Write**.

![Write value](images/10-write-value.png)

The app sends FC06/FC16 for registers or FC05/FC15 for coils, then reads the tab once to refresh the grid. To write the same value to several registers, use the [fill handle](#copying-with-the-fill-handle).

---

## 7. Tabs and floating windows

- **New tab:** **+** in the documents strip, **Ctrl+N**, or **File → New poll tab**. Each tab has its own connection and poll settings.
- **Close tab:** ✕ on the tab, **Ctrl+W**, or **File → Close document**. Closing every tab leaves an empty documents area; click **+** to start again.
- **Undock:** **Undock** on the toolbar, ⧉ on the tab, **Ctrl+Shift+U**, or **Window → Undock to floating window**. The tab opens in its own window and keeps polling — useful on a second monitor.
- **Redock:** **Redock to tabs** in the floating window, **Ctrl+Shift+D**, or **Window → Redock floating window**.

![A floating document window](images/04-floating-document.png)

Workspaces remember which tabs were floating and reopen them that way.

---

## 8. Communication traffic

The traffic pane at the bottom lists every request (TX) and response (RX) with a timestamp, the tab name, the function, slave, address and quantity, and the returned data or error. Newest entries are at the top.

- **Show or hide:** **View → Show traffic**.
- **Resize:** drag the bar above the pane. It can take up to about 38% of the window, so the poll card and part of the grid always stay visible.
- **Record to file:** **Start recording…** writes a tab-separated `.log` file as traffic arrives; **Stop** ends it. The header shows the file being recorded.
- **Save snapshot…** saves what is currently in the pane.
- **Review…** opens the [recording viewer](#reviewing-recordings).
- **Clear** empties the pane (it doesn't affect recordings).

![Traffic pane while recording](images/05-traffic-recording.png)

---

## 9. Data logging and reviewing recordings

The **View** menu holds the traffic recording and data logging commands:

![View menu](images/12-view-menu.png)

### Data logging

- **Start data logging…** writes a CSV row for every register on every poll: timestamp, tab, connection, slave ID, address, name, value and format.
- **Start Excel logging…** writes the same samples to an `.xlsx` workbook.
- **Stop data logging** closes the file.

### Reviewing recordings

**View → Review recordings…** (or **Review…** in the traffic pane) opens a viewer for traffic logs and data logs:

![Review recordings](images/18-review-recordings.png)

- **Last traffic** / **Last data log** open the most recent recording; **Open…** picks any file; **Reload** re-reads it.
- **Filter** shows only rows containing the text you type (e.g. `TX`, or a register name). The status line shows how many rows match, e.g. "25 of 50 rows".

---

## 10. Real-time chart

Press **F12** (or **Functions → Real-time chart…**) while polling:

![Data trend chart](images/14-trend-chart.png)

1. Tick up to 12 registers in **Trend series** (named registers show their names).
2. Click **Apply selection**. Each poll adds a point.
3. **Pause / resume** freezes the display without stopping polling; **Clear** starts the history again.
4. **History points** sets how many samples to keep — click **Apply history depth** after changing it.

---

## 11. Scanning for addresses and slaves

These tools use the active tab's connection, so connect first. Both are on the **Functions** menu:

![Functions menu](images/13-functions-menu.png)

### Address scan (Alt+A)

Reads each address in a range one at a time and reports which ones answer. Use it to map an unfamiliar device.

![Address scan](images/15-address-scan.png)

Set the slave ID, function, start and end address and quantity per read, then click **Start**. Addresses the device doesn't have show **Fail** with *Illegal data address*.

### Slave scan (Alt+S)

Tries a range of slave IDs to find which ones respond — useful on an RS-485 bus with unknown unit IDs.

![Slave scan](images/16-slave-scan.png)

Each ID that doesn't answer has to time out (a few seconds each), so scan small ranges or shorten the timeout.

---

## 12. Advanced Modbus functions

**Functions → Advanced functions…** covers the less common function codes:

![Advanced Modbus functions](images/17-advanced-functions.png)

| Section | Function |
|---------|----------|
| **FC16 Mask write register** | Modbus function 22 (0x16): changes bits in one register using an AND mask and an OR mask (hex). |
| **FC17 Read/write multiple registers** | Modbus function 23 (0x17): writes a list of values and reads a block back in one transaction. Enter write values comma-separated, e.g. `1,2,3`. |
| **FC08 Diagnostics / FC43 Device ID** | Sends a diagnostics sub-function with data, or reads the device identification. |

The section headings use hexadecimal function codes. Support depends on the device.

---

## 13. Workspaces, export and print

![File menu](images/24-file-menu.png)

### Workspaces

**File → Save workspace…** saves every tab to a `.mmws` file: connection, poll definition, cell names, formats, scale/offset, watches, value names and colours, line colours, and whether each tab was docked or floating. **File → Open workspace…** restores it.

### Export and print

- **File → Export register grid…** saves the active tab's grid as CSV (address, name, value, format).
- **File → Print register grid…** (**Ctrl+P**) opens a printable HTML table in your web browser and shows the print dialog.

---

## 14. The slave simulator

Press **F11** (or **Functions → Slave simulator…**) to open a built-in Modbus slave. It's useful for testing, training and demos.

![Slave simulator](images/19-simulator.png)

### Setting up a slave

1. Choose **Transport** (TCP, UDP or serial RTU), **Unit ID** and **Listen / port**. `0.0.0.0` listens on all network interfaces.
2. Set table **Sizes** — holding registers (HR), input registers (IR), coils and discrete inputs (DI) — and click **Apply sizes**.
3. Click **Start**. The status bar shows the address and port it's listening on. Reads beyond a table's size return *Illegal data address*.

You can edit values directly in the **Holding**, **Input**, **Coils** and **DI** grids. **Push values** sends edits to the running slave immediately. **Save config** stores the setup in `%LocalAppData%\ModbusMonitor\Simulator\simulator-config.json`.

### Several slaves at once

Click **+** (or **+ New slave**) to add another slave tab. New tabs get the next free TCP port (503, 504…). Each tab runs its own slave, and all running slaves keep animating even when their tab isn't selected. You can't start two tabs on the same address and port (or the same serial port). Tabs can be undocked and redocked like monitor tabs.

### Animated values (patterns)

Patterns make registers change on their own so you have something to watch:

1. In the **Holding** or **Input** grid, select one row, or Shift-select a range.
2. Right-click → **Configure pattern…**.
3. Choose a **Kind** and its settings, then click **OK**.

![Configure pattern](images/20-sim-configure-pattern.png)

Available kinds: Constant, Random, Increment, Decrement, Ramp, Sine, Sawtooth, Triangle, Square, Ascii, AddressMirror, BitWalk, RandomWalk, Float32Sine and TimedJump. Selecting several rows makes a single group rule.

- The **Pattern** column shows each register's rule, and **Value patterns** lists all the rules.
- **Tick ms** sets the update rate. **Animate HR** / **Animate IR** turn animation on or off per table.
- **Apply once** advances patterns by one step; **Reset engines** restarts them.
- To remove a rule, select its rows and right-click → **Clear pattern**, or select it in the list and click **Remove selected rule**.
- Values written by a master to registers without a pattern are kept while animation runs.

The **Graph** tab plots a range of registers so you can see the patterns over time:

![Simulator graph](images/21-sim-graph.png)

---

## 15. Keyboard shortcuts

| Key | Action |
|-----|--------|
| **F1** | Help (this manual) |
| **F2** | Cell properties |
| **F3** | Advanced connection |
| **F6** | Read once |
| **F8** | Advanced poll options |
| **F11** | Slave simulator |
| **F12** | Real-time chart |
| **Ctrl+N** | New poll tab |
| **Ctrl+W** | Close tab |
| **Ctrl+P** | Print register grid |
| **Ctrl+Shift+U** | Undock active tab |
| **Ctrl+Shift+D** | Redock floating tab |
| **Alt+A** | Address scan |
| **Alt+S** | Slave scan |

---

## 16. Appearance

**View → Appearance…** changes how the app looks. The choice is saved for the current user (`%AppData%\ModbusMonitor\appearance.json` on Windows) and is applied the next time the app starts. It is not stored in the workspace file, so every workspace opens with the same look.

Changes apply as you make them. **OK** keeps them, including themes you created or recolored. **Cancel** (or closing the window) restores the look from when the window opened and discards theme edits made in that visit. **Reset** returns the built-in steel classic look and leaves your saved themes in the list.

| Setting | What it changes |
|---------|-----------------|
| Style | **Classic** keeps square corners. **Modern** rounds windows, buttons, tabs and menus. |
| Color theme | Steel (default), Paper, Forest, High contrast, or Midnight. Midnight uses dark window chrome. **Edit colors…** saves a copy you can recolor and name. **Delete theme** removes one of those copies. |
| Interface font and size | Menus, labels and dialogs. Size is 10–22. |
| Register font and size | The register grid. Size is 10–22. |
| Register row density | Compact, Normal or Comfortable row height. |

---

## 17. Menu reference

| Menu | Commands |
|------|----------|
| **File** | New poll tab · Undock / Redock active document · Close document · Save / Open workspace · Export register grid · Print register grid · Exit |
| **Connection** | Advanced connection… · Connect · Disconnect |
| **Setup** | Advanced poll options… · Read once |
| **Display** | 16-bit / 32-bit / 64-bit formats · Cell properties… · Watch value… · Clear watch · Line color · Value names & colors… |
| **Functions** | Write selected value… · Address scan… · Slave scan… · Real-time chart… · Advanced functions… · Slave simulator… |
| **View** | Show traffic · Start / Stop traffic recording · Save traffic snapshot · Start data logging / Start Excel logging / Stop data logging · Review recordings… · Appearance… |
| **Window** | New poll tab · Undock to floating window · Redock floating window |
| **Help** | Contents… · Check for updates… · About ModbusMonitor… |

---

## 18. Troubleshooting

| Symptom | Things to check |
|---------|-----------------|
| Grid stays on "—" | Is the tab connected and polling (Tx count rising)? Check the traffic pane for errors. |
| Every request times out | Wrong IP/port or COM settings, wrong **Slave ID**, or the device is off. For serial, check baud, parity and wiring. Try **Slave scan**. A paused debugger on the server also times out until you continue it. |
| *Response was not of expected transaction ID* | The server answered an older request, usually after it was paused in a debugger and then continued. Polling skips those late replies and uses the current one. The connection stays open. |
| *Illegal data address* | The device doesn't have that register, or the read runs past the end of its map. Check **Address** + **Quantity**, and whether the device documents 1-based (PLC) addresses — tick **Show PLC addresses** or subtract 1. |
| *Illegal function* | The device doesn't support that function code — e.g. try input registers (FC04) instead of holding registers (FC03). |
| 32-bit values look wrong | Try the other byte/word orders (BE/LE, ↔), or **Enron/Daniel** mode if the device uses one address per 32-bit value. |
| Can't open a COM port | Another tab (or another program) has it open. |
| Simulator won't start on port 502 | Another slave tab or another program is already listening on that port. Choose a free port; extra slave tabs default to 503, 504 and so on. |
| Need to share a problem | Record traffic (**View → Start traffic recording…**), reproduce the issue, then send the `.log` file. |

---

Modbus Monitor is open source under the MIT License. See [LICENSE](../LICENSE).
