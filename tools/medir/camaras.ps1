# Seis cámaras fijas de la Plaza Mayor: capturas sin soldados y, con -Fps, medida con 64 combatientes.
#   powershell -File tools/medir/camaras.ps1 -Nombre antes [-Fps] [-Mapa aren_1936] [-Calidad 0..3] [-Camaras "nombre,x,y,alto,rumbo,cabeceo;..."]
param([string]$Nombre = 'antes', [string]$Mapa = 'aren_real', [int]$Calidad = 2, [string]$Camaras = '', [switch]$Fps, [int]$Segundos = 30,
    [string]$Exe = "$PSScriptRoot\..\..\artifacts\prueba-unity67\build\windows\Frente1936.exe", [int]$Ancho = 1920, [int]$Alto = 1080, [string[]]$Mas = @())
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path; $d = "$repo\artifacts\camaras\$Nombre"; New-Item -ItemType Directory -Force $d | Out-Null
$a = @('-benchmark', $Mapa, '-view', 'fijas', '-calidad', "$Calidad", '-screen-width', "$Ancho", '-screen-height', "$Alto", '-screen-fullscreen', '0')
if ($Camaras) { $a += @('-camaras', "`"$Camaras`"") }
if ($Fps) { $a += @('-warmup', '8', '-seconds', "$Segundos", '-output', "`"$d\fps.csv`"", '-logFile', "`"$d\fps.log`"") }
else { Remove-Item "$d\*.png" -ErrorAction Ignore; $a += @('-warmup', '4', '-seconds', '9', '-apagar', 'soldados', '-capturas', "`"$d`"", '-output', "`"$d\capturas.csv`"", '-logFile', "`"$d\capturas.log`"") }
$p = Start-Process (Resolve-Path $Exe).Path -ArgumentList ($a + $Mas) -PassThru
# Si el juego falla al montar el mapa se corta enseguida, sin esperar al límite.
$log = if ($Fps) { "$d\fps.log" } else { "$d\capturas.log" }
for ($i = 0; $i -lt 75 -and !$p.WaitForExit(1000); $i++) { if ((Test-Path $log) -and (Select-String $log -Pattern 'Exception:' -Quiet)) { Start-Sleep 1; break } }
if (!$p.HasExited) { Stop-Process -Id $p.Id; 'CORTADO' }
if ($Fps) { Get-Content "$d\fps.txt" -Encoding UTF8 } else { Get-ChildItem $d -Filter *.png | ForEach-Object Name }
Select-String "$d\*.log" -Pattern 'Exception|Shader error' | Select-Object -First 6 | ForEach-Object Line
exit 0
