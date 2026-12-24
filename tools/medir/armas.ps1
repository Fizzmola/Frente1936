# Láminas de las armas en primera persona.  powershell -File tools/medir/armas.ps1 [-Nombre armas] [-Lista a,b] [-Fases 0.3,0.5]
param([string]$Nombre = 'armas', [string]$Lista = '', [string]$Fases = '', [int]$Columnas = 6, [int]$Ancho = 420, [string]$Escenario = 'training')
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path; $d = "$repo\artifacts\camaras\$Nombre"; New-Item -ItemType Directory -Force $d | Out-Null; Remove-Item "$d\*.png", "$d\hoja*.jpg" -ErrorAction Ignore
$a = @('-armas', "`"$d`"", '-escenario', $Escenario, '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-logFile', "`"$d\log.txt`"")
if ($Lista) { $a += @('-lista', $Lista) }; if ($Fases) { $a += @('-fases', $Fases) }
$p = Start-Process "$repo\artifacts\prueba-unity67\build\windows\Frente1936.exe" -ArgumentList $a -PassThru
if (!$p.WaitForExit(170000)) { Stop-Process -Id $p.Id; 'CORTADO' }
Add-Type -AssemblyName System.Drawing
$f = @(Get-ChildItem $d -Filter *.png | Sort-Object LastWriteTime); $alto = [int]($Ancho * 9 / 16); $filas = 7; $por = $Columnas * $filas
for ($h = 0; $h * $por -lt $f.Count; $h++) {
    $n = [Math]::Min($por, $f.Count - $h * $por); $b = New-Object Drawing.Bitmap ($Columnas * $Ancho), ([int][Math]::Ceiling($n / $Columnas) * $alto); $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'
    for ($k = 0; $k -lt $n; $k++) { $i = [Drawing.Image]::FromFile($f[$h * $por + $k].FullName); $g.DrawImage($i, ($k % $Columnas) * $Ancho, [int][Math]::Floor($k / $Columnas) * $alto, $Ancho, $alto); $i.Dispose(); if ($k % $Columnas -eq 0) { $g.DrawString($f[$h * $por + $k].BaseName, (New-Object Drawing.Font 'Arial', 12), [Drawing.Brushes]::Yellow, 4, [int][Math]::Floor($k / $Columnas) * $alto + 4) } }
    $b.Save("$d\hoja$h.jpg", [Drawing.Imaging.ImageFormat]::Jpeg)
}
"$($f.Count) capturas"; Select-String "$d\log.txt" -Pattern 'Exception|Shader error' | Select-Object -First 6 | ForEach-Object Line; exit 0
