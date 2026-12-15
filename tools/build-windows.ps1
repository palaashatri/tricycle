#requires -Version 5.1
<#
.SYNOPSIS
    Builds the legacy Windows (WPF) app on a machine that only has the .NET SDK
    and Visual Studio Build Tools (no .NET Framework Developer Pack).

.DESCRIPTION
    The Windows app targets .NET Framework 4.8 and is an old-style (non-SDK)
    WPF project. Two things are needed beyond a plain `dotnet build`:

      1. .NET Framework reference assemblies. They are pulled from NuGet into
         the repo-local `packages` folder and wired up by Directory.Build.targets.
      2. MSBuild from Visual Studio (for the WPF/XAML targets) plus a .NET SDK
         that matches that MSBuild version. .NET SDK 8 is used when available.

    Set TRICYCLE_DOTNET8_ROOT to a directory containing a .NET 8 SDK
    (`dotnet.exe --list-sdks` must show an 8.x SDK there) if it is not on PATH.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\build-windows.ps1
    powershell -ExecutionPolicy Bypass -File tools\build-windows.ps1 -Configuration Release
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Debug',
    [switch] $RestoreOnly
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$packages = Join-Path $repoRoot 'packages'
$nuget = Join-Path $repoRoot 'nuget.exe'

function Write-Step([string] $message) {
    Write-Host "==> $message" -ForegroundColor Cyan
}

Push-Location $repoRoot
try {
    # 1. nuget.exe + .NET Framework reference assemblies ---------------------
    if (-not (Test-Path $nuget)) {
        Write-Step 'Downloading nuget.exe'
        Invoke-WebRequest -Uri 'https://dist.nuget.org/win-x86-commandline/latest/nuget.exe' -OutFile $nuget
    }

    $referencePackages = @(
        'Microsoft.NETFramework.ReferenceAssemblies.net48:1.0.3',
        'Microsoft.NETFramework.ReferenceAssemblies.net461:1.0.3'
    )

    foreach ($entry in $referencePackages) {
        $id, $version = $entry.Split(':')
        $installed = Join-Path $packages "$id.$version"
        if (-not (Test-Path $installed)) {
            Write-Step "Restoring $id $version"
            & $nuget install $id -Version $version -OutputDirectory $packages -NonInteractive
            if ($LASTEXITCODE -ne 0) { throw "nuget install $id failed" }
        }
    }

    # packages.config projects (the WPF host) still need nuget restore.
    Write-Step 'Restoring packages.config dependencies'
    & $nuget restore (Join-Path $repoRoot 'Tricycle.Windows.sln') -NonInteractive -Verbosity quiet
    # nuget.exe reports an error for SDK-style projects it cannot load, but it
    # does restore every packages.config project first. Only fail if the WPF
    # host packages are missing.
    $xamarinForms = Join-Path $packages 'Xamarin.Forms.4.4.0.991864'
    if (-not (Test-Path $xamarinForms)) { throw 'Failed to restore Xamarin.Forms for the Windows host' }

    if ($RestoreOnly) { return }

    # 2. Visual Studio MSBuild ----------------------------------------------
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $msbuild = $null
    if (Test-Path $vswhere) {
        $vsRoot = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -property installationPath
        if ($vsRoot) {
            $candidate = Join-Path $vsRoot 'MSBuild\Current\Bin\MSBuild.exe'
            if (Test-Path $candidate) { $msbuild = $candidate }
        }
    }
    if (-not $msbuild) {
        $candidate = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe'
        if (Test-Path $candidate) { $msbuild = $candidate }
    }
    if (-not $msbuild) { throw 'Visual Studio MSBuild was not found (install VS Build Tools with the .NET desktop workload).' }

    # 3. A .NET SDK that matches VS MSBuild (.NET 8 works with MSBuild 17) ---
    $sdkRoot = $env:TRICYCLE_DOTNET8_ROOT
    if (-not $sdkRoot) {
        foreach ($root in @(
            (Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'),
            'C:\Program Files\dotnet',
            (Join-Path $env:LOCALAPPDATA 'Temp\opencode\dotnet8')
        )) {
            if ($root -and (Test-Path (Join-Path $root 'dotnet.exe'))) {
                $sdks = & (Join-Path $root 'dotnet.exe') --list-sdks 2>$null
                if ($sdks -match '^8\.') { $sdkRoot = $root; break }
            }
        }
    }
    if (-not $sdkRoot) {
        throw 'A .NET 8 SDK is required. Install one (dotnet-install.ps1 -Channel 8.0) and set TRICYCLE_DOTNET8_ROOT.'
    }
    $sdkVersion = (& (Join-Path $sdkRoot 'dotnet.exe') --list-sdks | Where-Object { $_ -match '^8\.' } | Select-Object -First 1)
    $sdkVersion = ($sdkVersion -split '\s+')[0]
    $sdksPath = Join-Path $sdkRoot "sdk\$sdkVersion\Sdks"
    Write-Host "    MSBuild: $msbuild"
    Write-Host "    SDKs:    $sdksPath"

    # 4. Build --------------------------------------------------------------
    $project = Join-Path $repoRoot 'Tricycle.UI.Windows\Tricycle.UI.Windows.csproj'
    Write-Step "Building Tricycle.UI.Windows ($Configuration)"

    $env:MSBuildSDKsPath = $sdksPath
    $env:MSBuildEnableWorkloadResolver = 'false'
    $env:DOTNET_HOST_PATH = Join-Path $sdkRoot 'dotnet.exe'

    & $msbuild $project "/p:Configuration=$Configuration" /p:MSBuildEnableWorkloadResolver=false /v:m /nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

    Write-Step "Output: Tricycle.UI.Windows\bin\$Configuration\Tricycle.exe"
}
finally {
    Pop-Location
}
