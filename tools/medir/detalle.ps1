# Recorta la parte del arma de varias capturas de tools/medir/armas.ps1.  detalle.ps1 -Fotos a_0,b_3
param([string]$Fotos, [string]$Carpeta = "$PSScriptRoot\..\..\artifacts\camaras\armas", [int]$Columnas = 2, [double]$X = 0.4, [double]$Y = 0.42)
Add-Type -AssemblyName System.Drawing
$f = $Fotos.Split(','); $b = New-Object Drawing.Bitmap ($Columnas * 1000), ([int][Math]::Ceiling($f.Count / $Columnas) * 560); $g = [Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'; $k = 0
foreach ($n in $f) { $i = [Drawing.Image]::FromFile((Resolve-Path "$Carpeta\$n.png").Path); $s = New-Object Drawing.Rectangle ([int]($i.Width * $X)), ([int]($i.Height * $Y)), ([int]($i.Width * (1 - $X))), ([int]($i.Height * (1 - $Y))); $g.DrawImage($i, (New-Object Drawing.Rectangle (($k % $Columnas) * 1000), ([int][Math]::Floor($k / $Columnas) * 560), 1000, 560), $s, 'Pixel'); $i.Dispose(); $k++ }
$b.Save("$((Resolve-Path $Carpeta).Path)\detalle.jpg")
