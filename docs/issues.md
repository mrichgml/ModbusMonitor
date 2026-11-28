# Issues & backlog

Track known gaps and follow-ups. Prefer linking PRs when closing items.

## Open

| ID | Severity | Area | Description |
|----|----------|------|-------------|
| — | — | — | Backlog clear (soft gaps closed: formats / scaling / Excel) |

## Resolved

| ID | Resolved | Notes |
|----|----------|-------|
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
| I-008 | 2026-11-28 | HMAC-signed `MM-1.` licenses + `SignedLicenseValidator.Issue` |
| I-012 | 2026-11-28 | SerialPortGate prevents two documents opening the same COM port |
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
