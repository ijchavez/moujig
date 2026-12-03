param([Parameter(Mandatory)][string] $OutputPath)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type -Path (Join-Path $PSScriptRoot '../performance/WindowMetrics.cs')
Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class BlockBFixtureNative
{
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool PostMessageW(nint window, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();
}
'@

$form = [Windows.Forms.Form]::new()
$form.Text = 'MouJig Block B.1 disposable fixture'
$button = [Windows.Forms.Button]::new()
$button.Width = 160
$form.Controls.Add($button)
$events = [Collections.Generic.List[object]]::new()
$script:state = 'Running'
$script:source = 'Fixture operator'
$script:case = 'Historical overlap'

function Record($eventName, $before, $after) {
    $events.Add([pscustomobject]@{
        utc = [DateTimeOffset]::UtcNow.ToString('o')
        tick = [Diagnostics.Stopwatch]::GetTimestamp()
        case = $script:case
        origin = $script:source
        event = $eventName
        before = $before
        after = $after
    })
}

$button.add_Click({
    $before = $script:state
    $script:state = if ($before -eq 'Running') { 'Stopped' } else { 'Running' }
    $button.Text = if ($script:state -eq 'Running') { 'Stop session' } else { 'Start session' }
    Record 'Click handled' $before $script:state
})

try {
    $button.Text = 'Stop session'
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    if ([MouJig.Diagnostics.WindowMetrics]::Owner($button.Handle) -ne $PID) { throw 'Unexpected button owner' }

    # The original watchdog checked the caption and then queued BM_CLICK without binding a command.
    $script:source = 'Historical watchdog'
    if ($button.Text -ne 'Stop session' -or -not [BlockBFixtureNative]::PostMessageW($button.Handle, 0x00F5, 0, 0)) {
        throw 'Could not queue the historical button message'
    }
    Record 'BM_CLICK queued' $script:state $null
    $script:source = 'Fixture operator'
    $button.PerformClick()
    $script:source = 'Historical queued message'
    [Windows.Forms.Application]::DoEvents()
    if ($script:state -ne 'Running' -or $events.Count -ne 3) { throw 'Did not reproduce the stale toggle' }

    $script:case = 'Single Stop authority'
    $script:source = 'Fixture operator'
    $button.PerformClick()
    $script:source = 'Passive watchdog'
    [Windows.Forms.Application]::DoEvents()
    Record 'State observed' $script:state $script:state
    if ($script:state -ne 'Stopped' -or $events.Count -ne 5) { throw 'Unexpected command after exclusive Stop' }

    $script:case = 'Hidden UI Automation query'
    $script:source = 'Read-only observer'
    $form.Hide()
    [Windows.Forms.Application]::DoEvents()
    $handle = $form.Handle
    $foreground = [BlockBFixtureNative]::GetForegroundWindow()
    if ([MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($handle)) { throw 'Fixture was not hidden before inspection' }
    $element = [Windows.Automation.AutomationElement]::FromHandle($handle)
    $name = $element.Current.Name
    $result = $element.FindAll([Windows.Automation.TreeScope]::Children, [Windows.Automation.Condition]::TrueCondition)
    [Windows.Forms.Application]::DoEvents()
    $unchanged = -not [MouJig.Diagnostics.WindowMetrics]::IsWindowVisible($handle) -and
        $foreground -eq [BlockBFixtureNative]::GetForegroundWindow()
    Record "Read name '$name' and $($result.Count) children without changing visibility or foreground: $unchanged" 'Hidden' $(if ($unchanged) { 'Hidden' } else { 'Changed' })
    if (-not $unchanged) { throw 'UI Automation query changed visibility or foreground' }
}
finally {
    $form.Dispose()
    [pscustomobject]@{frequency = [Diagnostics.Stopwatch]::Frequency; events = $events} |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $OutputPath
}
