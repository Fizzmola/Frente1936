"""Auditoría local no destructiva, sin nombres de usuario, de equipo ni números de serie."""
from __future__ import annotations

import json
import os
import platform
import shutil
import subprocess
from pathlib import Path

CONSULTA_WINDOWS = r"""
$ErrorActionPreference='SilentlyContinue'
$c=Get-CimInstance Win32_Processor | Select-Object -First 1
$o=Get-CimInstance Win32_OperatingSystem
@{cpu=$c.Name.Trim();nucleos=$c.NumberOfCores;hilos=$c.NumberOfLogicalProcessors;
ram_gb=[math]::Round($o.TotalVisibleMemorySize/1MB,1);so=$o.Caption;version_so=$o.Version;
gpu=@(Get-CimInstance Win32_VideoController | ForEach-Object {$_.Name+' (controlador '+$_.DriverVersion+')'})} | ConvertTo-Json -Compress
"""


def actual() -> str:
    """'pc' en el Windows del usuario; 'remoto' en una sesión en la nube.

    FRENTE_ENTORNO=pc|remoto lo fuerza. Claude Code en la nube define CLAUDE_CODE_REMOTE=true.
    """
    forzado = os.environ.get("FRENTE_ENTORNO", "").strip().lower()
    if forzado in ("pc", "remoto"):
        return forzado
    if os.environ.get("CLAUDE_CODE_REMOTE", "").strip().lower() == "true" or os.name != "nt":
        return "remoto"
    return "pc"


def _orden(*argv):
    exe = shutil.which(argv[0])
    if not exe:
        return None
    try:
        p = subprocess.run([exe, *argv[1:]], capture_output=True, text=True, encoding="utf-8",
                           errors="replace", timeout=30)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return p.stdout.strip() if p.returncode == 0 else None


def _linea(*argv):
    s = _orden(*argv)
    return s.splitlines()[0] if s else "no detectado"


def motores() -> dict:
    hallados = {"Unity": [], "Unreal": [], "Godot": []}
    pf = Path(os.environ.get("ProgramFiles", "C:/Program Files"))
    for base, nombre, patron in ((pf / "Unity/Hub/Editor", "Unity", "*/Editor/Unity.exe"),
                                 (pf / "Epic Games", "Unreal", "UE_*/Engine")):
        if base.is_dir():
            hallados[nombre] = sorted(p.relative_to(base).parts[0] for p in base.glob(patron))
    godot = _orden("godot", "--version")
    if godot:
        hallados["Godot"] = [godot.splitlines()[0]]
    return hallados


def auditar(raiz: Path) -> dict:
    d = {"so": platform.system(), "version_so": platform.release(), "cpu": "no detectado",
         "nucleos": None, "hilos": os.cpu_count(), "ram_gb": None, "gpu": []}
    if os.name == "nt":
        try:
            d.update(json.loads(_orden("powershell", "-NoProfile", "-NonInteractive", "-Command", CONSULTA_WINDOWS) or "{}"))
        except ValueError:
            pass
    if isinstance(d["gpu"], str):
        d["gpu"] = [d["gpu"]]
    d["vram"] = _linea("nvidia-smi", "--query-gpu=name,memory.total", "--format=csv,noheader")
    d["disco_libre_gb"] = round(shutil.disk_usage(raiz).free / 1024 ** 3, 1)
    d["herramientas"] = {"Git": _linea("git", "--version"), "Python": platform.python_version(),
                         ".NET SDK": _linea("dotnet", "--version"), "GitHub CLI": _linea("gh", "--version")}
    d["motores"] = motores()
    return d


def informe(d: dict, fecha: str) -> str:
    def v(x):
        return "no detectado" if x in (None, "", []) else x
    filas = [("Sistema", f"{d['so']} {d['version_so']}"), ("Procesador", v(d["cpu"])),
             ("Núcleos / hilos", f"{v(d['nucleos'])} / {v(d['hilos'])}"), ("RAM visible (GB)", v(d["ram_gb"])),
             ("GPU", "; ".join(d["gpu"]) or "no detectado"), ("VRAM (nvidia-smi)", d["vram"]),
             ("Espacio libre (GB)", d["disco_libre_gb"])]
    filas += list(d["herramientas"].items())
    filas += [(k, ", ".join(x) or "no detectado en la ruta habitual") for k, x in d["motores"].items()]
    return ("# Entorno local\n\n> Generado por SETUP.bat el " + fecha + ". Sin datos personales.\n\n"
            "| Elemento | Valor |\n|---|---|\n" + "".join(f"| {a} | {b} |\n" for a, b in filas))
