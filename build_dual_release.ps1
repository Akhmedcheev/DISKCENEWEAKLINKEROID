$ErrorActionPreference = "Stop"

$projectPath = Join-Path $PSScriptRoot "WeakestLink.csproj"
$sourceDir = Join-Path $PSScriptRoot "bin\\Release\\net10.0-windows"
$artifactsRoot = Join-Path $PSScriptRoot "artifacts"
$slotADir = Join-Path $artifactsRoot "live-a"
$slotBDir = Join-Path $artifactsRoot "live-b"
$stamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"

Write-Host "Building Release..."
dotnet build $projectPath -c Release --no-restore -v:minimal

if (-not (Test-Path $sourceDir)) {
    throw "Build output folder not found: $sourceDir"
}

New-Item -ItemType Directory -Force -Path $slotADir | Out-Null
New-Item -ItemType Directory -Force -Path $slotBDir | Out-Null

Get-ChildItem -Force $slotADir | Remove-Item -Recurse -Force
Get-ChildItem -Force $slotBDir | Remove-Item -Recurse -Force

Copy-Item -Path (Join-Path $sourceDir "*") -Destination $slotADir -Recurse -Force
Copy-Item -Path (Join-Path $sourceDir "*") -Destination $slotBDir -Recurse -Force

Set-Content -Path (Join-Path $slotADir "BUILD_INFO.txt") -Value "WeakestLink dual build slot A`r`nBuilt: $stamp"
Set-Content -Path (Join-Path $slotBDir "BUILD_INFO.txt") -Value "WeakestLink dual build slot B`r`nBuilt: $stamp"

Write-Host "Prepared dual Release builds:"
Write-Host "  A: $slotADir"
Write-Host "  B: $slotBDir"
