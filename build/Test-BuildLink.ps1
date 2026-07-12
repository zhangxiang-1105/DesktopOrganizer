$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
foreach ($scriptName in @('Build-App.ps1', 'Build-Installer.ps1', 'Test-Core.ps1', 'Test-DesktopHost.ps1'))
{
    $scriptPath = Join-Path $PSScriptRoot $scriptName
    $content = Get-Content -LiteralPath $scriptPath -Raw
    if (-not $content.Contains('$buildLinkTarget'))
    {
        throw "$scriptName does not verify that C:\DesktopOrganizerBuild targets the current source root."
    }
    if (-not $content.Contains('[System.IO.Directory]::Delete($buildLink)'))
    {
        throw "$scriptName does not remove a stale C:\DesktopOrganizerBuild junction with the junction-safe API."
    }
}

Write-Output 'PASS: non-ASCII path build scripts refresh their ASCII build junction when its target is stale'
