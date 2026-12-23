# Threat analysis and risk assessment — Modbus Monitor

| | |
|---|---|
| Product | Modbus Monitor desktop app (monitor and built-in slave simulator) |
| Repository | `github.com/mrichgml/ModbusMonitor` |
| Revision assessed | `main` at `7f6f77a5d370e3b4cedd35e645f3a572e0d25216` (16 December 2026, 16:12 UTC) |
| Assessment date | 17 December 2026 (Europe/London) |
| Method | Source and documentation review. Qualitative risk. |
| Audience | People who run the app against real Modbus equipment, and people who decide how it is built and shipped |

This is a practical TARA for the desktop application as it exists in that revision. It names assets, trust boundaries, threat scenarios, impact, likelihood, risk, and mitigations. It stays at the level of product behaviour and consequences. It does not describe how to attack a device, a network, or this program.

## 1. What was reviewed

The revision is a .NET 10 Avalonia desktop tool. One process can be a Modbus master and a Modbus slave.

Reviewed as behaviour, not as a line-by-line audit of every view:

- Master transports in `ConnectionSettings` and `NModbusSession`: Modbus TCP (default host `127.0.0.1`, port 502), UDP, serial RTU and ASCII, RTU/ASCII framed over TCP or UDP, and Modbus/TCP Security (TLS, `TcpIpSecure`, protocols TLS 1.2 and TLS 1.3).
- Polling, on-demand writes (function codes 05, 06, 15, 16), fill of a value across registers, and advanced functions (mask write, read/write multiple registers, diagnostics with a caller-chosen subfunction, device identification).
- Address scan and slave scan over an already open session.
- Slave simulator in `ModbusSimulatorHost`: TCP, UDP, or serial RTU. Default listen address `0.0.0.0`, default port 502. Start is a separate action. The listener has no Modbus authentication.
- Workspace files (`.mmws` JSON), simulator config, appearance settings, traffic logs, CSV and Excel data logs, CSV grid export, and printable HTML opened in the default browser.
- Help → Contents and F1 open the user manual inside the application window. The help window lists chapters from the embedded `docs/user-manual.md`, with a filter, and shows the manual screenshots from the same embedded resources.
- Single-file publish (`scripts/publish.ps1`) for `win-x64` and `linux-x64`. The script does not sign the output. The tree contains no signing keys, license secrets, or other credentials.

Dependencies declared for this revision include NModbus 3.0.83, NModbus.Serial 3.0.83, Avalonia 12.2.0, ClosedXML 0.105.0, and System.IO.Ports 11.0.0. `AvaloniaUI.DiagnosticsSupport` is referenced only for Debug builds.

## 2. Assumptions

Ratings use this deployment picture:

- The person at the keyboard is an engineer or technician using their own OS account. The application adds no login of its own. The OS session is the only gate.
- The same PC is often able to reach real Modbus devices (a plant VLAN, a serial bus, or a gateway), and it may also be used as a lab tool.
- Classic Modbus TCP, UDP, and serial provide no authentication and no encryption. That is a property of those protocols. The risk below is about using this application on those protocols, together with how the application behaves.
- A compromised or hostile device, or another host on the same segment, can send protocol traffic the application will display, log, and (for the simulator) accept.
- Files under the user profile and files the operator saves (workspaces, logs, spreadsheets) are readable by that user and by any program running as that user. Permissions then follow the folder they are saved into.

If the PC never leaves an isolated bench, the simulator stays on loopback, and TLS is unused, several High ratings fall to Medium. The ratings in section 7 use the broader picture above.

## 3. What this assessment did not do

- No live Modbus network, no device under test, no packet capture, and no penetration test.
- No fuzzing of NModbus, ClosedXML, or the JSON parsers.
- No vulnerability scan of NuGet package versions, and no review of unpublished advisories.
- No binary inspection of a published single-file build, and no check of Authenticode or Linux package signatures on a release artifact. The publish script in this revision was read; produced binaries were not.
- No site survey: firewalls, VLANs, jump hosts, and the safety ratings of the equipment being polled are outside this document. Those controls dominate real risk and are called out where they are the right mitigation.
- No full code review of every Avalonia view. UI behaviour cited here was checked in the view models and windows that implement connection, write, scan, simulator listen, logging, export, print, and help.
- Help → Contents and F1 open the shipped user manual inside the app. That help window renders the embedded `docs/user-manual.md` and its screenshots. It does not load remote content and does not embed a browser.
- `docs/progress.md` describes an older signed-license experiment. This revision has no license validator and no signing secret. That history was not re-tested.

## 4. Method and scales

Each scenario is one way a person, a nearby host, or a file can affect an asset through behaviour the application actually has. Impact is the worse of safety, operations, integrity, and confidentiality. Likelihood is judged for the deployment in section 2, over ordinary use, not a targeted research project.

| Impact | Meaning |
|---|---|
| Critical | Credible path to wrong equipment state with safety or major process consequences |
| Severe | Wrong setpoints or a false process image, loss of a "secure" channel, or full use of the operator's OS account |
| Moderate | Exposure of process data or topology, nuisance load on a device or bus, or a local denial of the application |
| Negligible | Annoyance confined to the UI, with no process or data consequence |

| Likelihood | Meaning |
|---|---|
| Likely | Expected during normal use on the assumed deployment |
| Possible | Requires a realistic mistake, a shared or unlocked PC, or a host already on the Modbus segment |
| Unlikely | Requires a hostile file, a substituted build, or a compromised dependency |

| Impact \ Likelihood | Unlikely | Possible | Likely |
|---|---|---|---|
| Critical | Medium | High | Critical |
| Severe | Medium | High | High |
| Moderate | Low | Medium | Medium |
| Negligible | Low | Low | Low |

## 5. Assets

| ID | Asset | Why it matters | Where it lives |
|---|---|---|---|
| A1 | Equipment coils, holding registers, and device mode | Writes and some diagnostics change plant or lab equipment | Remote slaves and serial devices |
| A2 | Process values shown to the operator | Scale, format, and which host is polled decide what the operator believes | UI, charts, watches |
| A3 | Simulated process image | Other masters may treat this PC as a device | In-memory slave tables while the simulator is running |
| A4 | Network and serial endpoints | Hosts, ports, COM ports, and slave IDs describe the system | `.mmws` workspace, simulator config, traffic text |
| A5 | Recorded process data | Logs and exports are copies of live values, often kept and shared | CSV, `.xlsx`, traffic `.log`, print HTML |
| A6 | Operator workstation session | The app runs as the logged-in user and can open network and serial devices | The Modbus Monitor process |
| A7 | Application binaries and dependencies | The running program is the operator's reach into A1–A3 | Single-file publish output, NuGet restore |

There is no asset of type "application secret". Connection settings store hosts, ports, and serial parameters. They do not store passwords, tokens, or private keys. TLS mode does not load a client certificate.

## 6. Trust boundaries

```mermaid
flowchart TB
  operator[Operator at the OS session]
  app[Modbus Monitor process]
  files[Workspace, simulator config, logs, temp HTML]
  browser[Default browser for print]
  link[TCP, UDP, TLS, or serial]
  slaves[Modbus slaves and gateways]
  listeners[Other masters on the network]

  operator -->|clicks, files, unlocked session| app
  app -->|JSON and logs, default file permissions| files
  app -->|local HTML file| browser
  app -->|master: outbound session| link
  link --> slaves
  app -->|simulator: listen, default all interfaces| link
  listeners -->|unauthenticated Modbus| link
```

Boundaries that matter:

1. **OS session to application.** Anyone who can use the interactive session can connect, poll, write, scan, and start the simulator. The app does not separate a read-only role from a write role.
2. **Application to files.** Workspaces, appearance, simulator config, and logs are plain files. JSON is parsed into fixed types. Nothing checks a signature or a hash before load.
3. **Application to Modbus.** The master opens outbound sockets or a COM port. The simulator accepts inbound TCP or UDP, or shares a COM port. Classic Modbus traffic is meaningful to any peer that can speak the protocol.
4. **TLS boundary.** `TcpIpSecure` encrypts the TCP session and limits the protocol to TLS 1.2 and TLS 1.3. Peer authentication depends on `AcceptInvalidCertificates`, which defaults to true. With that default, certificate errors are accepted, including an untrusted chain or a name mismatch.
5. **Print boundary.** Print writes HTML under the temp directory and asks the OS to open it. The HTML escapes `&`, `<`, `>`, and `"` in the title and cell text, and includes a fixed script that calls the browser print dialog.

Paths used by this revision:

| Data | Location |
|---|---|
| Workspace | Operator-chosen `.mmws` path |
| Appearance | `SpecialFolder.ApplicationData/ModbusMonitor/appearance.json` (Windows: `%AppData%\ModbusMonitor\appearance.json`) |
| Simulator config | `SpecialFolder.LocalApplicationData/ModbusMonitor/Simulator/simulator-config.json` (Windows: `%LocalAppData%\ModbusMonitor\Simulator\simulator-config.json`) |
| Traffic and data logs | Operator-chosen path |
| Print HTML | Temp directory, name prefix `modbusmonitor-print-`, left in place after the browser opens |

On Linux, the .NET special folders follow the usual XDG locations (`~/.config` and `~/.local/share`) unless those environment variables are set otherwise.

## 7. Controls already present

These reduce risk and are assumed in the ratings:

- Opening a workspace restores documents and does not connect or poll by itself. The operator uses Connect.
- Connect starts polling only when auto-poll is enabled (the default on a new poll definition). The poll loop sends the configured read. Writes stay on demand.
- The single-register write window names the address and the display format, and it has Cancel. It does not name the host or slave id.
- The master defaults to `127.0.0.1:502`. The simulator defaults to `0.0.0.0:502`.
- The simulator does not listen until Start. A second slave tab is offered the next free port. Start is refused when another slave tab in this process, or a monitor serial session, already holds that endpoint or COM port. That check does not see other programs.
- One COM port is held by one session inside the process.
- Modbus TCP skips a reply whose transaction id is older than the request, so a delayed reply is not applied as the answer to a later request. UDP and serial do not have that binding.
- Help → Contents and F1 open the embedded user manual. Help does not load remote content and does not embed a browser.
- Publish strips PDBs (`DebugType=None`) and does not embed a signing key. The Windows manifest does not request administrator.
- Traffic for reads and writes is appended to an in-memory ring (capacity 500) and, when the operator turns recording on, to a file. That record is not tamper-evident.

## 8. Threat scenarios

### Summary

| ID | Scenario | Asset | Impact | Likelihood | Risk |
|---|---|---|---|---|---|
| T-01 | Writes and diagnostics reach real equipment with little friction | A1, A2 | Critical | Possible | High |
| T-02 | Simulator listens on all interfaces with no authentication | A3, A1, A6 | Severe | Possible | High |
| T-03 | TLS mode accepts any server certificate | A2, A4, A5 | Severe | Possible | High |
| T-04 | Cleartext Modbus, especially UDP and serial, can be observed or forged on a shared segment | A1, A2, A5 | Severe | Possible | High |
| T-05 | Workspace or simulator config is disclosed or edited | A2, A4, A1 | Severe | Unlikely | Medium |
| T-06 | Logs, exports, and print files expose process data | A5, A4 | Moderate | Possible | Medium |
| T-07 | Logged text or a hostile workbook affects the workstation through spreadsheet software | A6 | Moderate | Unlikely | Low |
| T-08 | Fast polling or a wide scan loads a device or a bus | A1 | Moderate | Possible | Medium |
| T-09 | An unsigned build replaces the program the operator runs | A6, A1 | Severe | Unlikely | Medium |
| T-10 | A compromised dependency is restored into the build | A6, A1 | Severe | Unlikely | Medium |
| T-11 | The whole process is elevated so a low port can be bound | A6, A1 | Severe | Unlikely | Medium |
| T-12 | A huge simulator table size exhausts the process | A6 | Moderate | Unlikely | Low |

Help content, typed JSON parsing, and the absence of a telemetry client were reviewed and do not have their own rows. Notes are under T-05 and in section 7.

### T-01 — Writes and diagnostics to real equipment

**What the product does.** From a connected tab the operator can write a coil or register (function codes 05, 06, 15, and 16). Dragging the value fill handle writes that value to each target register with no extra dialog. Advanced functions send a mask write, a combined read/write of multiple registers, or a diagnostics request whose subfunction and data word are whatever the operator entered. Device identification is a read.

**Why it is a threat.** Those writes are the purpose of a master, and they are also the way an accidental edit, a person at an unlocked PC, or malware running as the operator changes equipment. The write dialog names the address and format. It does not restate the host, the port, or the slave id, and it does not require a separate arming step. Diagnostics is sent on button click. The Modbus specification includes diagnostic subfunctions that equipment may implement as a restart, a forced listen-only state, or a clear of counters. A wrong host in the connection card sends that traffic to the wrong device. Polling itself stays on reads; the risk here is the write path and diagnostics.

**Impact.** Critical when the target is real equipment. A single coil or register can be a permissive, a setpoint, or a mode.

**Likelihood.** Possible. The actions are normal UI. Shared benches and unlocked sessions make them available to more than the intended operator.

**Existing control.** Writes are on demand. The simple write window can be cancelled. Traffic lines record the attempt in the live pane.

**Recommendation.** Add a write-armed state that times out, and a confirmation that names host, port, slave id, address, quantity, and value. Use the same confirmation for fill and for mask write / read-write. Limit diagnostics to the echo-style subfunction unless the operator deliberately enables the wider set, and name the subfunction in the confirmation. Offer a read-only profile that hides write commands. Keep a durable write log (time, endpoint, slave, function, address, value, OS user) separate from the 500-line traffic ring.

### T-02 — Simulator exposed on the network

**What the product does.** Start binds a Modbus slave. The default address is `0.0.0.0` and the default port is 502, for TCP or UDP. Any host that can route to that socket can read and write the simulated coils and registers. There is no unit-id allow-list beyond the single configured id, and no TLS on the simulator. Saved config is loaded back into the form, so a previous all-interfaces choice returns on the next launch. The operator still has to press Start.

**Why it is a threat.** On a lab PC that is also on a routable network, the default listen address publishes a Modbus device. Another master can take the simulated image as real. A client that was aimed at this PC receives attacker-controlled or stale values. Occupying port 502 on a host that also forwards or is bookmarked as a gateway confuses other tools. UDP listen has the same exposure and adds datagram spoofing toward the simulator.

**Impact.** Severe for integrity of anything that trusts the simulated image, and for confidentiality of values left in the tables. Critical if a production master is pointed at this listener. The rating uses Severe because that production dependency is a site choice, not the default client setting (the master defaults to loopback).

**Likelihood.** Possible. All-interfaces is the default, Start is one click, and engineering machines are often on plant networks. It is not Likely, because Start is explicit and many sessions stay on loopback by habit.

**Existing control.** No auto-start. In-process bind conflicts. The status line shows the endpoint. Port 0 can request an ephemeral TCP port.

**Recommendation.** Default the listen address to loopback. When the operator chooses any other address, require an explicit confirmation that states the address, port, and transport. Document that a host firewall should allow the port only from intended masters. Prefer a high port unless the test truly needs 502. Do not start the listener from a restored config without a fresh confirmation.

### T-03 — TLS without peer authentication

**What the product does.** `TcpIpSecure` wraps the Modbus TCP session in TLS 1.2 or TLS 1.3. The validation callback accepts the certificate when there is no policy error, or when `AcceptInvalidCertificates` is true. That flag defaults to true and is stored on the connection inside the workspace. The connection UI does not show it. No client certificate is presented. The simulator does not speak TLS.

**Why it is a threat.** With the default flag, an on-path host can terminate TLS with a certificate the operator's machine does not trust, or with a certificate issued to a different name. The session still comes up, the UI still describes it as TCP/TLS, and process values and writes travel over a channel that has encryption without authentication. Operators who pick the secure transport to protect a plant path get confidentiality only against a purely passive observer.

**Impact.** Severe for integrity and confidentiality of that session, including writes issued inside it.

**Likelihood.** Possible wherever `TcpIpSecure` is the chosen transport. Industrial devices often use self-signed certificates, which is why the default exists, and that same default removes the check that would distinguish the real device from a substitute.

**Existing control.** Legacy SSL and TLS versions before 1.2 are not enabled. The flag can be set false by editing the workspace JSON. Nothing in the UI does that or shows the peer certificate.

**Recommendation.** Default the flag to false. Show it in advanced connection settings, with the peer name and certificate fingerprint after connect, and a clear warning when the operator overrides a failed check. Support trusting a named CA or a pinned fingerprint for devices that will never have a public certificate. Keep self-signed devices working through that explicit trust, rather than through a blanket accept.

### T-04 — Cleartext sessions and forged replies

**What the product does.** TCP, UDP, framed RTU/ASCII over TCP or UDP, and serial are unencrypted and unauthenticated. The master displays and logs what the session returns. Polling repeats the configured read at the scan rate (default 500 ms; 0 means no added delay). UDP "connect" fixes a default remote endpoint in the socket. It does not authenticate the peer.

**Why it is a threat.** On a shared Ethernet segment or a shared serial bus, another station can read process values and, where the network allows it, inject replies or requests. UDP and serial are easier to forge than TCP because they have no handshake. A forged reply changes what the operator sees (A2) and what is written into logs (A5). A forged request toward a real slave is the same class of problem as T-01, caused by the network rather than by this UI. This application cannot add authentication to classic Modbus.

**Impact.** Severe on a shared segment. Moderate on a single bench cable between this PC and one device.

**Likelihood.** Possible for the assumed deployment. Unlikely when the only path is an isolated point-to-point link. The table uses Possible, so the risk is High. Treat an isolated bench as Medium.

**Existing control.** The TCP master drops stale transaction ids. The UI shows the endpoint in the connection summary. TLS exists as a separate transport (see T-03 for its limit).

**Recommendation.** Keep plant traffic on a segmented network, and use `TcpIpSecure` only together with real certificate checks (T-03). Prefer TCP over UDP when the device supports both. Treat serial buses as physically controlled links. These are mostly network and site controls; the application change is to make the secure transport actually authenticate, and to show a persistent "unencrypted" state on cleartext connections.

### T-05 — Workspace and simulator config

**What the product does.** `.mmws` JSON stores, per document, the connection (including host, port, serial parameters, and `AcceptInvalidCertificates`), the poll definition, cell names, formats, scale and offset, watches, colours, and whether the window was floating. Simulator config stores listen address, port, table sizes, and pattern setup. Appearance JSON stores theme and fonts only. Parsers are `System.Text.Json` into concrete types, with string enums. A null workspace deserializes as an empty file. Appearance load falls back to defaults on I/O or JSON errors.

**Why it is a threat.** The files hold a map of hosts, ports, and slave ids, and the names operators gave to registers. They hold no secrets. Anyone who can edit a workspace can point the next Connect at a different host, change scale and offset so engineering values are wrong, or turn certificate acceptance back on. The UI will not connect until the operator clicks Connect, which limits surprise, and it will not highlight that the file differs from the last session. Simulator config can restore a non-loopback listen address into the form before Start.

**Impact.** Severe if a later write follows a retargeted or rescaled workspace. Moderate for confidentiality of the topology.

**Likelihood.** Unlikely. It takes write access to the file (same user, malware as that user, or a workspace dropped on a shared drive).

**Existing control.** No auto-connect. No polymorphic JSON. Help → Contents and F1 open the embedded user manual, so a workspace cannot redirect help.

**Recommendation.** On open, show the list of endpoints, slave ids, and any scale or offset before the operator connects. Store a hash of the last accepted workspace and warn when it changes. Keep workspaces off world-readable shares. Treat them as operational data in backups.

### T-06 — Logs, exports, and print copies

**What the product does.** Data logging writes CSV or `.xlsx` rows with timestamp, document name, connection summary, slave id, address, name, value, and format. Traffic recording appends TX/RX/ERR lines. Grid export writes CSV. Print writes a full HTML table to the temp directory and opens it with the shell. The application does not delete that HTML. File modes follow the process defaults and the destination folder's permissions. Logging starts only when the operator picks a path.

**Why it is a threat.** Process values and endpoints leave the live session. A temp print file is typically readable by other local users when the umask or Windows ACL allows it. A log saved into a shared project folder is readable by everyone who has that folder. Connection summaries inside the rows repeat host and port.

**Impact.** Moderate. This is disclosure of operational data, not a direct equipment write.

**Likelihood.** Possible, because logging and print are ordinary features and shared folders are common.

**Existing control.** Logging is opt-in. Print HTML escapes markup characters in the data. The live traffic ring is process-local.

**Recommendation.** Create log files with a restrictive ACL. Delete the print HTML when the browser has been launched, or write it under the user profile with a tight ACL. State in the user manual that logs are unencrypted operational data and should stay on the operator's machine.

### T-07 — Spreadsheet content

**What the product does.** CSV logging quotes a field when it contains a comma, quote, or newline. It does not treat a leading formula marker as special. Excel logging writes numbers as numbers and other display text, names, and connection summaries as cell values through ClosedXML. Review opens `.xlsx` with ClosedXML, capped at 50,000 rows. Cell names are operator-controlled. Display text can also come from the device when the format is textual, and device-identification strings are shown from the slave.

**Why it is a threat.** Spreadsheet applications have long treated some text in CSV as formulas. A log that later opens in Excel can therefore do something the operator did not intend if a name or a textual register value was chosen for that effect. Opening an untrusted workbook in the review window parses it inside the process. The row cap limits one kind of huge sheet. It does not replace a decision to open only files this application wrote.

**Impact.** Moderate, and confined to the workstation. Equipment is affected only if the operator then acts on a misleading sheet.

**Likelihood.** Unlikely. It needs a hostile or careless string in logged text, or a workbook the operator chose to open.

**Recommendation.** Prefix or force text for CSV fields that spreadsheets treat as formulas. Write non-numeric `.xlsx` cells as text, not as formulas. Prefer opening recordings that this installation produced.

### T-08 — Poll and scan load

**What the product does.** Each connected document polls on its own session. Scan rate defaults to 500 ms. A rate of 0 schedules the next read immediately. Address scan and slave scan walk a range with read requests; the dialogs default to a short range (addresses through 10, slave ids 1 through 10). Serial settings include RTS and DTR, which key some RS-485 adapters. Quantity and range are operator-controlled.

**Why it is a threat.** A wide scan, many tabs, or a zero scan rate produces a sustained read load. Small devices and busy serial buses drop requests, trip watchdogs, or stall other masters. RTS or DTR left enabled can hold a driver in the transmit state and block the bus. Reads are not always free of device side effects; that depends on the slave, and this application will repeat whatever read function is selected.

**Impact.** Moderate for availability of a device or a bus. Higher only if that load trips a process action on a particular device, which this review could not observe.

**Likelihood.** Possible. Defaults are modest. The zero scan rate and large ranges are available in the same panels operators already use.

**Existing control.** Default rate and default scan bounds are small. Disable-on-error can stop a poll after a failure when the operator turns it on. One COM port is not opened twice by this process.

**Recommendation.** Warn when the scan rate is below a safe floor, especially on serial. Show the number of requests an address or slave scan will send before it starts. Leave RTS/DTR off unless the adapter needs them, which is already the default.

### T-09 — Unsigned single-file builds

**What the product does.** `scripts/publish.ps1` publishes a self-contained single file, compresses it, and includes native libraries for self-extraction. The first run extracts those libraries. There is no Authenticode step, no `dotnet` signing properties, and no checksum file produced by the script. Artifacts are gitignored. Distribution is by copying the executable or by a release process outside this revision. This repository snapshot has no GitHub Actions workflow.

**Why it is a threat.** The executable runs as the operator and inherits T-01 through T-04. A substituted file from a shared drive or a tampered download is the application, with the same reach. Self-extraction writes native libraries into a cache; a cache that other users can write is a local substitution risk on the next start.

**Impact.** Severe.

**Likelihood.** Unlikely when the operator builds from this source on their own machine. Possible when binaries are passed around informally. The table uses Unlikely.

**Existing control.** No secret is baked into the binary by the publish script. Debug symbols are omitted. The source is MIT and can be rebuilt.

**Recommendation.** Sign Windows builds, publish a checksum next to Linux builds, and prefer a build from a known commit over a loose executable. Keep the extract cache in a per-user directory.

### T-10 — Dependencies

**What the product does.** Restore pulls NModbus, Avalonia, ClosedXML, and System.IO.Ports at the versions pinned in the project files. There is no `packages.lock.json` in this revision and no CI workflow that fails on a changed hash. The application does not phone home: no HTTP client usage showed up in `src`.

**Why it is a threat.** A compromised package at restore time becomes part of A6 and then has the same reach as T-09. ClosedXML parses workbooks during Excel logging and review (T-07). NModbus parses untrusted device bytes on every session.

**Impact.** Severe if a malicious package is built in. The likelihood keeps the risk at Medium.

**Likelihood.** Unlikely for a one-off restore from the public NuGet feed, and higher if restore is allowed to float or if a private feed is added later.

**Recommendation.** Commit a lock file, review dependency updates as their own change, and track advisories for NModbus, ClosedXML, and Avalonia. Re-run this TARA when those versions change.

### T-11 — Elevated process

**What the product does.** The manifest does not request administrator. On Windows, binding port 502 does not require elevation. On Linux, ports below 1024 require extra privilege. The simulator default is 502, so an operator may start the whole application as root, or with `CAP_NET_BIND_SERVICE` on the entire binary, in order to listen.

**Why it is a threat.** Elevation covers the UI, the write path, file access, and the browser launch, not only the bind. A mistake in T-01 then runs with that privilege.

**Impact.** Severe on the workstation, and Critical if that elevated session is also pointed at real equipment. The table uses Severe and Unlikely, because Windows does not need elevation for 502 and Linux operators can instead use a high port.

**Recommendation.** Keep the default listen port unprivileged (see T-02). If port 502 is required on Linux, grant bind capability to a small helper, not root to the whole UI. Document this in the simulator section of the manual.

### T-12 — Large in-memory tables

**What the product does.** Simulator table sizes come from config and are allocated when Start runs. Counts are clamped at zero and otherwise follow the integer in the file. The UI asks the operator to apply sizes.

**Why it is a threat.** A config file with very large counts allocates inside the process until the machine is out of memory. That stops the application. It does not by itself write to external equipment.

**Impact.** Moderate. **Likelihood.** Unlikely.

**Recommendation.** Cap table sizes at the Modbus address space the UI already implies, and reject a config that exceeds the cap with a clear error.

## 9. Highest risks

These four are the ones to treat first. They are High because the impact is Critical or Severe and the path is normal product behaviour on a PC that can see Modbus equipment.

1. **T-01 Equipment writes.** The application is a master. Mask write, multi-register read/write, diagnostics, and value-fill can change device state with less confirmation than the single-value dialog, and that dialog does not restate the endpoint.
2. **T-02 Network slave.** The simulator's default bind is every interface on port 502, with no authentication. Start is the only gate.
3. **T-03 TLS acceptance.** The secure transport defaults to accepting invalid certificates, and the UI never shows that choice or the peer identity.
4. **T-04 Shared-segment Modbus.** Cleartext TCP, UDP, and serial will reveal and, on a weak segment, accept forged process data. Segmentation and authenticated TLS are the controls. The application can make the unprotected state obvious and can make TLS mean authentication.

T-05, T-06, T-08, T-09, T-10, and T-11 are Medium. T-07 and T-12 are Low. None of the Medium items require an exploit against the UI. They are file handling, load, and supply chain.

## 10. Recommended order of work

| Priority | Change | Scenarios |
|---|---|---|
| P1 | Loopback as the simulator default, plus a confirmation for any other listen address | T-02, T-11 |
| P1 | Certificate checks on by default, a visible override, and the peer fingerprint on the connection card | T-03, T-04 |
| P1 | Write arming and a confirmation that names endpoint, slave, function, address, and value, including fill, mask write, read/write, and non-echo diagnostics | T-01 |
| P2 | Read-only profile and a durable write audit | T-01, T-11 |
| P2 | Endpoint and scale summary when a workspace opens; warn when the file changes | T-05 |
| P2 | Restrictive permissions on logs; remove print HTML after launch; formula-safe CSV and text cells | T-06, T-07 |
| P2 | Warn on a very fast scan rate and show scan size before a scan starts | T-08 |
| P3 | Sign published binaries and publish checksums; lock NuGet dependencies | T-09, T-10 |
| P3 | Cap simulator table sizes | T-12 |
| Site | Put Modbus on a segmented network; do not point production masters at an ad-hoc simulator; avoid running the UI as root | T-02, T-04, T-11 |

P1 items are application changes. The site row is operational and does more for T-04 than any UI change.

## 11. Residual risk

After the P1 items, a local operator can still write to any device they can route to. That is the job of the tool. Residual risk is then the OS account, the Modbus protocols that have no authentication, and the site network. Those do not go away inside this codebase.

This document should be revised when the listen default, the TLS callback, the write path, or the publish and signing story changes, and when NModbus, ClosedXML, or Avalonia is upgraded. A penetration test on a bench with representative devices would check behaviour this source review could not see, in particular device side effects of reads and diagnostics, and it should be scoped as an authorized test against that bench.
