# Makes the flat background of cut-out UI art transparent (flood fill from the border, with a soft edge):
# Resources/UI/logo.png for the Main Menu and the Resources/UI/Gloves icons for the Pause banner.
# Originals are kept in Design/Mockups/opaque so the script can be re-run with another tolerance.
param([int]$tolerance = 26)
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class LogoKey {
  public static Bitmap Run(Bitmap src, int tol) {
    int w = src.Width, h = src.Height;
    Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
    using (Graphics g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, w, h);
    BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    byte[] px = new byte[d.Stride * h]; Marshal.Copy(d.Scan0, px, 0, px.Length);
    int s = d.Stride;
    // Background colour = average of four points just inside the corners (icons have transparent rounded corners).
    int ix = Math.Max(2, w / 9), iy = Math.Max(2, h / 9);
    int[] cx = { ix, w - 1 - ix, ix, w - 1 - ix }, cy = { iy, iy, h - 1 - iy, h - 1 - iy }; double br = 0, bg = 0, bb = 0;
    for (int i = 0; i < 4; i++) { int o = cy[i] * s + cx[i] * 4; bb += px[o]; bg += px[o + 1]; br += px[o + 2]; }
    br /= 4; bg /= 4; bb /= 4;
    Func<int, double> dist = o => Math.Sqrt(Math.Pow(px[o + 2] - br, 2) + Math.Pow(px[o + 1] - bg, 2) + Math.Pow(px[o] - bb, 2));
    bool[] seen = new bool[w * h]; var q = new Queue<int>();
    for (int x = 0; x < w; x++) { q.Enqueue(x); q.Enqueue((h - 1) * w + x); }
    for (int y = 0; y < h; y++) { q.Enqueue(y * w); q.Enqueue(y * w + w - 1); }
    while (q.Count > 0) {
      int p = q.Dequeue(); if (seen[p]) continue; seen[p] = true;
      int x = p % w, y = p / w, o = y * s + x * 4; double dd = px[o + 3] < 10 ? 0 : dist(o);
      if (dd > tol * 2.2) continue;   // part of the logo: stop
      double a = dd <= tol ? 0 : (dd - tol) / (tol * 1.2);
      px[o + 3] = (byte)Math.Min(px[o + 3], (int)(255 * Math.Max(0, Math.Min(1, a))));
      if (dd > tol) continue;          // soft edge pixel: keep but do not spread through it
      if (x > 0) q.Enqueue(p - 1); if (x < w - 1) q.Enqueue(p + 1); if (y > 0) q.Enqueue(p - w); if (y < h - 1) q.Enqueue(p + w);
    }
    Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); return b;
  }
}
"@
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path))
$ui = Join-Path $root "Assets/_Game/Resources/UI"
$backups = Join-Path $root "Design/Mockups/opaque"
New-Item -ItemType Directory -Force $backups | Out-Null
$files = @(Join-Path $ui "logo.png") + (Get-ChildItem (Join-Path $ui "Gloves") -Filter "glove_*.png" | ForEach-Object { $_.FullName })
foreach ($path in $files) {
  $backup = Join-Path $backups ([System.IO.Path]::GetFileName($path))
  if (-not (Test-Path $backup)) { Copy-Item $path $backup }
  $src = [System.Drawing.Bitmap]::FromFile($backup)
  $tol = if ($path -like "*glove_*") { $tolerance + 14 } else { $tolerance }
  $out = [LogoKey]::Run($src, $tol); $src.Dispose()
  $out.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $out.Dispose()
}
"keyed $($files.Count) images"
