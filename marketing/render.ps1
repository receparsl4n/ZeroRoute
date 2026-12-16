param([switch]$Refresh, [switch]$Cpu, [switch]$CheckOnly, [switch]$KeepMasters)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_NOLOGO='1'
$oldPath=$env:PATH
$oldEncoder=$env:ZR_ENCODER
Push-Location $PSScriptRoot
try {
    $null=New-Item -Type Directory -Force work,out
    $fflab=Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts/media-tools/ffg/ffmpeg-9.1-essentials_build/bin'
    if (Test-Path "$fflab/ffmpeg.exe") { $env:PATH="$fflab;$env:PATH" }
    if (Test-Path "work/ffmpeg-9.1-essentials_build/bin/ffmpeg.exe") { $env:PATH="$PSScriptRoot/work/ffmpeg-9.1-essentials_build/bin;$env:PATH" }
    if (!(Get-Command ffmpeg.exe -ErrorAction SilentlyContinue) -or !(Get-Command ffprobe.exe -ErrorAction SilentlyContinue)) {
        throw 'Missing FFmpeg. Run marketing/get-ffmpeg.ps1 first.'
    }
    if ($CheckOnly) { & "$PSScriptRoot/verify.ps1"; return }
    if (!(Get-Command node.exe -ErrorAction SilentlyContinue)) {throw 'Node.js with native TypeScript support required'}
    if ($Refresh -and $KeepMasters) {throw 'Refresh requires re-rendering the masters'}
    if ($Refresh) {
        & ../scripts/build.ps1 -Check
        & ../tests/bin/Release/net10.0-windows/win-x64/Tests.exe --footage assets/app
        if ($LASTEXITCODE) {throw 'Unable to capture desktop'}
    }
    if (!$KeepMasters) {
        $env:ZR_ENCODER=if ($Cpu) {'cpu'} else {'nvenc'}
        dotnet restore Studio.csproj --locked-mode
        if ($LASTEXITCODE) {throw 'Restore failed'}
        dotnet build Studio.csproj -c Release --no-restore
        if ($LASTEXITCODE) {throw 'Studio build failed'}
        function Write-Scene([string[]]$Params) {
            & ./bin/Release/net10.0-windows/win-x64/ZeroRoute.Studio.exe @Params
            if ($LASTEXITCODE) {throw "Render failed for $($Params[4])"}
        }
        Write-Scene @('still','en',3840,2160,'out/ZeroRoute-Thumbnail.png',0,'cover')
        foreach ($l in 'tr','en') {
            Write-Scene @('silent',$l,3840,2160,"work/film-$l.mp4",40,'film')
            Write-Scene @('silent',$l,1080,1920,"work/reels-$l.mp4",40,'film')
            Write-Scene @('silent',$l,1440,810,"work/preview-$l.mp4",8,'preview')
        }
        Write-Scene @('silent','en',1920,1080,'work/logo.mp4',6,'logo')
    }
    & "$PSScriptRoot/finish.ps1" -Cpu:$Cpu
    & "$PSScriptRoot/verify.ps1"
} finally {
    $env:PATH=$oldPath
    $env:ZR_ENCODER=$oldEncoder
    Pop-Location
}
