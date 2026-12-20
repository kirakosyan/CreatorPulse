# Runs on a fresh Windows desktop. Verify the real app, including its second launch.
using namespace System.Windows.Automation

param([Parameter(Mandatory)][string] $AppPath, [string] $PreviewDirectory)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase, System.Windows.Forms, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class PanelTest {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int height, bool paint);
    [DllImport("user32.dll")] public static extern int GetWindowLongW(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint color, out byte alpha, out uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@

Get-ChildItem (Split-Path $AppPath) -File | Where-Object { $_.Extension -in '.xbf', '.pri' } |
    ForEach-Object { Write-Host "Resource $($_.Name) $($_.Length) bytes" }

$settings = Join-Path $env:LOCALAPPDATA 'CreatorPulse\windows-preview.json'
if (Test-Path -LiteralPath $settings) { throw "The smoke test needs a clean preview profile." }

function Wait-PanelState([string] $description, [scriptblock] $condition) {
    $until = [DateTime]::UtcNow.AddSeconds(25)
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "CreatorPulse exited with $($app.ExitCode) while checking $description." }
        if (& $condition) { Write-Host "Verified $description"; return }
        Start-Sleep -Milliseconds 200
    } while ([DateTime]::UtcNow -lt $until)
    throw "Timed out checking $description."
}

function Find-PanelControl([string] $id) {
    $condition = [PropertyCondition]::new([AutomationElement]::AutomationIdProperty, $id)
    $root.FindFirst([TreeScope]::Descendants, $condition)
}

function Start-Panel {
    $previous = $env:CREATORPULSE_SMOKE_TEST
    try {
        $env:CREATORPULSE_SMOKE_TEST = "1"
        $script:app = Start-Process -FilePath $AppPath -WorkingDirectory $env:TEMP -PassThru
    } finally {
        $env:CREATORPULSE_SMOKE_TEST = $previous
    }
    Wait-PanelState 'window startup' { $app.MainWindowHandle -ne [IntPtr]::Zero }
    $script:handle = $app.MainWindowHandle
    $script:root = [AutomationElement]::FromHandle($handle)
    Wait-PanelState 'metric buttons' { $null -ne (Find-PanelControl 'Hours') }
}

# Print just the application window. Never capture the desktop or other windows.
function Save-PanelPreview([string] $name) {
    Wait-PanelState "$name report date visible below the metrics" {
        $footer = Find-PanelControl 'Through'
        $metrics = (Find-PanelControl 'Hours').Current.BoundingRectangle
        $date = $footer.Current.BoundingRectangle
        !$footer.Current.IsOffscreen -and $date.Height -gt 0 -and $metrics.Height -gt 0 -and
            $date.Top -ge $metrics.Bottom -and $date.Bottom -le $root.Current.BoundingRectangle.Bottom
    }
    if (!$PreviewDirectory) { return }
    # The compositor can still be showing the previous frame after UI Automation sees the new layout.
    Start-Sleep -Milliseconds 500
    $null = New-Item -ItemType Directory -Path $PreviewDirectory -Force
    $bounds = $root.Current.BoundingRectangle
    $bitmap = [System.Drawing.Bitmap]::new([int]$bounds.Width, [int]$bounds.Height, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $dc = $graphics.GetHdc()
        try { $printed = [PanelTest]::PrintWindow($handle, $dc, 2) }
        finally { $graphics.ReleaseHdc($dc) }
        if (!$printed) { throw "Could not capture $name." }
        $path = Join-Path (Resolve-Path $PreviewDirectory) "$name.png"
        $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

function Close-Panel {
    if (!$app.CloseMainWindow() -or !$app.WaitForExit(10000) -or $app.ExitCode -ne 0) {
        throw 'The preview did not close cleanly.'
    }
}

function Switch-PanelToggle([string] $id) {
    (Find-PanelControl $id).GetCurrentPattern([TogglePattern]::Pattern).Toggle()
}

try {
    Start-Panel
    Wait-PanelState 'default watch time leader' { (Find-PanelControl 'Video').Current.Name -eq 'The Last Signal' }
    Save-PanelPreview 'Expanded'
    (Find-PanelControl 'Views').GetCurrentPattern([InvokePattern]::Pattern).Invoke()
    Wait-PanelState 'views leader' { (Find-PanelControl 'Video').Current.Name -eq 'Driftwood' }
    if (![PanelTest]::MoveWindow($handle, 40, 45, 640, 405, $true)) { throw 'Window resize failed.' }
    Wait-PanelState 'manual resize' { $root.Current.BoundingRectangle.Width -ge 620 }
    Switch-PanelToggle 'Pin'
    Wait-PanelState 'topmost style' { ([PanelTest]::GetWindowLongW($handle, -20) -band 8) -ne 0 }
    Switch-PanelToggle 'Compact'
    Wait-PanelState 'compact height' { $root.Current.BoundingRectangle.Height -lt 350 }
    Save-PanelPreview 'Compact'
    Close-Panel

    $saved = Get-Content -Raw -LiteralPath $settings | ConvertFrom-Json
    if (!$saved.Compact -or !$saved.AlwaysOnTop -or $saved.ExpandedHeight -ne 405 -or $saved.Metric -ne 1) {
        throw 'Unexpected saved panel state.'
    }
    # Simulate a disconnected display, with the window far outside the virtual desktop.
    $saved.Placement.DisplayId = 987654321
    $saved.Placement.Bounds.X = -50000
    $saved.Opacity = 75
    $saved.Days = 7
    $saved.Theme = 1
    $saved | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $settings -Encoding Ascii

    Start-Panel
    Wait-PanelState 'monitor fallback' { $root.Current.BoundingRectangle.Left -ge -10 }
    Wait-PanelState 'restored pinning' { ([PanelTest]::GetWindowLongW($handle, -20) -band 8) -ne 0 }
    [uint32]$color = 0
    [uint32]$flags = 0
    [byte]$alpha = 0
    if (![PanelTest]::GetLayeredWindowAttributes($handle, [ref]$color, [ref]$alpha, [ref]$flags) -or $alpha -ne 191) {
        throw 'Expected 75% window opacity.'
    }
    Switch-PanelToggle 'Compact'
    Wait-PanelState 'restored period and metric' { (Find-PanelControl 'Video').Current.Name -eq 'White Horizon' }
    Wait-PanelState 'restored expanded height' { $root.Current.BoundingRectangle.Height -ge 380 }
    (Find-PanelControl 'Views').SetFocus()
    Wait-PanelState 'keyboard focus' { [PanelTest]::GetForegroundWindow() -eq $handle }
    [System.Windows.Forms.SendKeys]::SendWait('{TAB}')
    Wait-PanelState 'Tab moves from views to watch hours' { (Find-PanelControl 'Hours').Current.HasKeyboardFocus }
    [System.Windows.Forms.SendKeys]::SendWait(' ')
    Wait-PanelState 'Space selects watch hours' { (Find-PanelControl 'Contribution').Current.Name -eq '984 h' }
    [System.Windows.Forms.SendKeys]::SendWait('^1')
    Wait-PanelState 'Ctrl+1 selects subscribers' { (Find-PanelControl 'Video').Current.Name -eq 'The Last Signal' }
    Save-PanelPreview 'Light'
    Close-Panel
} catch {
    $log = Join-Path $env:TEMP "CreatorPulse-$($app.Id).log"
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log | Write-Host }
    Get-WinEvent -FilterHashtable @{LogName='Application'; StartTime=(Get-Date).AddMinutes(-2)} -ErrorAction SilentlyContinue |
        Where-Object { $_.Message -match 'CreatorPulse.Windows' } | Select-Object -First 3 -ExpandProperty Message | Write-Host
    throw
} finally {
    if ($app -and !$app.HasExited) { $app.Kill() }
    if (Test-Path -LiteralPath $settings) { Remove-Item -LiteralPath $settings }
}
