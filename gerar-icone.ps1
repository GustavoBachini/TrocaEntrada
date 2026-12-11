# Gera icone.ico (monitor com setas de troca) em vários tamanhos, com imagens PNG dentro do .ico
Add-Type -AssemblyName System.Drawing
$sizes = 16, 20, 24, 32, 48, 64, 256
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $u = $s / 16.0
    # moldura do monitor
    $bezel = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 45, 52, 64))
    $g.FillRectangle($bezel, [float](0.5*$u), [float](1.5*$u), [float](15*$u), [float](10*$u))
    # tela
    $rect = New-Object System.Drawing.RectangleF ([float](1.5*$u)), ([float](2.5*$u)), ([float](13*$u)), ([float](8*$u))
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(255, 64, 156, 255)), ([System.Drawing.Color]::FromArgb(255, 30, 100, 220)), 90
    $g.FillRectangle($grad, $rect)
    # pé
    $g.FillRectangle($bezel, [float](6.5*$u), [float](11.5*$u), [float](3*$u), [float](2*$u))
    $g.FillRectangle($bezel, [float](4*$u), [float](13.5*$u), [float](8*$u), [float](1.5*$u))
    # setas de troca (⇄)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([float]([Math]::Max(1.0, 1.3*$u)))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawLine($pen, [float](4*$u), [float](5*$u), [float](12*$u), [float](5*$u))
    $g.DrawLine($pen, [float](10*$u), [float](3.5*$u), [float](12*$u), [float](5*$u))
    $g.DrawLine($pen, [float](4*$u), [float](8*$u), [float](12*$u), [float](8*$u))
    $g.DrawLine($pen, [float](6*$u), [float](9.5*$u), [float](4*$u), [float](8*$u))
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,$ms.ToArray()
    $bmp.Dispose()
}
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot "icone.ico"), $out.ToArray())
# prévia em PNG para conferir
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot "icone-previa.png"), $pngs[$sizes.Count - 1])
"icone.ico gerado"
