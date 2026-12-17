param([string]$Src, [string]$OutDir)
# Glove skin icons (v3). Blue, Yellow, Star and Flame are cut cleanly from the top row of the Skins mockup.
# The other six are recoloured from the blue / yellow glove (hue shift of saturated glove pixels;
# the glossy highlight inside the glove is tinted to match), so no icon carries a baked lock or check badge.
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null
$img = [System.Drawing.Bitmap]::FromFile($Src)
$CW = 141; $CH = 136
function Cut($tx, $ty) { return $img.Clone((New-Object System.Drawing.Rectangle ($tx + 12), ($ty + 14), $CW, $CH), [System.Drawing.Imaging.PixelFormat]::Format32bppArgb) }

function ToHsv($c) {
  $r = $c.R / 255.0; $g = $c.G / 255.0; $b = $c.B / 255.0
  $mx = [Math]::Max($r, [Math]::Max($g, $b)); $mn = [Math]::Min($r, [Math]::Min($g, $b)); $d = $mx - $mn
  $h = 0.0
  if ($d -gt 0) {
    if ($mx -eq $r) { $h = 60 * ((($g - $b) / $d) % 6) } elseif ($mx -eq $g) { $h = 60 * ((($b - $r) / $d) + 2) } else { $h = 60 * ((($r - $g) / $d) + 4) }
  }
  if ($h -lt 0) { $h += 360 }
  $s = if ($mx -gt 0) { $d / $mx } else { 0 }
  return @($h, $s, $mx)
}
function FromHsv($h, $s, $v, $a) {
  $s = [Math]::Max(0.0, [Math]::Min(1.0, [double]$s)); $v = [Math]::Max(0.0, [Math]::Min(1.0, [double]$v)); $h = (($h % 360) + 360) % 360
  $c = $v * $s; $x = $c * (1 - [Math]::Abs((($h / 60) % 2) - 1)); $m = $v - $c
  switch ([int][Math]::Floor($h / 60)) { 0 { $r=$c;$g=$x;$b=0 } 1 { $r=$x;$g=$c;$b=0 } 2 { $r=0;$g=$c;$b=$x } 3 { $r=0;$g=$x;$b=$c } 4 { $r=$x;$g=0;$b=$c } default { $r=$c;$g=0;$b=$x } }
  return [System.Drawing.Color]::FromArgb($a, [int](($r + $m) * 255), [int](($g + $m) * 255), [int](($b + $m) * 255))
}

# Recolour: glove pixels are saturated pixels in [hueMin,hueMax]; highlight pixels are pale pixels enclosed
# by glove pixels on the same row (upper part only, so the white cuff stripes stay white).
function Recolor($bmp, $hueMin, $hueMax, $newHue, $satMul, $valMul, $tintHighlight) {
  $out = $bmp.Clone()
  $w = $bmp.Width; $h = $bmp.Height
  $glove = New-Object 'bool[,]' $w, $h
  for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) {
    $hsv = ToHsv ($bmp.GetPixel($x, $y))
    if ($hsv[1] -gt 0.55 -and $hsv[0] -ge $hueMin -and $hsv[0] -le $hueMax) { $glove[$x, $y] = $true }
  } }
  for ($y = 0; $y -lt $h; $y++) {
    $first = -1; $last = -1
    for ($x = 0; $x -lt $w; $x++) { if ($glove[$x, $y]) { if ($first -lt 0) { $first = $x }; $last = $x } }
    for ($x = 0; $x -lt $w; $x++) {
      $c = $bmp.GetPixel($x, $y); $hsv = ToHsv $c
      if ($glove[$x, $y]) {
        $out.SetPixel($x, $y, (FromHsv $newHue ($hsv[1] * $satMul) ($hsv[2] * $valMul) $c.A))
      } elseif ($tintHighlight -and $y -lt 75 -and $first -ge 0 -and $x -gt $first -and $x -lt $last) {
        $out.SetPixel($x, $y, (FromHsv $newHue ([Math]::Min(1.0, $hsv[1] * 0.5 + 0.08)) $hsv[2] $c.A))
      }
    }
  }
  return $out
}

function Save-Rounded($bmp, $path, $radius) {
  $w = $bmp.Width; $h = $bmp.Height; $d = 2 * $radius
  $o = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($o)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.Clear([System.Drawing.Color]::Transparent)
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddArc(0, 0, $d, $d, 180, 90); $p.AddArc($w - $d - 1, 0, $d, $d, 270, 90)
  $p.AddArc($w - $d - 1, $h - $d - 1, $d, $d, 0, 90); $p.AddArc(0, $h - $d - 1, $d, $d, 90, 90); $p.CloseFigure()
  $brush = New-Object System.Drawing.TextureBrush $bmp
  $g.FillPath($brush, $p)
  $o.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $brush.Dispose(); $p.Dispose(); $g.Dispose(); $o.Dispose()
}

$blue = Cut 793 242; $yellow = Cut 964 242; $star = Cut 1136 242; $flame = Cut 1307 242
Save-Rounded $blue (Join-Path $OutDir "glove_blue.png") 22
Save-Rounded $yellow (Join-Path $OutDir "glove_yellow.png") 22
Save-Rounded $star (Join-Path $OutDir "glove_star.png") 22
Save-Rounded $flame (Join-Path $OutDir "glove_flame.png") 22
$variants = @(
  @("glove_red", $blue, 195, 250, 358, 1.0, 0.95), @("glove_green", $blue, 195, 250, 118, 0.95, 0.85),
  @("glove_pink", $blue, 195, 250, 328, 0.72, 1.05), @("glove_ice", $blue, 195, 250, 186, 0.62, 1.12),
  @("glove_shadow", $blue, 195, 250, 230, 0.35, 0.42), @("glove_gold", $yellow, 30, 65, 41, 1.0, 0.97))
foreach ($v in $variants) {
  $r = Recolor $v[1] $v[2] $v[3] $v[4] $v[5] $v[6] $true
  Save-Rounded $r (Join-Path $OutDir ($v[0] + ".png")) 22
  $r.Dispose(); $v[0]
}
$blue.Dispose(); $yellow.Dispose(); $star.Dispose(); $flame.Dispose(); $img.Dispose()
