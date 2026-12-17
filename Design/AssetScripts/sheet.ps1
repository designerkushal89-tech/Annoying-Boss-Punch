param([string]$Dir, [string]$Out, [string]$Filter = "*.png", [int]$Cell = 260)
Add-Type -AssemblyName System.Drawing
$files = Get-ChildItem $Dir -Filter $Filter | Sort-Object Name
$cols = 5; $rows = [Math]::Ceiling($files.Count / $cols)
$sheet = New-Object System.Drawing.Bitmap ($cols * $Cell), ($rows * ($Cell + 24))
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::FromArgb(255, 255, 0, 255))   # magenta shows transparency
$font = New-Object System.Drawing.Font "Arial", 11
$i = 0
foreach ($f in $files) {
  $img = [System.Drawing.Image]::FromFile($f.FullName)
  $s = [Math]::Min(($Cell - 10) / $img.Width, ($Cell - 10) / $img.Height)
  $cx = ($i % $cols) * $Cell; $cy = [Math]::Floor($i / $cols) * ($Cell + 24)
  $g.DrawImage($img, $cx + 5, $cy + 5, [int]($img.Width * $s), [int]($img.Height * $s))
  $g.DrawString($f.BaseName, $font, [System.Drawing.Brushes]::Black, $cx + 4, $cy + $Cell + 2)
  $img.Dispose(); $i++
}
$sheet.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
