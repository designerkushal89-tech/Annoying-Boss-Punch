@echo off
setlocal
title Annoying Boss Punch - Boss 3D generator
cd /d "%~dp0"
set "OUT=%~dp0..\..\Assets\_Game\Art\Models\Boss3D"
set "BLENDER="
for /f "delims=" %%B in ('powershell -NoProfile -Command "$c=@(); foreach($r in @($env:ProgramFiles, ${env:ProgramFiles(x86)}, $env:LOCALAPPDATA+'\Programs', 'C:\', 'D:\', 'E:\', 'E:\unity')){ if($r -and (Test-Path $r)){ $c += Get-ChildItem -Path $r -Filter blender.exe -Recurse -Depth 3 -ErrorAction SilentlyContinue } }; ($c | Sort-Object FullName -Descending | Select-Object -First 1).FullName"') do set "BLENDER=%%B"
if not defined BLENDER (
  echo Blender nahi mila. blender.org/download se Blender 4.x install karo, phir ye file dobara chalao.
  pause
  exit /b 1
)
echo Blender: %BLENDER%
echo Boss bana raha hoon... (window ki zarurat nahi, 10-30 second)
"%BLENDER%" --background --factory-startup --python "%~dp0Generate_Boss_Character.py" -- "%OUT%" > "%~dp0boss_generator.log" 2>&1
if exist "%OUT%\AnnoyingBossPunch_Boss.fbx" (
  echo HO GAYA: %OUT%\AnnoyingBossPunch_Boss.fbx
) else (
  echo FAIL hua. Log dekho: %~dp0boss_generator.log
)
pause
