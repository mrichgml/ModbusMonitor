# Modbus Slave Simulator

Built into **Modbus Monitor** — one distributeable that can **monitor**, **simulate**, or **both**.

## Run (integrated)

```bash
dotnet run --project src/ModbusMonitor.App
```

Then **Functions → Slave simulator…** (F11). Default TCP listen port **502**. The window is a tabbed MDI: **+** adds another independent slave (next free TCP port). Undock (⧉ / double-click) floats a slave like a monitor document. **Start** is refused if that tab’s TCP/UDP bind (address+port, including `0.0.0.0`) or serial port is already used by another running slave tab or a monitor serial session. Same unit ID on *different* ports is allowed.

Optional standalone entry still builds:

```bash
dotnet run --project src/ModbusMonitor.Simulator
```

## Capabilities

| Setting | Notes |
|---------|--------|
| Transport | Modbus **TCP**, **UDP**, or **serial RTU** (NModbus slave network) |
| Listen address / port | TCP/UDP bind address (`0.0.0.0` = all interfaces). Port `0` picks an ephemeral port (TCP). Default **502** (Modbus standard; may need elevation on some systems). |
| Multiple slaves | Tab strip + undockable windows; each tab has its own `ModbusSimulatorHost` |
| Unit / slave ID | Per tab (0–247). Duplicate IDs are OK when listen endpoints differ |
| Data tables | Holding registers, input registers, coils, discrete inputs — editable grids with configurable counts |
| Pattern rules | Select one or more Holding/Input rows → **right-click → Configure pattern…**. One row = single register; multi-select = group (min–max). Pattern column shows active kind |
| Start / Stop | Background listener via NModbus `ListenAsync` |
| Config file | `%LocalAppData%/ModbusMonitor/Simulator/simulator-config.json` — use **Save config** in the UI |

## Testing with Modbus Monitor

1. Start the simulator (**Start**).
2. In Modbus Monitor, open a poll tab → **CONNECTION** → `TcpIp`, host `127.0.0.1`, port shown in the simulator status line.
3. Match **Slave ID** to the simulator **Unit ID**.
4. Read holding registers (FC 3), coils (FC 1), etc.

Manual UI checks (patterns via right-click, grid updates, traffic pane): see [manual-tests.md](manual-tests.md) (M-003, M-006).

While the simulator is running, master writes update the in-memory datastore; the UI refreshes periodically. Use **Push values to slave** after bulk grid edits to apply them immediately.

## Projects

- `src/ModbusMonitor.Simulator.Core` — `SimulatorConfig`, `ModbusSimulatorHost`, JSON config store
- `src/ModbusMonitor.Simulator` — Avalonia UI

Integration tests in `tests/ModbusMonitor.Tests` reuse `ModbusSimulatorHost` via `LoopbackModbusSlave`.