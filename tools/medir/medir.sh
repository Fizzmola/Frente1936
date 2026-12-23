#!/usr/bin/env bash
# Mide el C# actual sin abrir el editor de Unity (Git Bash, Windows).
#   bash tools/medir/medir.sh BUILD NOMBRE ESCENARIO [opciones de -benchmark]
# BUILD: carpeta de una build de Windows hecha con el menú «Frente 1936 -> Compilar para Windows».
# Se trabaja sobre una copia: la build original no se toca. Solo cambia el C#; los sombreadores, los recursos y
# los ajustes de proyecto son los de la build. Ocupa la pantalla mientras mide. No lances dos medidas a la vez.
# Variables: CAL (calentamiento, s), SEG (medida, s), W y H (resolución).
set -euo pipefail
cd "$(dirname "$0")/../.."
[ $# -ge 3 ] || { sed -n 2,8p tools/medir/medir.sh; exit 2; }
build=$1 nombre=$2 escenario=$3; shift 3
banco=artifacts/medir/banco res=$PWD/artifacts/medir/res
[ -f "$build/Frente1936.exe" ] || { echo "No hay Frente1936.exe en $build"; exit 1; }
mkdir -p "$res"
[ -f "$banco/Frente1936.exe" ] || { mkdir -p "$banco"; cp -r "$build"/. "$banco"/; }
dotnet build tools/medir -c Release -v q -p:Build="$(cygpath -m "$PWD/$banco")"
cp artifacts/bin/Medir/release/Frente.{Core,Game}.dll "$banco/Frente1936_Data/Managed/"
cp game/Assets/StreamingAssets/Scenarios/* "$banco/Frente1936_Data/StreamingAssets/Scenarios/" 2>/dev/null || true
rm -f "$res/$nombre".{csv,txt,log}
res=$(cygpath -m "$res")
timeout 300 "$banco/Frente1936.exe" -screen-width "${W:-2560}" -screen-height "${H:-1440}" -screen-fullscreen 1 \
  -window-mode borderless -logFile "$res/$nombre.log" -benchmark "$escenario" -seed 7 -warmup "${CAL:-12}" \
  -seconds "${SEG:-50}" -output "$res/$nombre.csv" "$@" >/dev/null 2>&1 || echo "El juego salió con error $?"
cat "$res/$nombre.txt" 2>/dev/null || tail -20 "$res/$nombre.log"
grep -iE "exception|error" "$res/$nombre.log" | sort | uniq -c | head || true
