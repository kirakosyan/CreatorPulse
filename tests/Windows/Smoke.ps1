# Verify the real app twice on an interactive Windows desktop.
using namespace System.Windows.Automation

param([Parameter(Mandatory)][string] $AppPath, [string] $PreviewDirectory)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase, System.Windows.Forms, System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot 'PanelTest.cs')

Get-ChildItem (Split-Path $AppPath) -File | Where-Object { $_.Extension -in '.xbf', '.pri' } |
    ForEach-Object { Write-Host "Resource $($_.Name) $($_.Length) bytes" }

# Both launches share a disposable profile and leave the user's panel settings alone.
$profileDirectory = Join-Path $env:TEMP "CreatorPulse-$([Guid]::NewGuid().ToString('N'))"
$settings = Join-Path $profileDirectory 'windows-preview.json'

function Wait-PanelState([string] $description, [scriptblock] $condition) {
    $until = [DateTime]::UtcNow.AddSeconds(25)
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "CreatorPulse exited with $($app.ExitCode) while checking $description." }
        if (& $condition) { Write-Host "Verified $description"; return }
        Start-Sleep -Milliseconds 200
    } while ([DateTime]::UtcNow -lt $until)
    if (!$root) { throw "Timed out checking $description." }
    $bounds = $root.Current.BoundingRectangle
    $focused = $root.FindFirst([TreeScope]::Descendants, [PropertyCondition]::new(
        [AutomationElement]::HasKeyboardFocusProperty, $true))
    throw "Timed out checking $description. Bounds: $bounds. Panel focus: $($focused.Current.AutomationId)."
}

function Find-PanelControl([string] $id) {
    $condition = [PropertyCondition]::new([AutomationElement]::AutomationIdProperty, $id)
    $root.FindFirst([TreeScope]::Descendants, $condition)
}

function Wait-PanelSize([string] $step, [int] $width, [int] $height) {
    Wait-PanelState "$step ($width x $height at $dpi DPI)" {
        $bounds = $root.Current.BoundingRectangle
        $bounds.Width -eq $width -and $bounds.Height -eq $height
    }
}

function Start-Panel {
    $script:app = $null
    $script:root = $null
    $previous = $env:CREATORPULSE_SMOKE_TEST
    try {
        $env:CREATORPULSE_SMOKE_TEST = "1"
        $script:app = Start-Process -FilePath $AppPath -WorkingDirectory $profileDirectory -PassThru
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

function Send-PanelKey([System.Windows.Forms.Keys] $key, [System.Windows.Forms.Keys] $modifier = 'None') {
    [PanelTest]::PressKey($handle, [int]$key, [int]$modifier)
}

$null = New-Item -ItemType Directory -Path $profileDirectory
try {
    Start-Panel
    Wait-PanelState 'default watch time leader' { (Find-PanelControl 'Video').Current.Name -eq 'The Last Signal' }
    Save-PanelPreview 'Expanded'
    (Find-PanelControl 'Views').GetCurrentPattern([InvokePattern]::Pattern).Invoke()
    Wait-PanelState 'views leader' { (Find-PanelControl 'Video').Current.Name -eq 'Driftwood' }
    # TransformPattern, UI Automation bounds and saved placements all use physical pixels.
    $dpi = [PanelTest]::GetDpiForWindow($handle)
    if (!$dpi) { throw 'Could not determine the panel DPI.' }
    $scale = $dpi / 96.0
    $width = [Math]::Round(640 * $scale)
    $expandedHeight = [Math]::Round(405 * $scale)
    $compactHeight = [Math]::Round(224 * $scale)
    $transform = $root.GetCurrentPattern([TransformPattern]::Pattern)
    $transform.Move([Math]::Round(40 * $scale), [Math]::Round(45 * $scale))
    $transform.Resize($width, $expandedHeight)
    Wait-PanelSize 'manual resize' $width $expandedHeight
    Switch-PanelToggle 'Pin'
    Wait-PanelState 'topmost style' { ([PanelTest]::GetWindowLongW($handle, -20) -band 8) -ne 0 }
    Switch-PanelToggle 'Compact'
    Wait-PanelSize 'compact panel' $width $compactHeight
    Save-PanelPreview 'Compact'
    Close-Panel

    $saved = Get-Content -Raw -LiteralPath $settings | ConvertFrom-Json
    if (!$saved.Compact -or !$saved.AlwaysOnTop -or $saved.Metric -ne 1 -or
        $saved.ExpandedHeight -ne $expandedHeight -or $saved.Placement.Bounds.Height -ne $compactHeight -or
        $saved.Placement.Bounds.Width -ne $width) {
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
    Wait-PanelState 'monitor fallback' { $root.Current.BoundingRectangle.Left -ge 0 }
    Wait-PanelSize 'restored compact panel' $width $compactHeight
    Wait-PanelState 'restored pinning' { ([PanelTest]::GetWindowLongW($handle, -20) -band 8) -ne 0 }
    [uint32]$color = 0
    [uint32]$flags = 0
    [byte]$alpha = 0
    if (![PanelTest]::GetLayeredWindowAttributes($handle, [ref]$color, [ref]$alpha, [ref]$flags) -or $alpha -ne 191) {
        throw 'Expected 75% window opacity.'
    }
    Switch-PanelToggle 'Compact'
    Wait-PanelState 'restored period and metric' { (Find-PanelControl 'Video').Current.Name -eq 'White Horizon' }
    Wait-PanelSize 'restored expanded panel' $width $expandedHeight
    (Find-PanelControl 'Views').SetFocus()
    Wait-PanelState 'keyboard focus on views' {
        [PanelTest]::GetForegroundWindow() -eq $handle -and (Find-PanelControl 'Views').Current.HasKeyboardFocus
    }
    Send-PanelKey Tab
    Wait-PanelState 'Tab moves from views to watch hours' { (Find-PanelControl 'Hours').Current.HasKeyboardFocus }
    Send-PanelKey Tab ShiftKey
    Wait-PanelState 'Shift+Tab returns to views' { (Find-PanelControl 'Views').Current.HasKeyboardFocus }
    Send-PanelKey Tab
    Wait-PanelState 'Tab returns to watch hours' { (Find-PanelControl 'Hours').Current.HasKeyboardFocus }
    Send-PanelKey Space
    Wait-PanelState 'Space selects watch hours' { (Find-PanelControl 'Contribution').Current.Name -eq '984 h' }
    Send-PanelKey D1 ControlKey
    Wait-PanelState 'Ctrl+1 selects subscribers' { (Find-PanelControl 'Video').Current.Name -eq 'The Last Signal' }
    Save-PanelPreview 'Light'
    Send-PanelKey D2 ControlKey
    Wait-PanelState 'Ctrl+2 selects views' { (Find-PanelControl 'Views').Current.Name.EndsWith(', selected') }
    Send-PanelKey D3 ControlKey
    Wait-PanelState 'Ctrl+3 selects watch hours' { (Find-PanelControl 'Hours').Current.Name.EndsWith(', selected') }
    Close-Panel
} catch {
    $log = Join-Path $env:TEMP "CreatorPulse-$($app.Id).log"
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log | Write-Host }
    Get-WinEvent -FilterHashtable @{LogName='Application'; StartTime=(Get-Date).AddMinutes(-2)} -ErrorAction SilentlyContinue |
        Where-Object { $_.Message -match 'CreatorPulse.Windows' } | Select-Object -First 3 -ExpandProperty Message | Write-Host
    throw
} finally {
    if ($app -and !$app.HasExited) { $app.Kill(); $app.WaitForExit() }
    if (Test-Path -LiteralPath $settings) { Remove-Item -LiteralPath $settings }
    [IO.Directory]::Delete($profileDirectory)
}
