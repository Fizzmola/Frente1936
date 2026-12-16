#!/usr/bin/env bash
# Inicio de cada sesión de Claude Code, en el PC o en la nube (hook SessionStart de .claude/settings.json).
# Trae GitHub y dice qué tarea toca en este entorno. No cambia ramas ni archivos del proyecto.
cd "${CLAUDE_PROJECT_DIR:-$(dirname "$0")/..}" || exit 0
# Un agente lanzado por el gestor ya recibe su tarea y no debe tocar Git.
[ -n "${FRENTE_ORQUESTADOR_HIJO:-}" ] && exit 0

# En la nube no suele haber .NET: se instala con el instalador oficial de Microsoft, una vez por máquina.
if [ "${CLAUDE_CODE_REMOTE:-}" = "true" ] && ! command -v dotnet >/dev/null 2>&1 && [ ! -x "$HOME/.dotnet/dotnet" ]; then
  echo "Instalando el SDK de .NET 10 para las pruebas (solo la primera vez en esta máquina)..."
  if curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh; then
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet" >/dev/null 2>&1 \
      || echo "No se pudo instalar .NET: las pruebas de C# quedarán para GitHub Actions."
  fi
fi
if [ -x "$HOME/.dotnet/dotnet" ]; then
  export PATH="$HOME/.dotnet:$PATH"
  if [ -n "${CLAUDE_ENV_FILE:-}" ]; then
    echo "export PATH=\"$HOME/.dotnet:\$PATH\" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1" >> "$CLAUDE_ENV_FILE"
  fi
fi

for py in python3 python "py -3"; do
  if $py -c "import sys; sys.exit(sys.version_info < (3, 9))" >/dev/null 2>&1; then
    $py tools/orchestrator/gestor.py siguiente
    echo "Flujo: CLAUDE.md, sección 6.8. Empieza con 'gestor.py empezar' y cierra con 'gestor.py cerrar'."
    exit 0
  fi
done
echo "Falta Python 3.9 o posterior: no se pudo consultar la cola."
exit 0
