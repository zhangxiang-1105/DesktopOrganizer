$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$scriptPath = Join-Path $root 'install\DesktopOrganizer.nsi'
$requiredTokens = @(
    '!include "MUI2.nsh"',
    '!define MUI_WELCOMEFINISHPAGE_BITMAP',
    '!insertmacro MUI_PAGE_DIRECTORY',
    'InstallDir "$LOCALAPPDATA\DesktopOrganizer"',
    'WriteUninstaller',
    'organizer.db',
    'Section "Uninstall"'
)

if (-not (Test-Path -LiteralPath $scriptPath))
{
    throw "Installer script is missing: $scriptPath"
}

$content = Get-Content -LiteralPath $scriptPath -Raw
if ($content -match '[^\x00-\x7F]')
{
    throw 'NSIS source must use ASCII text so it compiles consistently on Windows code pages.'
}
foreach ($token in $requiredTokens)
{
    if (-not $content.Contains($token))
    {
        throw "Installer script is missing required declaration: $token"
    }
}

Write-Output 'PASS: NSIS installer defines branded directory-selecting install and data-preserving uninstall behavior'
