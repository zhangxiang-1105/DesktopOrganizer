$ErrorActionPreference = 'Stop'

$packageDirectory = Split-Path -Parent $PSCommandPath
$installDirectory = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)) 'DesktopOrganizer'
$startMenuDirectory = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::StartMenu)) 'Programs\Desktop Organizer'
$files = @('DesktopOrganizer.exe', 'DesktopOrganizer.Core.dll', 'Uninstall.ps1', 'version.txt')

Get-Process -Name DesktopOrganizer -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force -Path $installDirectory | Out-Null
foreach ($file in $files)
{
    Copy-Item -LiteralPath (Join-Path $packageDirectory $file) -Destination (Join-Path $installDirectory $file) -Force
}

New-Item -ItemType Directory -Force -Path $startMenuDirectory | Out-Null
$shell = New-Object -ComObject WScript.Shell
$applicationShortcut = $shell.CreateShortcut((Join-Path $startMenuDirectory 'Desktop Organizer.lnk'))
$applicationShortcut.TargetPath = Join-Path $installDirectory 'DesktopOrganizer.exe'
$applicationShortcut.WorkingDirectory = $installDirectory
$applicationShortcut.IconLocation = (Join-Path $installDirectory 'DesktopOrganizer.exe') + ',0'
$applicationShortcut.Save()

$uninstallShortcut = $shell.CreateShortcut((Join-Path $startMenuDirectory 'Uninstall Desktop Organizer.lnk'))
$uninstallShortcut.TargetPath = $env:SystemRoot + '\System32\WindowsPowerShell\v1.0\powershell.exe'
$uninstallShortcut.Arguments = '-NoProfile -ExecutionPolicy Bypass -File "' + (Join-Path $installDirectory 'Uninstall.ps1') + '"'
$uninstallShortcut.WorkingDirectory = $installDirectory
$uninstallShortcut.IconLocation = (Join-Path $installDirectory 'DesktopOrganizer.exe') + ',0'
$uninstallShortcut.Save()

$shell.Popup('Desktop Organizer v1.1.0 has been installed. Open it from the Start menu.', 5, 'Desktop Organizer', 64) | Out-Null
