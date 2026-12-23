# Manual tests

Tests that **cannot** (or should not) be fully verified by automated MSTest runs — UI layout, visual chrome, interactive dialogs, real device/simulator dogfooding, and publish smoke.

Automated coverage lives in `tests/ModbusMonitor.Tests`. Prefer adding MSTest when a check becomes deterministic; keep this file for the rest.

## How to run

```bash
dotnet run --project src/ModbusMonitor.App
```

Optional: start the built-in simulator (**F11**) on TCP **502**, unit ID **1**, then poll `127.0.0.1:502` from a document tab.

## How to maintain

1. When you add a UI feature or fix a visual/interaction bug, add or update a row here.
2. Mark **Last OK** with the date (YYYY-MM-DD) when someone passes the case.
3. If a case becomes automatable, move it to MSTest and mark the row **Automated** (or delete it).
4. Failures: note briefly in **Notes**, and log a backlog item in [issues.md](issues.md) if needed.
5. Summarize meaningful manual-test campaigns in [progress.md](progress.md).

### Status legend

| Status | Meaning |
|--------|---------|
| Untested | Not run on current build |
| Pass | Last OK date is current enough for release confidence |
| Fail | Reproducible failure — fix before release |
| Automated | Covered by MSTest; kept only as a pointer |

---

## M-001 — Shell & chrome

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-001a | App launches | `dotnet run --project src/ModbusMonitor.App` | Main window opens; one poll tab; no license strip | Pass | 2026-11-29 | MIT / no paywall |
| M-001b | Colour scheme | Glance at chrome, tabs, grid headers, status bar; open a menu and a ComboBox | Steel-blue classic look; not flat grey mono; **square** corners including menus/ComboBox lists | Untested | | Retest: I-033 OverlayPopups + DWM DoNotRound |
| M-001c | Help / About | Help → Contents (F1); pick a chapter; filter the list; Help → About | Help shows the embedded user manual (chapter list, chapter text, screenshots). Filter narrows topics. About shows version + MIT | Pass | 2026-12-17 | Contents opens the manual. Chapter 14 shows the simulator screenshot. Filter "simulator" narrows the list. About was not rechecked in this pass |
| M-001i | Help heading colors | View → Appearance → Midnight, then F1. Repeat with a custom dark theme. Also check Steel | Chapter headings and contents links stay readable on the help background and follow the theme accent. They are not dark blue on a dark background | Untested | | Markdown.Avalonia defaults were dark on dark |
| M-001j | Help heading click | F1 on Full manual; click **11. Scanning for addresses and slaves** in Contents; also click an in-chapter link such as Watching a value | Help stays open and shows that chapter or subsection. The app does not exit | Untested | | 1.1.0 crashed with Win32Exception starting `#11-scanning-for-addresses-and-slaves` |
| M-001g | Update check | Help → Check for updates… | Dialog says this copy is up to date, or names a newer version and offers a link. A newer version also shows a status-bar link | Pass | 2026-12-23 | Live check against GitHub v1.0.0 said this copy is up to date and showed no status-bar link. A newer-release test document showed the status-bar link and Download the installer, which opened the installer URL |
| M-001h | Installer upgrade | Install setup A, then run a newer setup B | B reuses the folder from A, replaces the program, and previous workspaces and simulator config are still there | Pass | 2026-12-23 | Silent install and upgrade under Wine: same folder, stub exe replaced, simulator config left in place, DisplayVersion updated. Installer pages on a real Windows desktop were not clicked through |
| M-001d | Appearance | View → Appearance…; switch to Midnight + Modern; change both fonts and density; Cancel; open again and choose Paper + Classic; OK; restart | Live update of colors, corners, fonts and row height. Cancel restores the previous look. OK survives a restart. Reset returns steel classic. Workspace file is unchanged | Untested | | Settings file: `%AppData%\ModbusMonitor\appearance.json` |
| M-001f | Midnight value text | View → Appearance → Midnight; poll a grid that shows zeros and non-zero values | Value digits match the other columns and stay readable on the dark rows. A conditional color still overrides that | Untested | | Default value color was `#1A1A1A` |
| M-001e | Custom theme | View → Appearance…; Edit colors on Steel; rename it; change Window and Accent; save; OK; restart. Then edit that theme, Cancel the editor, and Delete it | Colors follow the hex values while editing. The new theme is in the list after restart. Editor Cancel keeps the saved theme. Delete removes only that theme. Built-in Steel is unchanged. Appearance Cancel discards a theme created in that visit | Untested | | |

## M-002 — Documents & MDI

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-002a | New tab | Ctrl+N / + | Second tab; independent connection fields | Pass | 2026-11-29 | Ctrl+N works from card and grid; Ctrl+W also OK |
| M-002b | Undock / redock | Undock; move floating window; Redock | Same session; values continue; floating window sized so poll definition + table are visible | Pass | 2026-11-29 | Opens sized with card + table visible; session keeps polling |
| M-002c | Close tab | Close until none; + New | Empty state then new tab works | Pass | 2026-11-29 | Empty state OK. Cosmetic: new tab after workspace load named "Poll 4" |

## M-003 — Connection & polling (UI)

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-003a | TCP poll vs simulator | F11 Start sim :502; Connect TcpIp `127.0.0.1:502`; poll | Traffic log shows TX/RX; **grid cells update** (not stuck on —) | Pass | 2026-11-29 | |
| M-003b | Reconnect | Disconnect → Connect again | Grid still updates after reconnect | Pass | 2026-11-29 | |
| M-003c | Read once | F6 with connection up | One poll; cells refresh | Pass | 2026-11-29 | F6 → one FC03 (Tx +1) |
| M-003d | Quantity change | Change quantity while connected | Grid row count matches; values continue | Pass | 2026-11-29 | Qty 10→20 while polling; FC03 qty=20, 20 cells |
| M-003e | Paused server | Connect and poll a server you can pause in a debugger. Pause it for several seconds, then continue | While paused, polls time out. After continue, the grid updates again. Traffic does not fill with "expected transaction ID" errors, and the tab stays connected | Untested | | |
| M-003f | Connection and run time | Connect and wait. Start polling, wait, Stop, wait, Start again. Disconnect, then connect again | Conn counts from connect, including while polling is stopped. Run counts only while polling and continues after Stop/Start. Disconnect leaves the times on screen. The next connect shows 00:00:00 for both. Hover the statistics line for the legend | Untested | | |
| M-003g | Connect / Disconnect emphasis | Look at the connection card, click Connect, then Disconnect | While disconnected, Connect is blue and Disconnect is faded. While connected, Disconnect is blue and Connect is faded. Both buttons can still be clicked | Untested | | |

## M-004 — Traffic log

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-004a | Vertical resize | Drag grip above traffic pane as far up as possible | Poll definition card, toolbar, and ≥ ~140px of register table stay visible; traffic capped (~38% of content) | Pass | 2026-11-29 | Stops ~38%; card, toolbar and table stay visible. Grip is only 6 px — hard to hit |
| M-004b | Dense lines | Poll so log fills | No blank gap rows; messages stay single-line | Pass | 2026-11-29 | |
| M-004c | Hide traffic | View → Show traffic off/on | Pane collapses/restores without layout break | Pass | 2026-11-29 | |
| M-004d | Recording | Start recording → poll → Stop; open file | File has tab-separated lines, no mid-message newlines | Pass | 2026-11-29 | Tab-separated, 1 line/message. I-028: RX now logs full payload (re-spot-check optional) |

## M-005 — Display & cells

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-005a | Cell properties | Select cell; F2; set name, format, scale, offset | Display updates; survives workspace save/load | Pass | 2026-11-29 | Name/S16/scale 10/offset 5 survive workspace round-trip |
| M-005b | Format menu | Display → 16/32/64 formats (also with Name cell focused) | Selected cells reformat; **Fmt** header fully visible | Pass | 2026-11-29 | Hex applied with Name cell focused; value refreshed at once |
| M-005g | Format from right-click | Right-click a Value or Name cell → Format → Hex 16 | That register’s Fmt becomes Hex; value updates | Untested | | |
| M-005h | Watch value | Poll against the simulator. Set a watch on a register to its current value (Display → Watch value…, F2, or right-click). Start polling. Clear the watch and set one that is not the current value. Save and reopen the workspace | A match pauses polling, shows a message with the address and value, and leaves the connection up. The toolbar says polling is paused. Start polling again and it pauses again while the value is still there. A miss keeps polling. Read once on a match notifies and does not start the loop. The watch is restored from the workspace. Clear watch removes it | Untested | | |
| M-005f | Multi-register group | Set a value cell to Double (F64); look at the next 3 addresses | One value on the first address; the next three are blank; format or Write on any of the four changes the whole group | Untested | | |
| M-005d | Drag-fill | Select a Value; drag the square at the cell corner down/across | Target registers get the same value (writes); Name/Fmt fill copies locally | Pass | 2026-11-29 | Value fill wrote 4321 to HR2–3 on slave; Fmt fill copied Hex. Name fill not separately tried |
| M-005c | Value names / colors | Display → Value names & colors | Labels/colours apply in grid | Pass | 2026-11-29 | Applies to whole tab (per poll definition) |
| M-005e | Line highlight | Right-click grid → Color selected line(s); Shift-select several rows | Whole visual lines tint; Color this register tints one group; Clear removes; survives workspace save | Pass | 2026-11-29 | Line tint spans all groups; per-register tint; Clear; restored from .mmws |

## M-006 — Slave simulator patterns

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-006a | Open simulator | F11 | Window opens; default port **502**; tick default **500** ms; connection, patterns, and register tabs all visible without scrolling | Pass | 2026-11-29 | |
| M-006b | Single register pattern | Holding: select one row → right-click → Configure pattern… → Increment → OK | Pattern column shows kind; value animates when sim running + Animate HR | Pass | 2026-11-29 | |
| M-006c | Group pattern | Shift-select several contiguous rows → Configure → Sine → OK | One rule spanning min–max; all selected animate | Pass | 2026-11-29 | Tested HR2–6 Sine: single rule |
| M-006d | Independent rules | HR0 Increment; HR1 Random | Each address behaves differently | Pass | 2026-11-29 | |
| M-006e | Clear pattern | Select covered rows → Clear pattern | Pattern column —; values stop animating for that span | Pass | 2026-11-29 | |
| M-006f | Simulator graph | Graph tab; rebuild series | Traces move with pattern ticks | Pass | 2026-11-29 | |
| M-006g | Multi-slave tabs | F11; + new slave; start both; undock one | Second tab gets next TCP port (503); both listen; undock/redock keeps session. Starting a tab on the same bind as a running tab is blocked | Pass | 2026-11-29 | Background Slave 1 keeps animating while Slave 2 selected; undock/redock OK |

## M-007 — Monitor chart & tools

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-007a | Trend chart | F12 while polling | Series update; pause/resume works | Pass | 2026-11-29 | No DevTools prompt on F12 |
| M-007b | Address scan | Alt+A against simulator | Results list OK/fail; illegal address wording | Pass | 2026-11-29 | HR 100–105 "Illegal data address"; headers readable |
| M-007c | Slave scan | Alt+S | Finds unit ID | Pass | 2026-11-29 | Finds ID 1; ~4 s per absent ID |
| M-007d | Write value | Write… to a holding; confirm in sim grid | Value appears on slave | Pass | 2026-11-29 | Write to HR1 kept while Animate HR on; prefill shows raw value |

## M-008 — Workspace & export

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-008a | Workspace round-trip | Save `.mmws`; restart; Open | Tabs, connection, cell names/formats restore; **undocked tabs reopen floating** | Pass | 2026-11-29 | Floating Poll 1 reopens floating with line colours; docked tab docked |
| M-008b | Export / print | File → Export; File → Print | CSV sensible; browser print view opens | Pass | 2026-11-29 | CSV OK; print HTML opens in browser with auto print |
| M-008c | CSV / Excel log | View → Start data/Excel logging; poll; stop | File grows with samples | Pass | 2026-11-29 | CSV + Excel grow; stop works. I-028: Excel numeric Value covered by MSTest |
| M-008d | Review recordings | Record traffic + data log; View → Review recordings | Traffic grid shows TX/RX; Last data log shows samples; filter hides rows; **Direction/Time/Connection fully readable** (ms visible); status shows filtered count | Untested | | Retest: I-034 wider columns + sort off |

## M-009 — Publish smoke

| ID | Case | Steps | Expect | Status | Last OK | Notes |
|----|------|-------|--------|--------|---------|-------|
| M-009a | win-x64 single-file | `./scripts/publish.ps1`; run published exe | App starts; connect to local sim | Pass | 2026-11-29 | 50.5 MB exe; connects to local sim |

---

## Suggested pre-release pass

Minimum before tagging a release:

1. M-001a, M-001b  
2. M-002a, M-003a, M-003b, M-003c  
3. M-004a, M-004b, M-004c  
4. M-006a, M-006b, M-006d  
5. M-007a, M-007b, M-007d  
6. M-008a  

Record the campaign date and outcome in [progress.md](progress.md).
