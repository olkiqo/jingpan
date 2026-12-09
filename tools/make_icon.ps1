Add-Type -AssemblyName System.Drawing
$size = 256
$bmp = New-Object System.Drawing.Bitmap $size, $size
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

function RoundRect($x, $y, $w, $h, $r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$bg = RoundRect 10 10 236 236 54
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point 0, 0),
    (New-Object System.Drawing.Point 256, 256),
    [System.Drawing.Color]::FromArgb(255, 18, 58, 46),
    [System.Drawing.Color]::FromArgb(255, 9, 19, 18))
$g.FillPath($brush, $bg)
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 53, 224, 161)), 7
$g.DrawPath($pen, $bg)

# shield
$shield = New-Object System.Drawing.Drawing2D.GraphicsPath
$shield.AddPolygon(@(
    (New-Object System.Drawing.Point 128, 44),
    (New-Object System.Drawing.Point 194, 72),
    (New-Object System.Drawing.Point 186, 156),
    (New-Object System.Drawing.Point 128, 210),
    (New-Object System.Drawing.Point 70, 156),
    (New-Object System.Drawing.Point 62, 72)
))
$shieldBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point 80, 50),
    (New-Object System.Drawing.Point 180, 210),
    [System.Drawing.Color]::FromArgb(255, 64, 240, 180),
    [System.Drawing.Color]::FromArgb(255, 24, 170, 126))
$g.FillPath($shieldBrush, $shield)

# sparkle inside shield
$white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 8, 24, 20))
$spark = New-Object System.Drawing.Drawing2D.GraphicsPath
$spark.AddPolygon(@(
    (New-Object System.Drawing.Point 128, 82),
    (New-Object System.Drawing.Point 139, 118),
    (New-Object System.Drawing.Point 174, 130),
    (New-Object System.Drawing.Point 139, 142),
    (New-Object System.Drawing.Point 128, 178),
    (New-Object System.Drawing.Point 117, 142),
    (New-Object System.Drawing.Point 82, 130),
    (New-Object System.Drawing.Point 117, 118)
))
$g.FillPath($white, $spark)
$g.FillEllipse($white, 160, 92, 14, 14)
$g.FillEllipse($white, 88, 168, 10, 10)

$g.Dispose()

$pngPath = 'C:\Users\peshi\Documents\deepseek-harness\default-workspace\jingpan\assets\app.png'
New-Item -ItemType Directory -Force (Split-Path $pngPath) | Out-Null
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$png = [System.IO.File]::ReadAllBytes($pngPath)
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]1)
$bw.Write([Byte]0); $bw.Write([Byte]0); $bw.Write([Byte]0); $bw.Write([Byte]0)
$bw.Write([UInt16]1); $bw.Write([UInt16]32)
$bw.Write([UInt32]$png.Length); $bw.Write([UInt32]22)
$bw.Write($png)
$bw.Flush()
[System.IO.File]::WriteAllBytes('C:\Users\peshi\Documents\deepseek-harness\default-workspace\jingpan\assets\app.ico', $ms.ToArray())
$bw.Dispose(); $ms.Dispose(); $bmp.Dispose()
Write-Output "icon written"
