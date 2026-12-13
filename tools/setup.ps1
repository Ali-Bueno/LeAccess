<#
.SYNOPSIS
    One-time per-machine setup for building LeAccess.

.DESCRIPTION
    Finds the Last Epoch install (or uses -GameDir), checks that BepInEx has generated
    the interop assemblies, writes LeAccess.local.props (gitignored) so every project in
    the repo builds against that install, and copies the Tolk speech DLLs into
    references/tolk/ from an installed LeAccess release.

    Prerequisite: install a LeAccess release into the game and launch the game once,
    so BepInEx creates BepInEx/interop/.

.EXAMPLE
    ./tools/setup.ps1
.EXAMPLE
    ./tools/setup.ps1 -GameDir 'E:\Games\Last Epoch'
#>
[CmdletBinding()]
param([string]$GameDir = '')

$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

$SteamAppId = 899770

function Find-GameDir {
    # Steam registers an uninstall entry per installed game with its folder.
    foreach ($root in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall',
                      'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall') {
        try {
            $location = (Get-ItemProperty "$root\Steam App $SteamAppId" -Name InstallLocation -ErrorAction Stop).InstallLocation
            if ($location -and (Test-Path -LiteralPath $location)) { return [IO.Path]::GetFullPath($location) }
        } catch { }
    }
    # Fallback: walk the Steam libraries for the app manifest.
    $steam = $null
    try { $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction Stop).SteamPath } catch { }
    if (-not $steam) { $steam = "${env:ProgramFiles(x86)}\Steam" }
    $libraries = @($steam)
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) {
        foreach ($match in Select-String -LiteralPath $vdf -Pattern '"path"\s+"([^"]+)"') {
            $libraries += $match.Matches[0].Groups[1].Value -replace '\\\\', '\'
        }
    }
    foreach ($library in $libraries | Select-Object -Unique) {
        $manifest = Join-Path $library "steamapps\appmanifest_$SteamAppId.acf"
        if (-not (Test-Path -LiteralPath $manifest)) { continue }
        $installDir = (Select-String -LiteralPath $manifest -Pattern '"installdir"\s+"([^"]+)"').Matches[0].Groups[1].Value
        $candidate = Join-Path $library "steamapps\common\$installDir"
        if (Test-Path -LiteralPath $candidate) { return [IO.Path]::GetFullPath($candidate) }
    }
    return $null
}

if (-not $GameDir) {
    $GameDir = Find-GameDir
    if (-not $GameDir) { throw 'Could not find Last Epoch in any Steam library. Re-run with -GameDir "path to Last Epoch".' }
    Write-Host "Found Last Epoch at $GameDir"
}
$GameDir = [IO.Path]::GetFullPath($GameDir)

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx\interop\LE.dll'))) {
    throw "No BepInEx interop assemblies in $GameDir\BepInEx\interop. Install a LeAccess release (it includes BepInEx), launch the game once, then re-run this script."
}

$props = Join-Path $repo 'LeAccess.local.props'
$escaped = [Security.SecurityElement]::Escape($GameDir)
@"
<Project>
  <!-- Per-machine settings. Gitignored; regenerate with tools/setup.ps1. -->
  <PropertyGroup>
    <GameDir Condition="'`$(GameDir)' == ''">$escaped</GameDir>
  </PropertyGroup>
</Project>
"@ | Set-Content -LiteralPath $props -Encoding UTF8
Write-Host "Wrote $props"

$tolkDir = Join-Path $repo 'references\tolk'
$tolkFiles = @('Tolk.dll', 'TolkDotNet.dll', 'nvdaControllerClient64.dll')
$missing = @($tolkFiles | Where-Object { -not (Test-Path -LiteralPath (Join-Path $tolkDir $_)) })
if ($missing.Count -eq 0) {
    Write-Host 'Tolk already present in references/tolk.'
} else {
    $installed = Join-Path $GameDir 'BepInEx\plugins\LeAccess'
    $unavailable = @($missing | Where-Object { -not (Test-Path -LiteralPath (Join-Path $installed $_)) })
    if ($unavailable.Count -gt 0) {
        throw "Tolk files missing and not found in $installed : $($unavailable -join ', '). Install a LeAccess release into the game, then re-run."
    }
    New-Item -ItemType Directory -Force -Path $tolkDir | Out-Null
    foreach ($name in $missing) { Copy-Item -LiteralPath (Join-Path $installed $name) -Destination $tolkDir }
    Write-Host "Copied $($missing -join ', ') from the installed release into references/tolk."
}

Write-Host 'Setup done. Build with: dotnet build LeAccess/LeAccess.csproj'
