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

## Notes

- First launch extracts native Avalonia libraries next to the executable (or into a temp cache depending on runtime).
- `artifacts/` is gitignored — publish locally or in CI, then attach release binaries.
- User data (workspaces, simulator config) lives under the application data folder, not beside the exe.
- Version numbers for published builds come from [`Directory.Build.props`](../Directory.Build.props). Full ship process (changelog, tag, GitHub Release): [`releasing.md`](releasing.md).
