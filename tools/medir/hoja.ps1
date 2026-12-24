# Junta las capturas de una carpeta en una sola imagen; con -Contra, antes a la izquierda y después a la derecha.
#   powershell -File tools/medir/hoja.ps1 -Carpeta artifacts/camaras/despues [-Contra artifacts/camaras/antes] [-Ancho 900]
param([string]$Carpeta, [string]$Contra = '', [int]$Ancho = 900, [string]$Filtro = '*.png', [string]$Salida = '')
Add-Type -AssemblyName System.Drawing
$f = @(Get-ChildItem $Carpeta -Filter $Filtro | Sort-Object Name)
if ($Contra) { $f = @($f | ForEach-Object { $o = Join-Path $Contra $_.Name; if (Test-Path $o) { Get-Item $o; $_ } }) }
if (!$f.Count) { 'Sin capturas'; exit 1 }
$i = [Drawing.Image]::FromFile($f[0].FullName); $alto = [int]($Ancho * $i.Height / $i.Width); $i.Dispose()
$h = New-Object Drawing.Bitmap ($Ancho * 2), ([int][Math]::Ceiling($f.Count / 2) * $alto)
$g = [Drawing.Graphics]::FromImage($h); $g.InterpolationMode = 'HighQualityBicubic'
for ($k = 0; $k -lt $f.Count; $k++) { $i = [Drawing.Image]::FromFile($f[$k].FullName); $g.DrawImage($i, ($k % 2) * $Ancho, [int][Math]::Floor($k / 2) * $alto, $Ancho, $alto); $i.Dispose() }
if (!$Salida) { $Salida = Join-Path $Carpeta 'hoja.jpg' }
$c = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$q = New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 88L
$h.Save([IO.Path]::GetFullPath((Join-Path (Get-Location) $Salida)), $c, $q); $Salida
