# Texturas de las cajas militares de Poly Haven (CC0). Uso: texturas_cajas_militares.ps1 CARPETA_PH DESTINO
# Tapa los rótulos posteriores a 1936 («7,62 mm M80») y en inglés con pintura de la misma pieza.
param([string]$origen, [string]$destino)
Add-Type -AssemblyName System.Drawing
$codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$q = New-Object Drawing.Imaging.EncoderParameters 1
$q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 90L
function Convert-Map($folder, $file, $name, $patches) {
    $t = New-Object Drawing.Bitmap (Join-Path $origen "$folder/textures/$file")
    $im = New-Object Drawing.Bitmap $t.Width, $t.Height, ([Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [Drawing.Graphics]::FromImage($im)
    $g.DrawImage($t, 0, 0, $t.Width, $t.Height)
    foreach ($p in $patches) {
        $to = New-Object Drawing.Rectangle $p[0], $p[1], $p[2], $p[3]
        $g.DrawImage($t, $to, $p[4], $p[5], $p[6], $p[7], [Drawing.GraphicsUnit]::Pixel)
    }
    $g.Dispose(); $t.Dispose()
    $im.Save((Join-Path $destino $name), $codec, $q); $im.Dispose()
}
Convert-Map 'ammo_box' 'ammo_box_diff_1k.jpg' 'LataMunicion.jpg' @(,@(62, 505, 100, 395, 250, 420, 100, 310))
Convert-Map 'old_military_crate' 'old_military_crate_diff_1k.jpg' 'CajaMilitar.jpg' @(,@(835, 798, 32, 218, 870, 798, 32, 218))
Convert-Map 'vintage_radio_transceiver' 'vintage_radio_transceiver_diff_1k.jpg' 'Radio.jpg' @()
Convert-Map 'vintage_radio_transceiver' 'vintage_radio_transceiver_accessories_diff_1k.jpg' 'RadioAccesorios.jpg' @()
