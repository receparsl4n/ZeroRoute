$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$root = Split-Path $PSScriptRoot -Parent
[xml]$logo = Get-Content "$root/assets/branding/mark.svg" -Raw
$null = New-Item -ItemType Directory -Force "$root/assets/icons"
$sizes = 16,24,32,48,64,128,256
$w = [IO.BinaryWriter]::new([IO.File]::Create("$root/assets/icons/ZeroRoute.ico"))
$offset = 6 + 16*$sizes.Count
$w.Write([uint16]0)
$w.Write([uint16]1)
$w.Write([uint16]$sizes.Count)
$buffers = @()
foreach($size in $sizes) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($size/64,$size/64))
    $dc.DrawRoundedRectangle([Windows.Media.Brush]$logo.svg.rect.fill,$null,[Windows.Rect]::new(0,0,64,64),15,15)
    foreach ($p in $logo.svg.path) { $dc.DrawGeometry([Windows.Media.Brush]$p.fill, $null, [Windows.Media.Geometry]::Parse($p.d)) }
    $dc.Pop()
    $dc.Close()
    $bmp = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = [IO.MemoryStream]::new()
    $enc.Save($ms)
    $buffers += ,$ms.ToArray()
    $w.Write([byte]($size%256))
    $w.Write([byte]($size%256))
    $w.Write([uint16]0)
    $w.Write([uint16]1)
    $w.Write([uint16]32)
    $w.Write([int]$ms.Length)
    $w.Write([int]$offset)
    $offset += $ms.Length
    $ms.Dispose()
}
foreach ($bytes in $buffers) { $w.Write($bytes) }
$w.Dispose()
