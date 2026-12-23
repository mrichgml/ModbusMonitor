# Releasing

How Modbus Monitor versions ship. Prefer a PR into `main`, then tag from `main` after merge — do not force-push `main` or skip review.

## Version source

| Field | Location |
|-------|----------|
| `Version` (and `AssemblyVersion` / `FileVersion` / `InformationalVersion` when set) | [`Directory.Build.props`](../Directory.Build.props) |
| Human-readable notes | [`CHANGELOG.md`](../CHANGELOG.md) |
| About box | Reads `AssemblyInformationalVersion` (same as `Version`) |
| In-app Help (F1) | Embeds [`user-manual.md`](user-manual.md) + `images/` via Avalonia resources — edit the docs files, not a separate copy |

Bump **all** version properties in `Directory.Build.props` together. Use [Semantic Versioning](https://semver.org/): `MAJOR.MINOR.PATCH`.

## Release PR checklist

1. Move completed work from **Unreleased** into a new `## [X.Y.Z] — YYYY-MM-DD` section in `CHANGELOG.md`.
2. Set `Version`, `AssemblyVersion`, `FileVersion`, and `InformationalVersion` in `Directory.Build.props` to `X.Y.Z`.
3. Add a short entry to [`progress.md`](progress.md).
4. On the release branch:

   ```bash
   dotnet restore
   dotnet build -c Release
   dotnet test -c Release --no-build
   ```

   Tests must use **MSTest** (`tests/ModbusMonitor.Tests`).
5. Optional local artifact smoke (see [`publishing.md`](publishing.md)):

   ```powershell
   ./scripts/publish.ps1
   ./scripts/build-installer.ps1
   ```
6. Open a PR into `main` (ready for review). Merge after CI is green.
7. After merge, create an annotated tag on `main` and push it:

   ```bash
   git checkout main
   git pull origin main
   git tag -a vX.Y.Z -m "Modbus Monitor vX.Y.Z"
   git push origin vX.Y.Z
   ```

Pushing `v*` triggers [`.github/workflows/release.yml`](../.github/workflows/release.yml), which builds Release, runs MSTest, publishes `win-x64` / `linux-x64` single-file binaries, builds the Windows installer, and creates a GitHub Release with those artifacts.

## Manual GitHub Release (fallback)

If Actions cannot run, publish locally and attach binaries:

```powershell
./scripts/publish.ps1
./scripts/build-installer.ps1
```

Upload these assets to a GitHub Release named `vX.Y.Z`, pasting the matching `CHANGELOG.md` section as the release body:

- `ModbusMonitor-win-x64.exe` (from `artifacts/publish/win-x64/ModbusMonitor.App.exe`)
- `ModbusMonitor-linux-x64` (from `artifacts/publish/linux-x64/ModbusMonitor.App`)
- `ModbusMonitor-Setup-<version>.exe` (from `artifacts/installer/`)

## Signing

Release binaries are **unsigned** open-source builds. There are no code-signing secrets in this repository. Platform warnings about unknown publishers are expected until signing is added later.

## Pre-release dogfood

Before tagging a major/minor release, run the suggested pass in [`manual-tests.md`](manual-tests.md) and record the outcome in [`progress.md`](progress.md).
