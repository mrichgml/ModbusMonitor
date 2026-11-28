# Issues & backlog

Track known gaps and follow-ups. Prefer linking PRs when closing items.

## Open

| ID | Severity | Area | Description |
|----|----------|------|-------------|
| I-006 | Medium | Feature | Mask write (FC22), read/write multiple (FC23), diagnostics (FC08), device ID (FC43) |
| I-008 | Medium | Licensing | Replace `MM-` placeholder with signed license / purchase flow |
| I-009 | Low | Transport | Modbus/TCP Security (TLS, port 802) |
| I-010 | Low | UX | Context help (F1), print/export grid |
| I-011 | Low | UX | Enron/Daniel 32-bit register mode |
| I-012 | Medium | Reliability | Connection share option when multiple windows use same serial port (mutex) |
| I-013 | Low | Packaging | Publish single-file self-contained builds for win-x64 / linux-x64 |
| I-014 | Low | Tests | Integration tests against a loopback Modbus slave |

## Resolved

| ID | Resolved | Notes |
|----|----------|-------|
| I-001 | 2026-11-28 | Address scan (Alt+A) — probe address range, OK/fail + values |
| I-002 | 2026-11-28 | Slave scan (Alt+S) — probe slave ID range on current connection |
| I-003 | 2026-11-28 | CSV data logging of polled register samples (View → Start data logging) |
| I-004 | 2026-11-28 | Real-time chart (up to 12 series) via Functions → Real-time chart |
| I-005 | 2026-11-28 | Value names + conditional colors (Display → Value names & colors) |
| I-007 | 2026-11-28 | Explicit DOCUMENT TABS strip; Undock (⧉ / double-click / Ctrl+Shift+U) opens owned floating window; Redock returns to tabs |
| I-015 | 2026-11-28 | License key entry available during trial/expired (not only when blocking) |
| I-016 | 2026-11-28 | Classic light theme + DataGrid spreadsheet register view |
| I-017 | 2026-11-28 | Real license hides activate banner; `MM-DEV-` keys show Deactivate |
| I-018 | 2026-11-28 | NumericUpDown fields (Slave ID, etc.) were too narrow; value text clipped by spinners |
| I-019 | 2026-11-28 | Traffic pane Start/Stop recording to logfile + Save snapshot |
| I-020 | 2026-11-28 | Serial data bits / parity / stop / handshake / RTS / DTR on document panel |

## Process

1. Log bugs/gaps here when discovered during development or review.
2. Move items to **Resolved** with date + short note when fixed.
3. Summarize meaningful closures in `progress.md`.
