<#
.SYNOPSIS
    Runs every test project under tests/ and reports which ones failed.

.DESCRIPTION
    Each test project is a console app that exits non-zero on failure. This builds and
    runs them one at a time without deploying the plugin, so it is safe while the game
    is running. Needs tools/setup.ps1 to have been run once.

.PARAMETER Filter
    Only run projects whose name contains this text, for example "Audio".

.PARAMETER SkipPatchSafety
    Skip the native hook audit, which checks hooks against the installed game's interop.

.EXAMPLE
    ./tools/run_tests.ps1
.EXAMPLE
    ./tools/run_tests.ps1 -Filter Exploration
#>
[CmdletBinding()]
param([string]$Filter = '', [switch]$SkipPatchSafety)

$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$projects = @(Get-ChildItem -LiteralPath (Join-Path $repo 'tests') -Directory |
    ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File } |
    Where-Object { $_.BaseName -like "*$Filter*" } |
    Where-Object { -not ($SkipPatchSafety -and $_.BaseName -eq 'LeAccess.PatchSafety.Tests') } |
    Sort-Object BaseName)
if ($projects.Count -eq 0) { throw "No test projects match '$Filter'." }

$failed = @()
$index = 0
foreach ($project in $projects) {
    $index++
    $name = $project.BaseName -replace '^LeAccess\.', '' -replace '\.Tests$', ''
    $output = & dotnet run --project $project.FullName -p:SkipPluginDeployment=true 2>&1
    if ($LASTEXITCODE -eq 0) {
        $summary = @($output | Where-Object { "$_" -match '\S' })[-1]
        Write-Host "[$index/$($projects.Count)] pass  $name  $summary"
    } else {
        $failed += $name
        Write-Host "[$index/$($projects.Count)] FAIL  $name"
        $output | Where-Object { "$_" -notmatch 'NETSDK1138' } | Select-Object -Last 15 | ForEach-Object { Write-Host "    $_" }
    }
}

Write-Host ''
if ($failed.Count -eq 0) {
    Write-Host "All $($projects.Count) test projects passed."
} else {
    Write-Host "$($failed.Count) of $($projects.Count) test projects failed: $($failed -join ', ')"
    exit 1
}
