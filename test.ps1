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
exit $exitCode
