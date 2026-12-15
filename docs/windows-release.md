# Windows release checklist

The Windows installer is a Visual Studio **Setup Project**
(`Tricycle.Windows.Setup/Tricycle.Windows.Setup.vdproj`) built with the
[Microsoft Visual Studio Installer Projects](https://marketplace.visualstudio.com/items?itemName=VisualStudioClient.MicrosoftVisualStudio2022InstallerProjects)
extension. It produces `Tricycle.Windows.Setup/Release/Tricycle.msi`.

## Why this checklist exists (issue #82)

Windows Installer only replaces an already-installed file during an upgrade
when the new file has a **higher version**. With `RemovePreviousVersions = True`
the old product is uninstalled first, but if the new assemblies carry the same
(or lower) version as the old ones, the old DLLs survive the update and the
installation ends up with a mix of old and new binaries - the app then fails to
start or behaves inconsistently.

To prevent that:

* every Tricycle assembly is versioned from `<TricycleVersion>` in the root
  `Directory.Build.props`;
* the versions embedded in the setup project are kept in sync with
  `tools/Sync-SetupVersions.ps1`;
* `DetectNewerInstalledVersion = True` blocks downgrades, and
  `RemovePreviousVersions = True` (together with a stable `UpgradeCode` and a
  fresh `ProductCode` per release) makes each new MSI a real upgrade.

## Prerequisites

* Visual Studio with the **Installer Projects** extension installed.
* The .NET SDK and the `.NET Framework 4.8` reference assemblies (the repo
  restores them into `packages/` via `tools/build-windows.ps1`, or install the
  Developer Pack).
* The previous released MSI, for the upgrade test.

## Checklist

1. **Bump the version** in the root `Directory.Build.props`:

   ```xml
   <TricycleVersion>2.7.0</TricycleVersion>
   ```

   * The version must be higher than the last released version, otherwise
     Windows Installer will not replace the files (and
     `DetectNewerInstalledVersion` will reject the install).
   * Keep it a numeric `major.minor.patch` version; the setup project uses
     `major.minor.patch.0` for assembly versions.
   * Update the two legacy projects by hand - they do not generate assembly
     attributes from `Directory.Build.props`:
     * `Tricycle.UI.Windows/Properties/AssemblyInfo.cs`
     * `Tricycle.IO.Windows/Properties/AssemblyInfo.cs`
   * Update the download links in `README.md` if applicable.

2. **Sync the setup project** from the repository root:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\Sync-SetupVersions.ps1
   ```

   The script reads `<TricycleVersion>` and rewrites `ProductVersion` plus every
   `AssemblyAsmDisplayName` entry for a `Tricycle.*` assembly in the `.vdproj`.
   It also syncs the `Newtonsoft.Json` assembly identity with
   `Tricycle.UI.Windows/packages.config`.
   It is idempotent - running it a second time must report
   `Already up to date` and leave the file unchanged. Commit the `.vdproj`
   changes together with the version bump.

3. **Generate a new `ProductCode`** in Visual Studio:

   * Open `Tricycle.Windows.sln` and select the setup project.
   * In the Properties window, expand `ProductCode` and click the `...` button,
     then `New Guid` (or generate one with
     `[guid]::NewGuid()` in PowerShell).
   * **Every release needs a new `ProductCode`.** Reusing it makes Windows
     Installer treat the MSI as the same product and refuse the upgrade.
   * **Never change `UpgradeCode`** (`{D12CFAFF-0049-4FB5-85E7-EEE6E1F2BECE}`).
     This is how Windows Installer recognizes earlier versions and removes
     them.
   * Leave `RemovePreviousVersions = True` and
     `DetectNewerInstalledVersion = True`.
   * Visual Studio regenerates the `PackageCode` when the MSI is built; do not
     reuse the old MSI's package code.

4. **Rebuild the MSI**:

   * Rebuild the whole solution in `Release` so all assemblies are current.
   * The setup project targets **.NET Framework 4.8**; if you changed project
     references, add or remove files, or retargeted a project, refresh the
     setup project's *Detected Dependencies* / file list in Visual Studio
     before building it.
   * Build the setup project (right-click -> Build).
   * The output is `Tricycle.Windows.Setup/Release/Tricycle.msi`.

5. **Verify the upgrade** on a clean machine or VM:

   * Install the previous released MSI.
   * Install the new MSI **over it** (do not uninstall first).
   * `Apps & features` must show only the new version, not both.
   * Check the installed files (e.g. right-click `Tricycle.IO.Windows.dll` ->
     Properties -> Details): the file version must be the new one. No file may
     still carry the old version.
   * Launch Tricycle and run a smoke test (open/transcode a short video).
   * Test downgrade protection: trying to install the older MSI over the new
     one must be blocked by `DetectNewerInstalledVersion`.
   * Finally test a clean install and a full uninstall.

## Versioning rules

| Item | Where | Rule |
| --- | --- | --- |
| Product version | `Directory.Build.props` (`<TricycleVersion>`) | Single source of truth; always increase. |
| SDK-style assemblies | Generated from `AssemblyVersion`/`FileVersion` in `Directory.Build.props` | Do not hard-code versions in project files. |
| Legacy Windows assemblies | `Properties/AssemblyInfo.cs` (UI.Windows, IO.Windows) | Update manually together with `Directory.Build.props`. |
| Setup `ProductVersion` / assembly display versions | `Tricycle.Windows.Setup.vdproj` | Update via `tools/Sync-SetupVersions.ps1`. |
| Setup `ProductCode` | `Tricycle.Windows.Setup.vdproj` | New GUID for every release. |
| Setup `UpgradeCode` | `Tricycle.Windows.Setup.vdproj` | Never change. |
