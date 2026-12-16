$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $results = @()
    $inputs = [ordered]@{
        'out/ZeroRoute-Trailer-TR-4K.mp4' = @(3840,2160,2400)
        'out/ZeroRoute-Trailer-EN-4K.mp4' = @(3840,2160,2400)
        'out/ZeroRoute-Trailer-TR-1080p.mp4' = @(1920,1080,2400)
        'out/ZeroRoute-Trailer-EN-1080p.mp4' = @(1920,1080,2400)
        'out/ZeroRoute-Reels-TR.mp4' = @(1080,1920,2400)
        'out/ZeroRoute-Reels-EN.mp4' = @(1080,1920,2400)
        'out/ZeroRoute-Logo-Animation.mp4' = @(1920,1080,360)
        'out/ZeroRoute-Preview.gif' = @(1120,630,160)
        'out/ZeroRoute-Preview-EN.gif' = @(1120,630,160)
        '../docs/images/preview-tr.gif' = @(800,450,80)
        '../docs/images/preview-en.gif' = @(800,450,80)
        'out/ZeroRoute-Thumbnail.png' = @(3840,2160,1)
    }
    foreach ($item in $inputs.Keys) {
        $spec = $inputs[$item]
        $json=ffprobe -v error -show_streams -show_format -of json $item
        if ($LASTEXITCODE) {throw "Unrecognized media $item"}
        $info = $json | ConvertFrom-Json
        $v = $info.streams[0]
        if ($v.width -ne $spec[0] -or $v.height -ne $spec[1]) {throw "Wrong size $item"}
        if ($item.EndsWith('.mp4')) {
            $a = $info.streams[1]
            $length = $spec[2]/60
            if ($v.codec_name -ne 'h264' -or $v.avg_frame_rate -ne '60/1' -or $v.r_frame_rate -ne '60/1' -or
                $v.pix_fmt -ne 'yuv420p' -or $v.color_space -ne 'bt709' -or $v.color_primaries -ne 'bt709' -or
                [int]$v.nb_frames -ne $spec[2] -or $a.codec_name -ne 'aac' -or $a.channels -ne 2 -or $a.sample_rate -ne '48000' -or
                [Math]::Abs([double]$v.duration-$length) -gt 0.002 -or [Math]::Abs([double]$a.duration-$length) -gt 0.025) {
                throw "Wrong stream parameters $item"
            }
        } elseif ($item.EndsWith('.gif')) {
            if ($v.codec_name -ne 'gif' -or [int]$v.nb_frames -ne $spec[2] -or [double]$v.duration -ne 8) {throw "GIF error $item"}
        } elseif ($v.codec_name -ne 'png') {throw "Image mismatch $item"}
        & ffmpeg -nostdin -v error -xerror -i $item -map 0:v:0 -map '0:a?' -f null -
        if ($LASTEXITCODE) {throw "Decode failure $item"}
        $results += [ordered]@{File=$item; Width=$v.width; Height=$v.height; Codec=$v.codec_name;
            Frames=$spec[2]; Duration=$v.duration; Fps=$v.avg_frame_rate; Audio=$info.streams[1].codec_name;
            Size=(Get-Item $item).Length; SHA256=(Get-FileHash $item).Hash.ToLowerInvariant(); Decoded=$true}
        Write-Host "Decoded $item"
    }
    $results | ConvertTo-Json | Set-Content out/Verification.json -Encoding utf8NoBOM
    $results | Where-Object { $_.File.StartsWith('out/') } | ForEach-Object {
        $_.SHA256 + '  ' + (Split-Path $_.File -Leaf)
    } | Set-Content out/SHA256SUMS.txt -Encoding utf8NoBOM
} finally { Pop-Location }
