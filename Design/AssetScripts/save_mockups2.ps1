# Copies the second batch of mockups (Main Menu / Level Select / Pause sheet, KO-ribbon HUD and level concept art)
# into Design/Mockups. UI screens stay PNG; level concept art is saved as JPG to keep the repo small.
param([string]$src)
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$ui = Join-Path $root "Mockups"
$lv = Join-Path $ui "Levels"
New-Item -ItemType Directory -Force $lv | Out-Null

$uiMap = @{ 9 = "08_Menu_LevelSelect_Pause"; 8 = "09_HUD_KORibbon"; 29 = "10_HUD_Plain" }
$levelMap = @{ 8=15; 11=40; 12=50; 13=36; 14=47; 15=35; 16=12; 17=32; 18=26; 19=39; 20=17; 24=48; 26=20; 27=41; 28=19;
  30=13; 31=14; 32=16; 33=18; 34=22; 35=23; 36=24; 37=28; 38=29; 39=33; 40=38; 41=42; 42=43; 43=44; 44=45; 45=49;
  46=21; 47=34; 48=27; 49=25; 51=31; 52=37; 53=46; 54=30 }

foreach ($k in $uiMap.Keys) { Copy-Item (Join-Path $src "$k.png") (Join-Path $ui ($uiMap[$k] + ".png")) -Force }

$codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq "image/jpeg" }
$params = New-Object System.Drawing.Imaging.EncoderParameters 1
$params.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 82L
foreach ($k in $levelMap.Keys) {
  $img = [System.Drawing.Image]::FromFile((Join-Path $src "$k.png"))
  $out = Join-Path $lv ("Level_{0:D2}.jpg" -f $levelMap[$k])
  $img.Save($out, $codec, $params)
  $img.Dispose()
}
"saved $($uiMap.Count) UI + $($levelMap.Count) level mockups"
