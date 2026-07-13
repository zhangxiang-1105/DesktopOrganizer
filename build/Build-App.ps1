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
    & (Join-Path $buildLink 'build\Build-App.ps1')
    exit $LASTEXITCODE
}
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$outputDirectory = Join-Path $root 'DesktopOrganizer\bin\Release'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$coreSources = Get-ChildItem (Join-Path $root 'DesktopOrganizer\Core') -Filter '*.cs' | Select-Object -ExpandProperty FullName
$coreOutput = Join-Path $outputDirectory 'DesktopOrganizer.Core.dll'
& $csc '/nologo' '/target:library' ('/out:' + $coreOutput) $coreSources
$coreExitCode = $LASTEXITCODE
if ($coreExitCode -ne 0) { throw 'Core compilation failed.' }
$appSources = Get-ChildItem (Join-Path $root 'DesktopOrganizer') -Filter '*.cs' | Select-Object -ExpandProperty FullName
$appOutput = Join-Path $outputDirectory 'DesktopOrganizer.exe'
$appIcon = Join-Path $root 'DesktopOrganizer\Assets\AnhuiUniversity.ico'
$references = @( (Join-Path $framework 'System.dll'), (Join-Path $framework 'System.Drawing.dll'), (Join-Path $framework 'System.Windows.Forms.dll'), (Join-Path $framework 'System.Xaml.dll'), (Join-Path $wpf 'WindowsBase.dll'), (Join-Path $wpf 'PresentationCore.dll'), (Join-Path $wpf 'PresentationFramework.dll'), $coreOutput)
$referenceArguments = $references | ForEach-Object { '/reference:' + $_ }
$coverResources = @(
    @{ Path = (Join-Path $root 'DesktopOrganizer\Assets\Covers\cover-1.png'); Name = 'DesktopOrganizer.Covers.Cover1.png' },
    @{ Path = (Join-Path $root 'DesktopOrganizer\Assets\Covers\cover-2.png'); Name = 'DesktopOrganizer.Covers.Cover2.png' },
    @{ Path = (Join-Path $root 'DesktopOrganizer\Assets\Covers\cover-3.jpg'); Name = 'DesktopOrganizer.Covers.Cover3.jpg' },
    @{ Path = (Join-Path $root 'DesktopOrganizer\Assets\Covers\cover-4.jpg'); Name = 'DesktopOrganizer.Covers.Cover4.jpg' }
)
$resourceArguments = $coverResources | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_.Path)) { throw ('Missing cover resource: ' + $_.Path) }
    '/resource:' + $_.Path + ',' + $_.Name
}
& $csc '/nologo' '/target:winexe' ('/out:' + $appOutput) ('/win32icon:' + $appIcon) $referenceArguments $resourceArguments $appSources
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
Write-Output ('Built ' + $appOutput)
