param([switch]$Cpu, [switch]$PreviewOnly)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $null = New-Item -ItemType Directory -Force out
    function Invoke-Encode([string[]]$Options) {
        & ffmpeg -nostdin -hide_banner -loglevel error -y @Options
        if ($LASTEXITCODE) { throw "FFmpeg failed for $($Options[-1])" }
    }
    function Write-Preview([string]$Source, [string]$Name, [int]$Width, [int]$Fps) {
        $filter = "fps=$Fps,scale=$Width" + ':-2:flags=lanczos,split[a][b];[a]palettegen=max_colors=192:reserve_transparent=1[palette];[b][palette]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle'
        Invoke-Encode @('-i',$Source,'-filter_complex',$filter,'-loop','0','-gifflags','+offsetting+transdiff',$Name)
    }
    function Write-Delivery([string]$Source,[string]$Music,[string]$Target,[string]$Layout,[string]$AudioLanguage) {
        $params = @('-i',$Source,'-i',$Music,'-map','0:v:0','-map','1:a:0')
        if ($Layout -eq 'hd') {
            $params += @('-vf','scale=1920:1080:flags=lanczos:in_color_matrix=bt709:out_color_matrix=bt709')
        }
        if ($Layout -eq 'copy') {
            $params += @('-c:v','copy')
        } else {
            if ($Cpu) { $params += @('-c:v','libx264','-crf','16','-preset','fast','-threads','8') }
            else { $params += @('-c:v','h264_nvenc','-preset','p6','-tune','hq','-b:v','13M','-rc','vbr','-cq','16','-multipass','qres','-rc-lookahead','24') }
            $params += @('-pix_fmt','yuv420p','-maxrate','17M','-bufsize','26M','-profile:v','high','-level:v','4.2','-g','120')
        }
        $params += @('-bsf:v','h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=1:video_full_range_flag=0',
            '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-color_range','tv',
            '-c:a','aac','-b:a','256k','-ar','48000','-movflags','+faststart+write_colr',
            '-metadata','title=ZeroRoute | Windows Alpha','-metadata:s:v:0',"language=$AudioLanguage",
            '-metadata:s:a:0','language=zxx',$Target)
        Invoke-Encode $params
        Write-Host "Muxed $Target"
    }
    if (!$PreviewOnly) {
        node score.ts
        if ($LASTEXITCODE) { throw 'Score generation failed' }
        Write-Delivery work/logo.mp4 work/logo.wav out/ZeroRoute-Logo-Animation.mp4 copy und
        foreach ($lang in 'TR','EN') {
            $id = $lang.ToLowerInvariant()
            $v = if ($lang -eq 'TR') { 'tur' } else { 'eng' }
            Write-Delivery "work/film-$id.mp4" work/music.wav "out/ZeroRoute-Trailer-$lang-4K.mp4" copy $v
            Write-Delivery "work/film-$id.mp4" work/music.wav "out/ZeroRoute-Trailer-$lang-1080p.mp4" hd $v
            Write-Delivery "work/reels-$id.mp4" work/music.wav "out/ZeroRoute-Reels-$lang.mp4" vertical $v
        }
    }
    Write-Preview work/preview-tr.mp4 out/ZeroRoute-Preview.gif 1120 20
    Write-Preview work/preview-en.mp4 out/ZeroRoute-Preview-EN.gif 1120 20
    Write-Preview work/preview-tr.mp4 ../docs/images/preview-tr.gif 800 10
    Write-Preview work/preview-en.mp4 ../docs/images/preview-en.gif 800 10
} finally { Pop-Location }
