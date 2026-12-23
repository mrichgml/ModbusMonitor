# Publishing

Single-file, self-contained builds for desktop distribution.

## Quick publish

From the repo root (PowerShell):

```powershell
./scripts/publish.ps1
```

Outputs land in `artifacts/publish/<rid>/`:

| RID | Artifact |
|-----|----------|
| `win-x64` | `ModbusMonitor.App.exe` |
| `linux-x64` | `ModbusMonitor.App` |

One RID only:

```powershell
./scripts/publish.ps1 -Rid win-x64
```

## Manual command

```bash
dotnet publish src/ModbusMonitor.App/ModbusMonitor.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o artifacts/publish/win-x64
```

Swap `win-x64` for `linux-x64` as needed. Cross-publishing from Windows to Linux is supported by the .NET SDK.

## Windows installer

The installer upgrades an existing install: the same product, the same folder, program files replaced, user data kept.

```powershell
./scripts/build-installer.ps1
```

This publishes `win-x64`, then compiles `installer/ModbusMonitor.nsi` with NSIS (`makensis`). The setup program is written to `artifacts/installer/ModbusMonitor-Setup-<version>.exe`. Pass `-Version 1.1.0` to override the version in `Directory.Build.props`.

Attach that setup file to the GitHub release. The app's update check links to a release asset whose name contains `Setup` and ends in `.exe`.

## User manual PDF

The distributed manual is `docs/user-manual.pdf`, built from `docs/user-manual.md` (screenshots in `docs/images` are embedded). Regenerate it after editing the manual. This needs the `markdown` Python package and Microsoft Edge:

```powershell
python scripts/export-user-manual-pdf.py
```

## Notes

- First launch extracts native Avalonia libraries next to the executable (or into a temp cache depending on runtime).
- `artifacts/` is gitignored — publish locally or in CI, then attach release binaries.
- User data (workspaces, simulator config) lives under the application data folder, not beside the exe.
- A later installer reads the previous install folder from `HKCU\Software\ModbusMonitor` and overwrites the program there.
- Version numbers for published builds come from [`Directory.Build.props`](../Directory.Build.props). Full ship process (changelog, tag, GitHub Release): [`releasing.md`](releasing.md).
