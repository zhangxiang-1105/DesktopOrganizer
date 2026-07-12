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
    & (Join-Path $buildLink 'build\Test-DesktopHost.ps1')
    exit $LASTEXITCODE
}
$app = Join-Path $root 'DesktopOrganizer\bin\Release\DesktopOrganizer.exe'

$source = @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class DesktopHostProbe {
  public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int count);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
  public static RECT FindVisibleWpfWindow(uint pid) {
    RECT result = new RECT(); bool found = false;
    EnumWindows(delegate(IntPtr h, IntPtr p) {
      uint owner; GetWindowThreadProcessId(h, out owner);
      var name = new System.Text.StringBuilder(256); GetClassName(h, name, name.Capacity);
      if (owner == pid && IsWindowVisible(h) && name.ToString().StartsWith("HwndWrapper")) { GetWindowRect(h, out result); found = true; return false; }
      return true;
    }, IntPtr.Zero);
    if (!found) throw new InvalidOperationException("Desktop host window was not found.");
    return result;
  }
}
'@

Add-Type -TypeDefinition $source
Get-Process -Name DesktopOrganizer -ErrorAction SilentlyContinue | Stop-Process -Force
$process = Start-Process -FilePath $app -PassThru
try {
    Start-Sleep -Seconds 2
    $rect = [DesktopHostProbe]::FindVisibleWpfWindow([uint32]$process.Id)
    if ($rect.Left -ne 0 -or $rect.Top -ne 0) { throw "Expected desktop host at 0,0 but found $($rect.Left),$($rect.Top)." }
    Write-Output "PASS: desktop host starts at the primary-screen origin"
}
finally {
    Get-Process -Id $process.Id -ErrorAction SilentlyContinue | Stop-Process -Force
}
