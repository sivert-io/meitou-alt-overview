# Builds the AltOverview mod and copies it into Kenshi's mods folder. Kenshi's folder is -KenshiPath, else KENSHI_PATH, else the Steam default.
param([string]$KenshiPath = $(if ($env:KENSHI_PATH) { $env:KENSHI_PATH } else { "C:\Program Files (x86)\Steam\steamapps\common\Kenshi" }))

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet build -c Release
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed" -ForegroundColor Red; exit $LASTEXITCODE }

$target = Join-Path $KenshiPath "mods\AltOverview"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "bin\Release\net11.0\AltOverview.dll", "meitou.json", "AltOverview.mod" $target -Force
Write-Host "Installed to $target. Enable AltOverview in the launcher's mod list, then press Play (not Continue)." -ForegroundColor Green
