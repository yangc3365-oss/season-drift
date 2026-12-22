$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$testExe = Join-Path $root 'tests\SeasonDriftTests.exe'

Write-Host '=== 1/3 Compiling unit tests ===' -ForegroundColor Cyan
$testSources = @(
    (Join-Path $root 'src\AppLogger.cs'),
    (Join-Path $root 'src\SnowConfig.cs'),
    (Join-Path $root 'src\SnowEngine.cs'),
    (Join-Path $root 'tests\SeasonDriftTests.cs')
)
$testArgs = @(
    '/nologo',
    '/target:exe',
    "/out:$testExe",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\WindowsBase.dll",
    '/r:System.Xaml.dll',
    '/r:System.Web.Extensions.dll'
) + $testSources

& $csc @testArgs
if ($LASTEXITCODE -ne 0) { throw "Unit test compilation failed ($LASTEXITCODE)" }

Write-Host '=== 2/3 Running unit tests ===' -ForegroundColor Cyan
& $testExe
$testCode = $LASTEXITCODE
Remove-Item $testExe -ErrorAction SilentlyContinue
if ($testCode -ne 0) { throw "Unit tests failed ($testCode)" }

Write-Host '=== 3/3 Building SeasonDrift.exe & running UI smoke test ===' -ForegroundColor Cyan
& (Join-Path $root 'build.ps1')
$appExe = Join-Path $root 'SeasonDrift.exe'
$proc = Start-Process -FilePath $appExe -ArgumentList '--smoke-test' -PassThru -Wait
if ($proc.ExitCode -ne 0) {
    throw "UI smoke test failed with exit code $($proc.ExitCode)"
}
Write-Host '[PASS] UI smoke test (--smoke-test) exited cleanly with code 0.' -ForegroundColor Green
