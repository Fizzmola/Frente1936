"""Ensayo de relevo con agentes REALES y agotamiento de cuota FORZADO.

Usa un repositorio desechable: Claude hace la primera mitad, el gestor actúa
como si hubiera agotado la cuota y Codex termina. No demuestra que se detecte
una cuota real, solo que el relevo conserva código, rama y tarea.
"""
from __future__ import annotations

import json
import os
import shutil
import subprocess
import tempfile
import uuid
from pathlib import Path

import cola as C
import proveedores as P

TAREA = {
    "id": "F00-001", "titulo": "Ensayo de relevo", "prioridad": 1, "dependencias": [], "perfil": "LIGERO",
    "objetivo": "Si NO existe parte1.txt: crea solo parte1.txt con el texto 'primera' y devuelve PARTIAL. "
                "Si YA existe parte1.txt: no lo toques, crea parte2.txt con el texto 'segunda' y devuelve DONE.",
    "fuera_de_alcance": "Cualquier otro archivo.", "archivos_previstos": ["parte1.txt", "parte2.txt"], "pruebas": [],
    "aceptacion": [{"tipo": "archivo", "ruta": "parte1.txt", "texto": "primera mitad conservada"},
                   {"tipo": "archivo", "ruta": "parte2.txt", "texto": "segunda mitad"}],
    "estado": "PENDIENTE",
}


def _borrar(ruta):
    def forzar(f, p, _):  # Windows marca los objetos de Git como solo lectura
        os.chmod(p, 0o700)
        f(p)
    shutil.rmtree(ruta, onerror=forzar)


def relevo(gestor):
    """(bool, detalle)."""
    # No tempfile.mkdtemp: en Windows, Python 3.13 le da un permiso de «solo el propietario» y lo que
    # escribe Codex desde el usuario de su sandbox queda ilegible para el gestor. Se heredan los de TEMP.
    base = Path(tempfile.gettempdir()) / f"frente-relevo-{os.getpid()}-{uuid.uuid4().hex[:8]}"
    base.mkdir()
    base = base.resolve()
    try:
        return _relevo(gestor, base)
    except Exception as e:  # el ensayo informa; no debe tumbar SETUP
        return False, f"error durante el ensayo: {type(e).__name__}: {gestor.redactar(str(e))[:200]}"
    finally:
        registros = base / ".orchestrator/logs"
        if registros.is_dir():  # se conservan para diagnosticar el ensayo
            destino = gestor.local / "logs/ensayo"
            shutil.rmtree(destino, ignore_errors=True)
            shutil.copytree(registros, destino)
        try:
            _borrar(base)
        except OSError:
            pass  # carpeta temporal; Windows la limpiará


def _relevo(gestor, raiz):
    (raiz / "tools/orchestrator").mkdir(parents=True)
    (raiz / "docs").mkdir()
    shutil.copy(gestor.raiz / "tools/orchestrator/config.json", raiz / "tools/orchestrator")
    shutil.copy(gestor.raiz / "docs/models.json", raiz / "docs")
    for ruta, texto in (("CLAUDE.md", "Repositorio de ensayo. Haz solo lo que pide la microtarea.\n"),
                        ("AGENTS.md", "Haz solo lo que pide la microtarea.\n"), (".gitignore", "/.orchestrator/\n*.tmp\n"),
                        ("docs/STATUS.md", "<!-- AUTO -->\n<!-- /AUTO -->\n")):
        (raiz / ruta).write_text(texto, encoding="utf-8")
    C.guardar(raiz / "docs/BACKLOG.json", {"esquema": 1, "tareas": [C.completar(json.loads(json.dumps(TAREA)))]})
    for orden in (["init", "-q", "-b", "main"], ["config", "user.name", "Ensayo"],
                  ["config", "user.email", "ensayo@example.invalid"], ["config", "commit.gpgsign", "false"],
                  ["add", "-A"], ["commit", "-q", "-m", "base"]):
        subprocess.run(["git", *orden], cwd=raiz, check=True, capture_output=True)
    C.escribir_atomico(raiz / ".orchestrator/local.json", json.dumps(
        {"configurado": True, "modelos_verificados": gestor.equipo().get("modelos_verificados", {})}))

    mensajes, llamadas, original = [], [], P.invocar
    g = type(gestor)(raiz, decir=mensajes.append)
    g.cfg["exigir_configuracion_compartida"] = False  # repositorio desechable, sin remoto
    g.lim.update(max_tareas=1, intentos_correctivos=1, minutos_por_intento=10)

    def con_cuota_forzada(eleccion, *a, **k):
        r = original(eleccion, *a, **k)
        llamadas.append((eleccion.proveedor, r.clase, g.repo.rama(), (raiz / "parte1.txt").is_file()))
        if len(llamadas) == 1 and r.clase == "PARTIAL":
            r.clase, r.mensaje, r.ambito = "QUOTA_EXHAUSTED", "cuota forzada por el ensayo", "*"
        return r

    P.invocar = con_cuota_forzada
    try:
        g.ejecutar()
    finally:
        P.invocar = original
    if [x[0] for x in llamadas] != ["claude", "codex"]:
        return False, f"secuencia inesperada: {[x[:2] for x in llamadas]}; {g.redactar(str(mensajes[-1:]))[:200]}"
    if not llamadas[0][3]:
        return False, "Claude no dejó la primera mitad"
    if llamadas[0][2] != llamadas[1][2]:
        return False, "cambió la rama durante el relevo"
    t = g.cola()["tareas"][0]
    if t["estado"] != "HECHA" or g.repo.rama() != "develop":
        return False, (f"la tarea terminó como {t['estado']} en la rama {g.repo.rama()}; "
                       f"último mensaje: {g.redactar(' | '.join(mensajes[-3:]))[:400]}")
    if (raiz / "parte1.txt").read_text(encoding="utf-8").strip() != "primera":
        return False, "se alteró el trabajo del primer agente"
    return True, "mismo código, rama y tarea; integrado en develop"
