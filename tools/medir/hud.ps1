# Capturas con la interfaz (despliegue y partida).  powershell -File tools/medir/hud.ps1 [-Mapa aren_real]
param([string]$Mapa = 'aren_real', [string]$Nombre = 'hud', [string[]]$Mas = @())
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path; $d = "$repo\artifacts\camaras\$Nombre"; New-Item -ItemType Directory -Force $d | Out-Null; Remove-Item "$d\*.png" -ErrorAction Ignore
$p = Start-Process "$repo\artifacts\prueba-unity67\build\windows\Frente1936.exe" -ArgumentList (@('-pantallas', "`"$d`"", '-escenario', $Mapa, '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', '0', '-logFile', "`"$d\log.txt`"") + $Mas) -PassThru
for ($i = 0; $i -lt 90 -and !(Test-Path "$d\5_tercera_persona.png"); $i++) { Start-Sleep 1 }; Start-Sleep 1; if (!$p.HasExited) { Stop-Process -Id $p.Id }
Get-ChildItem $d -Filter *.png | ForEach-Object Name; Select-String "$d\log.txt" -Pattern 'Exception|Shader error' | Select-Object -First 6 | ForEach-Object Line; exit 0
