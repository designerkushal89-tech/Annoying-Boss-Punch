# Draws the white button icons for the Main Menu, Level Select and Pause screens (mockup 08)
# into Assets/_Game/Resources/UI: icon_play, icon_grid, icon_home, icon_restart, icon_back.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path))
$out = Join-Path $root "Assets/_Game/Resources/UI"
$S = 256

function New-Canvas { $b = New-Object System.Drawing.Bitmap $S, $S; $g = [System.Drawing.Graphics]::FromImage($b)
  $g.SmoothingMode = 'AntiAlias'; $g.Clear([System.Drawing.Color]::Transparent); return @($b, $g) }
function Rounded([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $p.AddArc($x, $y, 2*$r, 2*$r, 180, 90); $p.AddArc($x+$w-2*$r, $y, 2*$r, 2*$r, 270, 90)
  $p.AddArc($x+$w-2*$r, $y+$h-2*$r, 2*$r, 2*$r, 0, 90); $p.AddArc($x, $y+$h-2*$r, 2*$r, 2*$r, 90, 90); $p.CloseFigure(); return $p }
# White shape with a navy outline and a soft drop, like the mockup icons.
function Paint($g, $path) {
  $navy = [System.Drawing.Color]::FromArgb(255, 28, 33, 77)
  $shadow = $path.Clone(); $m = New-Object System.Drawing.Drawing2D.Matrix; $m.Translate(0, 8); $shadow.Transform($m)
  $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(90, 0, 0, 40))), $shadow)
  $pen = New-Object System.Drawing.Pen $navy, 18; $pen.LineJoin = 'Round'
  $g.DrawPath($pen, $path)
  $g.FillPath([System.Drawing.Brushes]::White, $path) }
function Save($pair, $name) { $pair[1].Dispose(); $pair[0].Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $pair[0].Dispose() }

# Play: rounded triangle.
$c = New-Canvas; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
$p.AddPolygon([System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 70, 40), (New-Object System.Drawing.PointF 215, 128), (New-Object System.Drawing.PointF 70, 216)))
Paint $c[1] $p; Save $c "icon_play"

# Grid: four rounded squares.
$c = New-Canvas; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
foreach ($xy in @(@(36,36), @(136,36), @(36,136), @(136,136))) { $p.AddPath((Rounded $xy[0] $xy[1] 84 84 18), $false) }
Paint $c[1] $p; Save $c "icon_grid"

# Home: roof + body with a door cut-out.
$c = New-Canvas; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
$p.AddPolygon([System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 128, 30), (New-Object System.Drawing.PointF 236, 128), (New-Object System.Drawing.PointF 200, 128),
  (New-Object System.Drawing.PointF 200, 222), (New-Object System.Drawing.PointF 152, 222), (New-Object System.Drawing.PointF 152, 162), (New-Object System.Drawing.PointF 104, 162),
  (New-Object System.Drawing.PointF 104, 222), (New-Object System.Drawing.PointF 56, 222), (New-Object System.Drawing.PointF 56, 128), (New-Object System.Drawing.PointF 20, 128)))
Paint $c[1] $p; Save $c "icon_home"

# Restart: thick ring with a gap and an arrow head.
# One outline: outer arc clockwise, inner arc back, then the arrow head at the open end pointing anticlockwise.
function Polar([float]$r, [float]$deg) { $a = $deg * [Math]::PI / 180.0; New-Object System.Drawing.PointF ([float](128 + $r * [Math]::Cos($a))), ([float](128 + $r * [Math]::Sin($a))) }
$c = New-Canvas; $pts = New-Object System.Collections.Generic.List[System.Drawing.PointF]
for ($d = -50; $d -le 230; $d += 5) { $pts.Add((Polar 92 $d)) }
for ($d = 230; $d -ge -50; $d -= 5) { $pts.Add((Polar 44 $d)) }
$pts.Add((Polar 16 -50)); $tip = Polar 68 -50; $pts.Add((New-Object System.Drawing.PointF ([float]($tip.X - 0.766*70)), ([float]($tip.Y - 0.643*70)))); $pts.Add((Polar 120 -50))
$p = New-Object System.Drawing.Drawing2D.GraphicsPath; $p.AddPolygon($pts.ToArray())
Paint $c[1] $p; Save $c "icon_restart"

# Back: arrow pointing left.
$c = New-Canvas; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
$p.AddPolygon([System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 24, 128), (New-Object System.Drawing.PointF 118, 38), (New-Object System.Drawing.PointF 118, 92),
  (New-Object System.Drawing.PointF 228, 92), (New-Object System.Drawing.PointF 228, 164), (New-Object System.Drawing.PointF 118, 164), (New-Object System.Drawing.PointF 118, 218)))
Paint $c[1] $p; Save $c "icon_back"
"icons written to $out"
