param([switch]$Check, [switch]$Render)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = '1'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & "$PSScriptRoot/native.ps1"
    dotnet restore ZeroRoute.slnx --locked-mode -p:SelfContained=true
    if ($LASTEXITCODE) { throw 'Restore failed' }
    if ($Check) {
        rustfmt --edition 2024 --check src/core/lib.rs
        if ($LASTEXITCODE) { throw 'rustfmt' }
        dotnet format ZeroRoute.slnx --verify-no-changes --no-restore
        if ($LASTEXITCODE) { throw 'dotnet format' }
        & "$PSScriptRoot/audit.ps1"
    }
    dotnet build ZeroRoute.slnx --no-restore -c Release
    if ($LASTEXITCODE) { throw 'Build failed' }
    $tests = './tests/bin/Release/net10.0-windows/win-x64/Tests.exe'
    & $tests artifacts/benchmark.json
    if ($LASTEXITCODE) { throw 'Tests failed' }
    if ($Render) {
        & $tests --render artifacts/screens
        if ($LASTEXITCODE) { throw 'WPF render failure' }
    }
} finally { Pop-Location }
