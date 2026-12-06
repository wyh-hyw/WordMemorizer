# 生成「单词记忆器」应用图标 app.ico（多尺寸 PNG 格式 ICO）
# 图案：蓝色渐变圆角方块 + 白色字母 A
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'app.ico'

function Get-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-IconPng([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    # 蓝色渐变圆角背景
    $rect = New-Object System.Drawing.RectangleF(0, 0, $s, $s)
    $bgPath = Get-RoundedRectPath 0 0 $s $s ([float]($s * 0.22))
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $rect,
        [System.Drawing.Color]::FromArgb(59, 130, 246),
        [System.Drawing.Color]::FromArgb(37, 99, 235),
        45.0)
    $g.FillPath($bgBrush, $bgPath)
    $bgBrush.Dispose()
    $bgPath.Dispose()

    # 白色字母 A（两条斜线 + 横线）
    $penW = [float]($s * 0.10)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $penW)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap   = [System.Drawing.Drawing2D.LineCap]::Round
    $ax = [float]($s * 0.50)   # 顶点 x
    $ay = [float]($s * 0.22)   # 顶点 y
    $blx = [float]($s * 0.26)  # 左下 x
    $bly = [float]($s * 0.80)  # 左下 y
    $brx = [float]($s * 0.74)  # 右下 x
    $bry = [float]($s * 0.80)  # 右下 y
    $g.DrawLine($pen, $ax, $ay, $blx, $bly)
    $g.DrawLine($pen, $ax, $ay, $brx, $bry)
    $g.DrawLine($pen, [float]($s * 0.36), [float]($s * 0.62), [float]($s * 0.64), [float]($s * 0.62))
    $pen.Dispose()

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    $bytes = $ms.ToArray()
    $ms.Dispose()
    return $bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = New-Object 'System.Collections.Generic.List[byte[]]'
foreach ($s in $sizes) {
    $pngs.Add((New-IconPng $s))
}

# 手动组装 ICO（little-endian 字节拼接）
$count = $pngs.Count
$headerSize = 6 + 16 * $count
$totalSize = $headerSize
foreach ($p in $pngs) { $totalSize += $p.Length }

$ico = New-Object byte[] $totalSize
[Array]::Copy([BitConverter]::GetBytes([UInt16]0), 0, $ico, 0, 2)
[Array]::Copy([BitConverter]::GetBytes([UInt16]1), 0, $ico, 2, 2)
[Array]::Copy([BitConverter]::GetBytes([UInt16]$count), 0, $ico, 4, 2)

$offset = $headerSize
for ($i = 0; $i -lt $count; $i++) {
    $pos = 6 + 16 * $i
    $s = $sizes[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $ico[$pos] = [byte]$dim
    $ico[$pos + 1] = [byte]$dim
    $ico[$pos + 2] = 0
    $ico[$pos + 3] = 0
    [Array]::Copy([BitConverter]::GetBytes([UInt16]1), 0, $ico, $pos + 4, 2)
    [Array]::Copy([BitConverter]::GetBytes([UInt16]32), 0, $ico, $pos + 6, 2)
    [Array]::Copy([BitConverter]::GetBytes([UInt32]$pngs[$i].Length), 0, $ico, $pos + 8, 4)
    [Array]::Copy([BitConverter]::GetBytes([UInt32]$offset), 0, $ico, $pos + 12, 4)
    $offset += $pngs[$i].Length
}

$offset = $headerSize
foreach ($p in $pngs) {
    [Array]::Copy($p, 0, $ico, $offset, $p.Length)
    $offset += $p.Length
}

[System.IO.File]::WriteAllBytes($outPath, $ico)
"Generated: $outPath ($($pngs.Count) sizes, $totalSize bytes)"
