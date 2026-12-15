<#
.SYNOPSIS
    Synchronizes the Windows installer project with the Tricycle version.

.DESCRIPTION
    Reads <TricycleVersion> from Directory.Build.props and rewrites the
    ProductVersion and every Tricycle.* AssemblyAsmDisplayName entry in
    Tricycle.Windows.Setup\Tricycle.Windows.Setup.vdproj.

    Windows Installer only replaces a file during an upgrade when the new
    file has a higher version, so the versions embedded in the setup project
    must match the assemblies that are actually built.

    The script is idempotent: it only writes the .vdproj when something
    actually changed, so running it twice leaves the file untouched.

.PARAMETER RootPath
    Repository root. Defaults to the parent directory of this script.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\Sync-SetupVersions.ps1
#>
[CmdletBinding()]
param(
    [string] $RootPath
)

$ErrorActionPreference = 'Stop'

if (-not $RootPath) {
    $RootPath = Split-Path -Parent $PSScriptRoot
}

$propsPath = Join-Path $RootPath 'Directory.Build.props'
$vdprojPath = Join-Path $RootPath 'Tricycle.Windows.Setup\Tricycle.Windows.Setup.vdproj'
$packagesConfigPath = Join-Path $RootPath 'Tricycle.UI.Windows\packages.config'

foreach ($path in @($propsPath, $vdprojPath, $packagesConfigPath)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "File not found: $path"
    }
}

$propsText = [System.IO.File]::ReadAllText($propsPath)
$versionMatch = [regex]::Match($propsText, '<TricycleVersion>\s*([^<\s]+)\s*</TricycleVersion>')
if (-not $versionMatch.Success) {
    throw "Could not find <TricycleVersion> in $propsPath"
}

$version = $versionMatch.Groups[1].Value
if ($version -notmatch '^\d+(\.\d+){1,3}$') {
    throw "TricycleVersion '$version' is not a numeric version (expected e.g. 2.7.0)."
}

# Windows Installer compares four-part file versions.
$assemblyVersion = if ($version -match '^\d+\.\d+\.\d+\.\d+$') { $version } else { "$version.0" }

$vdprojText = [System.IO.File]::ReadAllText($vdprojPath)

$assemblyPattern = '("AssemblyAsmDisplayName" = "8:Tricycle\.[^",]+, Version=)\d+(?:\.\d+){1,3}'
$assemblyCount = [regex]::Matches($vdprojText, $assemblyPattern).Count
if ($assemblyCount -eq 0) {
    throw "No Tricycle assembly entries found in $vdprojPath"
}

$updatedText = [regex]::Replace($vdprojText, $assemblyPattern, ('${1}' + $assemblyVersion))

# Newtonsoft.Json is referenced through packages.config by the legacy WPF
# host; keep the setup project's assembly identity in sync with it too.
$packagesText = [System.IO.File]::ReadAllText($packagesConfigPath)
$newtonsoftMatch = [regex]::Match($packagesText, 'id="Newtonsoft\.Json"\s+version="([^"]+)"')
if (-not $newtonsoftMatch.Success) {
    throw "Could not find Newtonsoft.Json in $packagesConfigPath"
}
# Newtonsoft.Json's assembly version is <major>.0.0.0.
$newtonsoftAssemblyVersion = ($newtonsoftMatch.Groups[1].Value -split '\.')[0] + '.0.0.0'
$newtonsoftPattern = '("AssemblyAsmDisplayName" = "8:Newtonsoft\.Json, Version=)\d+(?:\.\d+){1,3}'
if (-not [regex]::IsMatch($updatedText, $newtonsoftPattern)) {
    throw "No Newtonsoft.Json assembly entry found in $vdprojPath"
}
$updatedText = [regex]::Replace($updatedText, $newtonsoftPattern, ('${1}' + $newtonsoftAssemblyVersion))

$productPattern = '("ProductVersion" = "8:)\d+(?:\.\d+){1,3}'
if (-not [regex]::IsMatch($updatedText, $productPattern)) {
    throw "Could not find ProductVersion in $vdprojPath"
}
$updatedText = [regex]::Replace($updatedText, $productPattern, ('${1}' + $version))

if ($updatedText -ceq $vdprojText) {
    Write-Host "Already up to date: $assemblyCount Tricycle assemblies, Newtonsoft.Json $newtonsoftAssemblyVersion and ProductVersion $version."
}
else {
    # The .vdproj is UTF-8 with a BOM and CRLF line endings; preserve both.
    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText($vdprojPath, $updatedText, $utf8Bom)
    Write-Host "Updated $assemblyCount Tricycle assemblies, Newtonsoft.Json $newtonsoftAssemblyVersion and ProductVersion $version in Tricycle.Windows.Setup.vdproj."
}
