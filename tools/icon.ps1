# Render the path-only logo at native icon sizes.
Add-Type -AssemblyName PresentationCore,WindowsBase
[xml]$svg = Get-Content "$PSScriptRoot/../assets/logo.svg" -Raw
$sizes = 16,24,32,48,64,128,256
$file = [IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot/../assets/oldwinai.ico"))
$file.Write([int]65536)
$file.Write([int16]$sizes.Count)
$offset = 6 + 16*$sizes.Count
$images = @()
foreach ($size in $sizes) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $context = $visual.RenderOpen()
    $context.PushTransform([Windows.Media.ScaleTransform]::new($size/128,$size/128))
    foreach ($path in $svg.svg.path) {
        $brush = [Windows.Media.BrushConverter]::new().ConvertFromString($path.fill)
        $context.DrawGeometry($brush,$null,[Windows.Media.Geometry]::Parse($path.d))
    }
    $context.Pop()
    $context.Close()
    $target = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $target.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($target))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    $images += ,$stream.ToArray()
    $file.Write([int](($size%256)*257))
    $file.Write([int]2097153)
    $file.Write([int]$stream.Length)
    $file.Write([int]$offset)
    $offset += $stream.Length
}
foreach ($bytes in $images) { $file.Write($bytes) }
$file.Close()
