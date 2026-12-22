param(
    [string]$Version = '1.3.1'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $root 'build.ps1')

$distDir = Join-Path $root 'dist'
$stageDir = Join-Path $distDir "SeasonDrift-v$Version-win-x64"
$zipPath = Join-Path $distDir "SeasonDrift-v$Version-win-x64.zip"

if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

$filesToInclude = @(
    'SeasonDrift.exe',
    'start-seasondrift.bat',
    'config.json',
    'README.md',
    'README_EN.md',
    'LICENSE'
)

foreach ($f in $filesToInclude) {
    $src = Join-Path $root $f
    if (Test-Path $src) {
        Copy-Item $src -Destination (Join-Path $stageDir $f) -Force
    }
}

Compress-Archive -Path (Join-Path $stageDir '*') -DestinationPath $zipPath -Force
Remove-Item $stageDir -Recurse -Force

$zipItem = Get-Item $zipPath
Write-Host ("Release package ready: {0} ({1:N1} KB)" -f $zipItem.FullName, ($zipItem.Length / 1KB)) -ForegroundColor Cyan
