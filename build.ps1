param(
    [string]$OutPath = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fw "csc.exe"
$outExe = if ([string]::IsNullOrWhiteSpace($OutPath)) { Join-Path $root "OtpBridge.exe" } else { $OutPath }

$outDir = Split-Path -Parent $outExe
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$sources = @(
    (Join-Path $root "src\Config.cs"),
    (Join-Path $root "src\OtpParser.cs"),
    (Join-Path $root "src\HttpBridgeServer.cs"),
    (Join-Path $root "src\InputInjector.cs"),
    (Join-Path $root "src\PillWindow.cs"),
    (Join-Path $root "src\TrayApp.cs")
)

$argsList = @(
    "/nologo",
    "/codepage:65001",
    "/utf8output",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$outExe",
    "/win32manifest:$(Join-Path $root 'app.manifest')",
    "/reference:$fw\WPF\PresentationFramework.dll",
    "/reference:$fw\WPF\PresentationCore.dll",
    "/reference:$fw\WPF\WindowsBase.dll",
    "/reference:$fw\System.Xaml.dll",
    "/reference:$fw\System.Windows.Forms.dll",
    "/reference:$fw\System.Drawing.dll",
    "/reference:$fw\System.Web.Extensions.dll"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built $outExe successfully." -ForegroundColor Green
