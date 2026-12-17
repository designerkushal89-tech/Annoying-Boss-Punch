param([string]$Spec, [string]$SrcDir, [string]$OutDir)
# Spec lines: name|source.png|x|y|w|h|mask   (mask: none | round:<radius> | circle)
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null
foreach ($line in Get-Content $Spec) {
    if ($line.Trim() -eq "" -or $line.StartsWith("#")) { continue }
    $p = $line.Split("|")
    $name = $p[0]; $src = Join-Path $SrcDir $p[1]
    $x = [int]$p[2]; $y = [int]$p[3]; $w = [int]$p[4]; $h = [int]$p[5]; $mask = $p[6]
    $img = [System.Drawing.Image]::FromFile($src)
    $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $path = $null
    if ($mask -like "round:*") {
        $r = [int]$mask.Split(":")[1]; $d = 2 * $r
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddArc(0, 0, $d, $d, 180, 90); $path.AddArc($w - $d - 1, 0, $d, $d, 270, 90)
        $path.AddArc($w - $d - 1, $h - $d - 1, $d, $d, 0, 90); $path.AddArc(0, $h - $d - 1, $d, $d, 90, 90)
        $path.CloseFigure()
    } elseif ($mask -eq "circle") {
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddEllipse(0, 0, $w - 1, $h - 1)
    }
    $dest = New-Object System.Drawing.Rectangle 0, 0, $w, $h
    if ($path -ne $null) {
        $brush = New-Object System.Drawing.TextureBrush $img, ([System.Drawing.Drawing2D.WrapMode]::Clamp), (New-Object System.Drawing.Rectangle $x, $y, $w, $h)
        $g.FillPath($brush, $path)
        $brush.Dispose(); $path.Dispose()
    } else {
        $g.DrawImage($img, $dest, $x, $y, $w, $h, [System.Drawing.GraphicsUnit]::Pixel)
    }
    $out = Join-Path $OutDir ($name + ".png")
    $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose(); $img.Dispose()
    "$name  ${w}x${h}"
}
