# build.ps1 - publish DisplaySwitchApp as a single framework-dependent exe.
# Output: publish/DisplaySwitchApp.exe

$ErrorActionPreference = "Stop"

Set-Location $PSScriptRoot

if (Test-Path publish) { Remove-Item -Recurse -Force publish }

dotnet publish DisplaySwitchApp.csproj -c Release -o publish

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ""
Write-Host "Built: $(Resolve-Path publish/DisplaySwitchApp.exe)" -ForegroundColor Green
