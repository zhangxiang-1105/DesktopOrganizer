$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $root 'DesktopOrganizer\bin\Release\DesktopOrganizer.exe'

if (-not (Test-Path -LiteralPath $appPath))
{
    throw "Application build not found: $appPath"
}

$expectedResources = @(
    'DesktopOrganizer.Covers.Cover1.png',
    'DesktopOrganizer.Covers.Cover2.png',
    'DesktopOrganizer.Covers.Cover3.jpg',
    'DesktopOrganizer.Covers.Cover4.jpg'
)
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($appPath))
$actualResources = $assembly.GetManifestResourceNames()
foreach ($name in $expectedResources)
{
    if ($actualResources -notcontains $name)
    {
        throw "Missing embedded cover resource: $name"
    }
}

$mainWindowPath = Join-Path $root 'DesktopOrganizer\MainWindow.cs'
$mainWindowSource = Get-Content -Raw -LiteralPath $mainWindowPath
$editMenuIndex = $mainWindowSource.IndexOf('menu.Items.Add(editCover);', [StringComparison]::Ordinal)
$selectMenuIndex = $mainWindowSource.IndexOf('menu.Items.Add(selectCover);', [StringComparison]::Ordinal)
$deleteMenuIndex = $mainWindowSource.IndexOf('menu.Items.Add(delete);', [StringComparison]::Ordinal)
if ($editMenuIndex -lt 0 -or $selectMenuIndex -le $editMenuIndex -or $deleteMenuIndex -le $selectMenuIndex)
{
    throw 'Select cover must appear directly after edit cover and before delete.'
}

$galleryPath = Join-Path $root 'DesktopOrganizer\CoverGalleryWindow.cs'
if (-not (Test-Path -LiteralPath $galleryPath))
{
    throw 'CoverGalleryWindow.cs is missing.'
}
$gallerySource = Get-Content -Raw -LiteralPath $galleryPath
foreach ($name in $expectedResources)
{
    if ($gallerySource.IndexOf($name, [StringComparison]::Ordinal) -lt 0)
    {
        throw "Gallery does not expose embedded cover resource: $name"
    }
}

Write-Output 'Cover gallery verification passed.'
