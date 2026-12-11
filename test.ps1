$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$testExe = Join-Path $root "tests\OtpParserTests.exe"

& $csc /nologo /codepage:65001 /utf8output /target:exe /out:"$testExe" `
    (Join-Path $root "src\OtpParser.cs") `
    (Join-Path $root "tests\OtpParserTests.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed."
}

& $testExe
$exitCode = $LASTEXITCODE
Remove-Item $testExe -ErrorAction SilentlyContinue
if ($exitCode -ne 0) { exit $exitCode }

# Use the .NET Framework WPF runtime even when invoked from PowerShell 7.
& powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File (Join-Path $root "tests\PillWindowTests.ps1")
exit $LASTEXITCODE
