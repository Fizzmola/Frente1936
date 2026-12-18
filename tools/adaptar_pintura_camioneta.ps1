# Repinta solo el color base de Grab3D Vintage Truck (CC0), sin descargas ni Unity.
# Uso: powershell -File tools/adaptar_pintura_camioneta.ps1 game/Assets/Resources/Vega
# Conserva madera, cromados, luces y goma; JPEG de salida a calidad 92.
param([Parameter(Mandatory = $true)][string]$ResourceDirectory)
Add-Type -AssemblyName System.Drawing
$codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$quality = [System.Drawing.Imaging.Encoder]::Quality
$parameters = [System.Drawing.Imaging.EncoderParameters]::new(1)
$parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new($quality, [long]92)
foreach ($name in @('VegaVintageBody', 'VegaVintageTailgate')) {
    $path = Join-Path $ResourceDirectory ($name + '.jpg')
    $image = [System.Drawing.Bitmap]::FromFile((Resolve-Path $path))
    try {
        for ($y = 0; $y -lt $image.Height; $y++) {
            for ($x = 0; $x -lt $image.Width; $x++) {
                $c = $image.GetPixel($x, $y)
                # El salmón de la chapa tiene azul claro respecto al verde; la madera no.
                if ($c.R -lt $c.G * 1.06 -or $c.B -lt $c.G * 0.79) { continue }
                $v = $c.R * 0.2126 + $c.G * 0.7152 + $c.B * 0.0722
                $r = [Math]::Min(255, [int]($v * 0.62))
                $g = [Math]::Min(255, [int]($v * 0.74))
                $b = [Math]::Min(255, [int]($v * 0.43))
                $image.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, $r, $g, $b))
            }
        }
        $temporary = $path + '.repaint.jpg'
        $image.Save($temporary, $codec, $parameters)
    }
    finally { $image.Dispose() }
    Move-Item -Force $temporary $path
    Write-Output "Pintura oliva: $path"
}
$parameters.Dispose()
