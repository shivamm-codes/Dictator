Add-Type -AssemblyName System.Drawing

$path = Join-Path $PSScriptRoot 'dictator.ico'
$bitmap = New-Object System.Drawing.Bitmap(256, 256, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.Clear([System.Drawing.Color]::Transparent)

$tile = New-Object System.Drawing.Drawing2D.GraphicsPath
$tile.AddArc(14, 14, 228, 228, 180, 90)
$tile.AddArc(14, 14, 228, 228, 270, 90)
$tile.AddArc(14, 14, 228, 228, 0, 90)
$tile.AddArc(14, 14, 228, 228, 90, 90)
$tile.CloseFigure()
$fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Rectangle(0, 0, 256, 256)),
    ([System.Drawing.Color]::FromArgb(255, 25, 43, 61)),
    ([System.Drawing.Color]::FromArgb(255, 13, 24, 37)),
    45)
$graphics.FillPath($fill, $tile)

$mint = [System.Drawing.Color]::FromArgb(255, 101, 240, 194)
$micBrush = [System.Drawing.SolidBrush]::new($mint)
$pathHelper = [System.Drawing.Drawing2D.GraphicsPath]::new()
$micPen = [System.Drawing.Pen]::new($mint, 12)
$micPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$micPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$graphics.DrawArc($micPen, 72, 77, 112, 110, 0, 180)

$capsule = [System.Drawing.Drawing2D.GraphicsPath]::new()
$capsule.AddArc(98, 47, 60, 60, 180, 90)
$capsule.AddArc(98, 47, 60, 60, 270, 90)
$capsule.AddArc(98, 88, 60, 60, 0, 90)
$capsule.AddArc(98, 88, 60, 60, 90, 90)
$capsule.CloseFigure()
$graphics.FillPath($micBrush, $capsule)
$graphics.DrawLine($micPen, 128, 180, 128, 205)
$graphics.DrawLine($micPen, 104, 207, 152, 207)

$png = [System.IO.MemoryStream]::new()
$bitmap.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $png.ToArray()
$stream = [System.IO.File]::Create($path)
$writer = [System.IO.BinaryWriter]::new($stream)
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]1)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([byte]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]32)
$writer.Write([UInt32]$pngBytes.Length)
$writer.Write([UInt32]22)
$writer.Write($pngBytes)
$writer.Dispose()
$stream.Dispose()
$png.Dispose()
$micPen.Dispose()
$micBrush.Dispose()
$capsule.Dispose()
$pathHelper.Dispose()
$fill.Dispose()
$tile.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
Write-Output "Created $path"
