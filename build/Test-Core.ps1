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
    & (Join-Path $buildLink 'build\Test-Core.ps1')
    exit $LASTEXITCODE
}
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

$output = Join-Path $root 'Tests\CoreBehaviorTests.exe'
$source = Join-Path $root 'Tests\CoreBehaviorTests.cs'
 $coreOutput = Join-Path $root 'Tests\DesktopOrganizer.Core.dll'
$coreSources = Get-ChildItem (Join-Path $root 'DesktopOrganizer\Core') -Filter '*.cs' | Select-Object -ExpandProperty FullName
& $csc '/nologo' '/target:library' ('/out:' + $coreOutput) $coreSources
& $csc '/nologo' '/target:exe' ('/out:' + $output) $source
& $output
exit $LASTEXITCODE
