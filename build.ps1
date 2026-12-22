$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$outExe = Join-Path $root 'SeasonDrift.exe'

if (-not (Test-Path $csc)) {
    throw "Could not find .NET Framework 4.x compiler at: $csc"
}

$sources = @(
    (Join-Path $root 'src\AssemblyInfo.cs'),
    (Join-Path $root 'src\AppLogger.cs'),
    (Join-Path $root 'src\NativeMethods.cs'),
    (Join-Path $root 'src\SnowConfig.cs'),
    (Join-Path $root 'src\SnowEngine.cs'),
    (Join-Path $root 'src\SettingsWindow.cs'),
    (Join-Path $root 'src\OverlayWindow.cs'),
    (Join-Path $root 'src\Program.cs')
)

$compileArgs = @(
    '/nologo',
    '/optimize+',
    '/target:winexe',
    "/out:$outExe",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\WindowsBase.dll",
    '/r:System.Xaml.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll'
) + $sources

& $csc @compileArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$item = Get-Item $outExe
Write-Host ("Built successfully: {0} ({1:N1} KB)" -f $item.FullName, ($item.Length / 1KB)) -ForegroundColor Green
