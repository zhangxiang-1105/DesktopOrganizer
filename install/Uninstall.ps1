$ErrorActionPreference = 'Stop'

$installDirectory = Split-Path -Parent $PSCommandPath
$startMenuDirectory = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::StartMenu)) 'Programs\Desktop Organizer'

Get-Process -Name DesktopOrganizer -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item -LiteralPath $startMenuDirectory -Recurse -Force -ErrorAction SilentlyContinue
foreach ($file in @('DesktopOrganizer.exe', 'DesktopOrganizer.Core.dll', 'Uninstall.ps1', 'version.txt'))
{
    Remove-Item -LiteralPath (Join-Path $installDirectory $file) -Force -ErrorAction SilentlyContinue
}

$shell = New-Object -ComObject WScript.Shell
$shell.Popup('Desktop Organizer has been uninstalled. Your collection database was kept.', 5, 'Desktop Organizer', 64) | Out-Null
