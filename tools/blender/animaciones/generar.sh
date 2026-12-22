#!/bin/bash
# Genera los lotes en paralelo y los audita. generar.sh <raíz con art/> <carpeta de salida> <carpeta de informes> [lotes]
cd "$(dirname "$0")"
B=$(ls ~/Herramientas/blender-5.3.1-windows-x64/blender.exe ~/Herramientas/blender-5.3.1-windows-x64/*/blender.exe 2>/dev/null | head -1)
mkdir -p "$2" "$3"
N=(x 01_locomocion_posturas 02_fusil_cerrojo 03_familias_armas 04_granadas_reacciones_clases)
for i in ${4:-1 2 3 4}; do
  ( "$B" -b --factory-startup --python-exit-code 1 -P anim_lote$i.py -- "$1" "$2/${N[$i]}.blend" > "$3/lote$i.log" 2>&1 \
    && "$B" -b --factory-startup --python-exit-code 1 -P anim_auditoria.py -- "$2/${N[$i]}.blend" "$3/${N[$i]}.json" > "$3/aud$i.log" 2>&1 ) &
done; wait
grep -hE "^LOTE|  IK|AUDITORIA|Error|File \"" "$3"/*.log
