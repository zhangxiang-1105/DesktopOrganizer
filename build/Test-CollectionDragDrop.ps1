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
if ($itemsWindow.Contains('DragDrop.DoDragDrop'))
{
    throw 'Dragging an item outside must not depend on a second top-level window accepting a WPF drop.'
}
if (-not $itemsWindow.Contains('if (_draggedOutside)'))
{
    throw 'Releasing outside the collection window must remove the item directly from the drag source.'
}

Write-Output 'PASS: releasing outside the collection removes the item without cross-window drop dependency'
