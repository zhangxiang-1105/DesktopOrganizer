$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($PSScriptRoot -match '[^\x00-\x7F]')
{
    $buildLink = 'C:\DesktopOrganizerBuild'
    $buildLinkTarget = if (Test-Path $buildLink) { (Get-Item -LiteralPath $buildLink -Force).Target | Select-Object -First 1 }
    if ($buildLinkTarget -ne $root)
    {
        if (Test-Path $buildLink) { [System.IO.Directory]::Delete($buildLink) }
        New-Item -ItemType Junction -Path $buildLink -Target $root | Out-Null
    }
    & (Join-Path $buildLink 'build\Build-Installer.ps1')
    exit $LASTEXITCODE
}

$version = '1.1.0'
$installerName = 'DesktopOrganizer-v' + $version + '-Setup.exe'
$outputDirectory = Join-Path $root 'dist'
$installerPath = Join-Path $outputDirectory $installerName
$scriptPath = Join-Path $root 'install\DesktopOrganizer.nsi'

$makensisCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'NSIS\makensis.exe'),
    (Join-Path $env:ProgramFiles 'NSIS\makensis.exe')
)
$makensisPath = $makensisCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $makensisPath)
{
    $makensisCommand = Get-Command 'makensis.exe' -ErrorAction SilentlyContinue
    if ($makensisCommand) { $makensisPath = $makensisCommand.Source }
}
if (-not $makensisPath)
{
    throw 'NSIS was not found. Install NSIS 3 and make makensis.exe available on PATH.'
}

& (Join-Path $root 'build\Build-App.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }

New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
& $makensisPath ('/DPROJECT_ROOT=' + $root) ('/DOUTFILE=' + $installerPath) $scriptPath
if ($LASTEXITCODE -ne 0) { throw 'NSIS installer compilation failed.' }
if (-not (Test-Path $installerPath)) { throw 'Installer packaging failed.' }
$global:LASTEXITCODE = 0
Write-Output ('Built ' + $installerPath)
