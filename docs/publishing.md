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

## User manual PDF

The distributed manual is `docs/user-manual.pdf`, built from `docs/user-manual.md` (screenshots in `docs/images` are embedded). Regenerate it after editing the manual. This needs the `markdown` Python package and Microsoft Edge:

```powershell
python scripts/export-user-manual-pdf.py
```

## Notes

- First launch extracts native Avalonia libraries next to the executable (or into a temp cache depending on runtime).
- `artifacts/` is gitignored — publish locally or in CI, then attach release binaries.
- User data (workspaces, simulator config) lives under the application data folder, not beside the exe.
