param([string]$OutDir)
# Plain UI shapes: white rounded rect (9-slice), white circle, gold star and empty star slot.
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null
function New-Canvas($w, $h) {
  $b = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality; $g.Clear([System.Drawing.Color]::Transparent)
  return @($b, $g)
}
function RoundPath($x, $y, $w, $h, $r) {
  $d = 2 * $r; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
  $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); return $p
}
$c = New-Canvas 128 128; $c[1].FillPath([System.Drawing.Brushes]::White, (RoundPath 0 0 127 127 40)); $c[0].Save("$OutDir/round_rect.png"); $c[1].Dispose(); $c[0].Dispose()
$c = New-Canvas 128 128; $c[1].FillEllipse([System.Drawing.Brushes]::White, 0, 0, 127, 127); $c[0].Save("$OutDir/circle.png"); $c[1].Dispose(); $c[0].Dispose()

function StarPoints($cx, $cy, $ro, $ri) {
  $pts = New-Object 'System.Drawing.PointF[]' 10
  for ($i = 0; $i -lt 10; $i++) {
    $a = -[Math]::PI / 2 + $i * [Math]::PI / 5; $r = if ($i % 2 -eq 0) { $ro } else { $ri }
    $pts[$i] = New-Object System.Drawing.PointF ([float]($cx + $r * [Math]::Cos($a))), ([float]($cy + $r * [Math]::Sin($a)))
  }
  return ,$pts
}
function Star($file, $top, $bottom, $outline) {
  $c = New-Canvas 160 160; $g = $c[1]
  $path = New-Object System.Drawing.Drawing2D.GraphicsPath
  $path.AddPolygon((StarPoints 80 86 74 33))
  $pen = New-Object System.Drawing.Pen $outline, 10; $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
  $g.DrawPath($pen, $path)
  $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, 6, 160, 150), $top, $bottom, 90
  $g.FillPath($brush, $path)
  $shine = New-Object System.Drawing.Drawing2D.GraphicsPath; $shine.AddPolygon((StarPoints 80 86 50 22))
  $g.SetClip($shine); $g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 255, 255, 255))), 0, 0, 160, 80); $g.ResetClip()
  $c[0].Save("$OutDir/$file"); $g.Dispose(); $c[0].Dispose()
}
Star "star.png" ([System.Drawing.Color]::FromArgb(255, 255, 232, 90)) ([System.Drawing.Color]::FromArgb(255, 245, 160, 10)) ([System.Drawing.Color]::FromArgb(255, 40, 34, 70))
Star "star_empty.png" ([System.Drawing.Color]::FromArgb(255, 120, 135, 170)) ([System.Drawing.Color]::FromArgb(255, 80, 92, 125)) ([System.Drawing.Color]::FromArgb(255, 40, 34, 70))
# Padlock badge: navy circle, white shackle and body, navy keyhole.
$c = New-Canvas 128 128; $g = $c[1]
$navy = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 30, 38, 72))
$g.FillEllipse([System.Drawing.Brushes]::White, 0, 0, 127, 127); $g.FillEllipse($navy, 6, 6, 115, 115)
$pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 11
$g.DrawArc($pen, 43, 26, 42, 46, 180, 180); $g.DrawLine($pen, 43, 49, 43, 60); $g.DrawLine($pen, 85, 49, 85, 60)
$g.FillPath([System.Drawing.Brushes]::White, (RoundPath 32 56 64 46 10))
$g.FillEllipse($navy, 57, 66, 14, 14); $g.FillRectangle($navy, 61, 74, 6, 16)
$c[0].Save("$OutDir/lock.png"); $g.Dispose(); $c[0].Dispose()
