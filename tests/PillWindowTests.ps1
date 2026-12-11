# Windows PowerShell (STA). Use an offscreen WPF window and synthetic callbacks only.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
$exe = Join-Path $PSScriptRoot "PillWindowTests-$PID.exe"
try {
    & (Join-Path $PSScriptRoot '..\build.ps1') -OutPath $exe
    [void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}

function Wait-Ui([int]$milliseconds) {
    $frame = [Windows.Threading.DispatcherFrame]::new()
    $timer = [Windows.Threading.DispatcherTimer]::new()
    $timer.Interval = [TimeSpan]::FromMilliseconds($milliseconds)
    $timer.Add_Tick({ $frame.Continue = $false })
    $timer.Start()
    [Windows.Threading.Dispatcher]::PushFrame($frame)
    $timer.Stop()
}

function Show-Sample($code, $source, $age) {
    $sample = [OtpBridge.OtpResult]::new()
    $sample.Code = $code
    $sample.DisplayCode = [OtpBridge.OtpParser]::FormatDisplayCode($code)
    $sample.SourceLabel = $source
    $sample.ReceivedAtUtc = [DateTime]::UtcNow.AddSeconds(-$age)
    $window.ShowOtp($sample)
    $window.Left = -10000
    $window.Top = -10000
    $window.UpdateLayout()
    return $sample
}

$window = [OtpBridge.PillWindow]::new([OtpBridge.AppConfig]::new(), {}, { return $true }, {})
try {
    $first = Show-Sample '014592' 'Messages' 0
    Wait-Ui 300
    $card = $window.Content.Children[1]
    $size = $card.RenderSize
    $row = $card.Child.Children
    $dial = $row[0].Children[1]
    $ring = $dial.Children[0]
    $normal = $ring.Stroke.Color
    if ($window.ShowActivated -or !$window.IsVisible) { throw 'Expected a non-activating window' }
    foreach ($age in 1, 25, 60, 90, 112) {
        $current = Show-Sample '01234567' 'Very long sender name that would overflow' $age
        $arc = $ring.Data.Bounds
        $arc.Inflate($ring.StrokeThickness / 2, $ring.StrokeThickness / 2)
        if (!([Windows.Rect]::new($dial.RenderSize)).Contains($arc)) { throw "Arc exceeds dial at $age seconds" }
        if ($card.RenderSize -ne $size) { throw 'Countdown or sender resized card' }
    }
    if ($ring.Stroke.Color -eq $normal) { throw 'Missing expiry warning' }
    $row[3].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    $window.ShowPastedConfirmationAndHide($current)
    Wait-Ui 180
    if ($card.RenderSize -ne $size) { throw 'Confirmation resized card' }

    $next = Show-Sample 'W9WWWWWW' 'Sample' 0
    $window.ShowPastedConfirmationAndHide($current)
    Wait-Ui 950
    if (!$window.IsVisible -or $card.RenderSize -ne $size) { throw 'Old confirmation affected new code' }
    $window.DismissAnimated()
    Wait-Ui 50
    $last = Show-Sample '1234' '' 0
    Wait-Ui 300
    if (!$window.IsVisible -or $window.Opacity -lt 0.99) { throw 'Interrupted exit hid new code' }
    $last.ReceivedAtUtc = [DateTime]::UtcNow.AddMinutes(-3)
    Wait-Ui 500
    if ($window.IsVisible) { throw 'Expired code stayed visible' }
    Write-Host 'Pill layout, countdown, confirmation, replacement and expiry passed.'
} finally {
    $window.Close()
}
