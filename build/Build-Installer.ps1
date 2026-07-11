$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($PSScriptRoot -match '[^\x00-\x7F]')
{
    $buildLink = 'C:\DesktopOrganizerBuild'
    if (-not (Test-Path $buildLink)) { New-Item -ItemType Junction -Path $buildLink -Target $root | Out-Null }
    & (Join-Path $buildLink 'build\Build-Installer.ps1')
    exit $LASTEXITCODE
}

$version = '1.0.0'
$installerName = 'DesktopOrganizer-v' + $version + '-Setup.exe'
$outputDirectory = Join-Path $root 'dist'
$stagingDirectory = Join-Path $env:TEMP ('DesktopOrganizer-v' + $version + '-Installer')
$appDirectory = Join-Path $root 'DesktopOrganizer\bin\Release'
$installerPath = Join-Path $outputDirectory $installerName
$sedPath = Join-Path $stagingDirectory 'installer.sed'
$installCommandPath = Join-Path $stagingDirectory 'install.cmd'

& (Join-Path $root 'build\Build-App.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }

Remove-Item -LiteralPath $stagingDirectory -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stagingDirectory, $outputDirectory | Out-Null
Copy-Item -LiteralPath (Join-Path $appDirectory 'DesktopOrganizer.exe') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $appDirectory 'DesktopOrganizer.Core.dll') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $root 'install\Install.ps1') -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $root 'install\Uninstall.ps1') -Destination $stagingDirectory -Force
Set-Content -LiteralPath (Join-Path $stagingDirectory 'version.txt') -Value ('Desktop Organizer v' + $version) -Encoding ASCII
Set-Content -LiteralPath $installCommandPath -Value "@echo off`r`npowershell.exe -NoProfile -ExecutionPolicy Bypass -File `"%~dp0Install.ps1`"`r`nexit /b %errorlevel%" -Encoding ASCII

$sed = @"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=0
HideExtractAnimation=1
UseLongFileName=1
InsideCompressed=1
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=
DisplayLicense=
FinishMessage=
TargetName=$installerPath
FriendlyName=Desktop Organizer v$version Setup
AppLaunched=install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles
[Strings]
InstallPrompt=
FinishMessage=
FILE0="DesktopOrganizer.exe"
FILE1="DesktopOrganizer.Core.dll"
FILE2="Install.ps1"
FILE3="Uninstall.ps1"
FILE4="version.txt"
FILE5="install.cmd"
[SourceFiles]
SourceFiles0=$stagingDirectory
[SourceFiles0]
%FILE0%=
%FILE1%=
%FILE2%=
%FILE3%=
%FILE4%=
%FILE5%=
"@
Set-Content -LiteralPath $sedPath -Value $sed -Encoding ASCII
& (Join-Path $env:SystemRoot 'System32\iexpress.exe') /N $sedPath
if (-not (Test-Path $installerPath)) { throw 'Installer packaging failed.' }
$global:LASTEXITCODE = 0
Write-Output ('Built ' + $installerPath)
