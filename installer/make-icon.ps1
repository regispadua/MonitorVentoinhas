Add-Type -AssemblyName System.Drawing

$outIco = 'C:\Users\regis\OpenBot\Agents\agent-e332de40-11d2-4546-ad49-195f8425e021\MonitorVentoinhas\installer\app.ico'
$sizes = 256, 128, 64, 48, 32, 24, 16

function New-FanBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.ScaleTransform(($size / 256.0), ($size / 256.0))

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $r = 56
    $path.AddArc(0, 0, $r, $r, 180, 90)
    $path.AddArc(256 - $r, 0, $r, $r, 270, 90)
    $path.AddArc(256 - $r, 256 - $r, $r, $r, 0, 90)
    $path.AddArc(0, 256 - $r, $r, $r, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(256, 256)),
        [System.Drawing.Color]::FromArgb(255, 37, 99, 235),
        [System.Drawing.Color]::FromArgb(255, 17, 40, 92))
    $g.FillPath($brush, $path)

    # tres pas do ventilador (setores curvos)
    for ($i = 0; $i -lt 3; $i++) {
        $state = $g.Save()
        $g.TranslateTransform(128, 128)
        $g.RotateTransform($i * 120)
        $blade = New-Object System.Drawing.Drawing2D.GraphicsPath
        $first = $true
        for ($a = 4; $a -le 76; $a += 6) {
            $rad = [Math]::PI * $a / 180.0
            $r = 78 + 10 * ($a / 76.0)
            $x = $r * [Math]::Cos($rad)
            $y = $r * [Math]::Sin($rad)
            if ($first) { $blade.AddLine($x, $y, $x, $y); $first = $false }
            else { $blade.AddLine($prevX, $prevY, $x, $y) }
            $prevX = $x; $prevY = $y
        }
        for ($a = 76; $a -ge 22; $a -= 6) {
            $rad = [Math]::PI * $a / 180.0
            $r = 22 + 6 * (($a - 22) / 54.0)
            $x = $r * [Math]::Cos($rad)
            $y = $r * [Math]::Sin($rad)
            $blade.AddLine($prevX, $prevY, $x, $y)
            $prevX = $x; $prevY = $y
        }
        $blade.CloseFigure()
        $b = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(242, 255, 255, 255))
        $g.FillPath($b, $blade)
        $b.Dispose()
        $blade.Dispose()
        $g.Restore($state)
    }

    $hubBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 15, 23, 42))
    $g.FillEllipse($hubBrush, 128 - 18, 128 - 18, 36, 36)
    $hubBrush.Dispose()
    $hubBrush2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 96, 165, 250))
    $g.FillEllipse($hubBrush2, 128 - 8, 128 - 8, 16, 16)
    $hubBrush2.Dispose()

    $brush.Dispose()
    $path.Dispose()
    $g.Dispose()
    return $bmp
}

function Get-IconImageData([System.Drawing.Bitmap]$bmp) {
    $size = $bmp.Width
    $rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $raw = New-Object byte[] ($stride * $size)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $raw, 0, $raw.Length)
    $bmp.UnlockBits($data)

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    # BITMAPINFOHEADER
    $bw.Write([UInt32]40)
    $bw.Write([Int32]$size)
    $bw.Write([Int32]($size * 2))
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]($size * $size * 4))
    $bw.Write([Int32]0)
    $bw.Write([Int32]0)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]0)
    # pixels, bottom-up
    for ($y = $size - 1; $y -ge 0; $y--) {
        $bw.Write($raw, ($y * $stride), ($size * 4))
    }
    # AND mask (1 bit por pixel, linhas alinhadas em 4 bytes)
    $maskRow = [int][Math]::Ceiling($size / 8.0)
    while (($maskRow % 4) -ne 0) { $maskRow++ }
    $mask = New-Object byte[] ($maskRow * $size)
    $bw.Write($mask, 0, $mask.Length)
    $bw.Flush()
    $bytes = $ms.ToArray()
    $bw.Close()
    $ms.Dispose()
    return , $bytes
}

$images = @()
foreach ($size in $sizes) {
    $bmp = New-FanBitmap $size
    $images += , @{ Size = $size; Data = (Get-IconImageData $bmp) }
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($outIco)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $dim = $img.Size
    if ($dim -ge 256) { $dim = 0 }
    $bw.Write([Byte]$dim)
    $bw.Write([Byte]$dim)
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$img.Data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $img.Data.Length
}
foreach ($img in $images) { $bw.Write($img.Data) }
$bw.Flush(); $bw.Close(); $fs.Close()

# previa para conferencia
$icon = New-Object System.Drawing.Icon($outIco, 256, 256)
$preview = $icon.ToBitmap()
$previewPath = 'C:\Users\regis\AppData\Local\Temp\opencode\icone-preview.png'
$preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
$preview.Dispose()
$icon.Dispose()

Write-Host ("Icone: " + $outIco + " (" + (Get-Item $outIco).Length + " bytes)")
Write-Host ("Previa: " + $previewPath)
