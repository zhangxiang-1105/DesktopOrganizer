$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$mainWindow = Get-Content -LiteralPath (Join-Path $root 'DesktopOrganizer\MainWindow.cs') -Raw
$itemsWindow = Get-Content -LiteralPath (Join-Path $root 'DesktopOrganizer\ItemsWindow.cs') -Raw

if (-not $mainWindow.Contains('_desktop = new Canvas { AllowDrop = true, Background = Brushes.Transparent };'))
{
    throw 'Desktop drop surface must have a transparent background so empty areas participate in WPF hit testing.'
}
if (-not $itemsWindow.Contains('HorizontalContentAlignment = HorizontalAlignment.Stretch'))
{
    throw 'Collection item canvas must stretch across the visible window before detecting an external drag.'
}

Write-Output 'PASS: collection items can target the full desktop drop surface'
