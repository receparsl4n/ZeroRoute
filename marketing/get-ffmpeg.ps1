$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$work=New-Item -ItemType Directory -Force "$PSScriptRoot/work"
$zip=Join-Path $work 'ffmpeg-9.1-essentials_build.zip'
if (!(Test-Path $zip)) {
    Invoke-WebRequest 'https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip' -OutFile $zip
}
if ((Get-FileHash -LiteralPath $zip).Hash -ne 'b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd') {
    throw 'FFmpeg distribution SHA-256 mismatch'
}
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$work.FullName,$true)
& "$work/ffmpeg-9.1-essentials_build/bin/ffmpeg.exe" -version | Select-Object -First 1
