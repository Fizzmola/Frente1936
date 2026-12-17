"""Adaptadores de Claude Code y Codex CLI.

- El prompt viaja por stdin y los argumentos como lista: nunca hay shell.
- El entorno del hijo se limpia de claves de API para no generar gasto.
- La clasificación se basa en eventos de error de la CLI, no en lo que el
  agente escriba en su respuesta.
"""
from __future__ import annotations

import json
import os
import re
import shutil
import signal
import subprocess
import sys
import tempfile
import time
from dataclasses import dataclass, field
from datetime import datetime, timedelta
from pathlib import Path

CLASES = ("DONE", "PARTIAL", "TEST_FAILED", "QUOTA_EXHAUSTED", "AUTH_REQUIRED", "MODEL_UNAVAILABLE",
          "TRANSIENT_ERROR", "APPROVAL_REQUIRED", "SAFETY_REFUSAL", "UNKNOWN")
MARCA_HIJO = "FRENTE_ORQUESTADOR_HIJO"
# Credenciales facturables, proveedores alternativos y tokens que el hijo no necesita.
RE_ENTORNO_PROHIBIDO = re.compile(
    r"^(ANTHROPIC_.*|CLAUDE_CODE_USE_.*|OPENAI_.*|CODEX_API_KEY|AZURE_OPENAI_.*|AWS_.*|"
    r"GOOGLE_APPLICATION_CREDENTIALS|GH_TOKEN|GITHUB_TOKEN|GH_ENTERPRISE_TOKEN)$", re.I)
PAQUETES = {"claude": "@anthropic-ai/claude-code", "codex": "@openai/codex"}

_TEXTO = {"type": "string"}
_LISTA = {"type": "array", "items": _TEXTO}


def _objeto(**props):
    return {"type": "object", "properties": props, "required": list(props), "additionalProperties": False}


ESQUEMA_RESULTADO = _objeto(
    estado={"type": "string", "enum": ["DONE", "PARTIAL", "APPROVAL_REQUIRED", "SAFETY_REFUSAL"]},
    resumen=_TEXTO, pendiente=_TEXTO, limitaciones=_TEXTO, bloqueo=_TEXTO,
    tareas_nuevas={"type": "array", "items": _objeto(
        id=_TEXTO, titulo=_TEXTO, prioridad={"type": "integer"}, dependencias=_LISTA,
        perfil={"type": "string", "enum": ["LIGERO", "NORMAL", "COMPLEJO", "CRITICO"]},
        objetivo=_TEXTO, fuera_de_alcance=_TEXTO, archivos_previstos=_LISTA,
        pruebas={"type": "array", "items": _LISTA},
        aceptacion={"type": "array", "items": _objeto(
            tipo={"type": "string", "enum": ["pruebas", "archivo", "humano", "revision"]}, texto=_TEXTO, ruta=_TEXTO)},
    )},
)


@dataclass
class Resultado:
    clase: str
    mensaje: str = ""
    datos: dict = field(default_factory=dict)
    modelo_observado: str | None = None
    reinicio: float | None = None      # epoch, solo si lo comunica la CLI
    ambito: str = "*"                  # '*' o familia de modelo con límite propio
    gasto_extra: bool = False
    denegados: list = field(default_factory=list)


# --------------------------------------------------------------------------
# Procesos
# --------------------------------------------------------------------------
def entorno_limpio(base=None) -> dict:
    env = {k: v for k, v in (os.environ if base is None else base).items()
           if not RE_ENTORNO_PROHIBIDO.match(k)}
    env[MARCA_HIJO] = "1"
    env["PYTHONDONTWRITEBYTECODE"] = "1"
    env["PYTHONIOENCODING"] = "utf-8"
    return env


def terminar_arbol(proc) -> None:
    """Termina solo el proceso lanzado por el gestor y sus descendientes."""
    if os.name == "nt":
        subprocess.run(["taskkill", "/PID", str(proc.pid), "/T", "/F"],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    else:
        try:
            os.killpg(proc.pid, signal.SIGTERM)
        except ProcessLookupError:
            pass
        try:
            proc.wait(10)
        except subprocess.TimeoutExpired:
            os.killpg(proc.pid, signal.SIGKILL)


def ejecutar(argv, cwd, entrada="", limite_s=60, entorno=None):
    """Devuelve (código, stdout, stderr, agotó_tiempo). Código None si no arrancó."""
    extra = ({"creationflags": subprocess.CREATE_NEW_PROCESS_GROUP} if os.name == "nt"
             else {"start_new_session": True})
    try:
        proc = subprocess.Popen(
            argv, cwd=str(cwd), env=entorno if entorno is not None else entorno_limpio(),
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
            text=True, encoding="utf-8", errors="replace", **extra)
    except OSError as e:
        return None, "", f"{type(e).__name__}: {e}", False
    try:
        out, err = proc.communicate(entrada, timeout=limite_s)
        return proc.returncode, out, err, False
    except subprocess.TimeoutExpired:
        terminar_arbol(proc)
        out, err = proc.communicate()
        return proc.returncode, out, err, True
    except BaseException:
        terminar_arbol(proc)
        raise


def instalado_con_winget(nombre: str):
    """WinGet deja la CLI fuera del PATH de algunos procesos (la app de escritorio, por ejemplo)."""
    base = os.environ.get("LOCALAPPDATA")
    if os.name != "nt" or not base:
        return None
    winget = Path(base) / "Microsoft" / "WinGet"
    for candidato in [winget / "Links" / f"{nombre}.exe", *sorted((winget / "Packages").glob(f"*/{nombre}.exe"))]:
        if candidato.is_file():
            return str(candidato)
    return None


def resolver(nombre: str, buscar=shutil.which):
    """Localiza la CLI. En Windows evita pasar argumentos por un .cmd de npm."""
    ruta = buscar(nombre) or (instalado_con_winget(nombre) if buscar is shutil.which else None)
    if not ruta:
        return None, f"{nombre} no está instalado o no está en el PATH"
    ruta = Path(ruta)
    if ruta.suffix.lower() not in (".cmd", ".bat", ".ps1"):
        return [str(ruta)], ""
    raiz = ruta.parent / "node_modules" / PAQUETES[nombre]
    try:
        paquete = json.loads((raiz / "package.json").read_text(encoding="utf-8"))
        binario = paquete["bin"] if isinstance(paquete["bin"], str) else paquete["bin"][nombre]
    except (OSError, ValueError, KeyError):
        return None, f"{nombre}: lanzador {ruta.name} no reconocido; usa el instalador nativo oficial"
    destino = raiz / binario
    if not destino.is_file():
        return None, f"{nombre}: falta {binario}; reinstala la CLI"
    if destino.suffix.lower() in (".js", ".mjs", ".cjs"):
        node = buscar("node")
        return ([node, str(destino)], "") if node else (None, f"{nombre}: falta Node.js")
    return [str(destino)], ""


# --------------------------------------------------------------------------
# Autenticación: solo suscripción, nunca API facturada aparte
# --------------------------------------------------------------------------
def comprobar_acceso(nombre: str, exe: list, cwd):
    if nombre == "claude":
        cod, out, err, _ = ejecutar(exe + ["auth", "status"], cwd, limite_s=60)
        try:
            d = json.loads(out)
        except ValueError:
            return False, "claude auth status no devolvió JSON"
        if not d.get("loggedIn"):
            return False, "sin sesión; ejecuta: claude auth login"
        if d.get("authMethod") not in ("claude.ai", "oauth_token") or d.get("apiProvider", "firstParty") != "firstParty":
            return False, "la sesión no usa la suscripción de Claude; no se lanza para evitar gasto"
        return cod == 0, "suscripción de Claude"
    cod, out, err, _ = ejecutar(exe + ["login", "status"], cwd, limite_s=60)
    if cod != 0:
        return False, "sin sesión; ejecuta: codex login"
    if "chatgpt" not in (out + err).lower():
        return False, "la sesión no usa ChatGPT; no se lanza para evitar gasto de API"
    return True, "suscripción de ChatGPT"


# --------------------------------------------------------------------------
# Argumentos
# --------------------------------------------------------------------------
def argumentos_claude(exe, modelo, esfuerzo, cfg, web=False, solo_lectura=False) -> list:
    c = cfg["claude"]
    herramientas = ["Read"] if solo_lectura else list(c["herramientas"])
    permitidas = [] if solo_lectura else list(c["permitidas"])
    if web and not solo_lectura:
        herramientas += ["WebSearch", "WebFetch"]
        permitidas += ["WebSearch", "WebFetch"]
    argv = exe + ["-p", "--model", modelo]
    if esfuerzo:
        argv += ["--effort", esfuerzo]
    argv += [
        "--output-format", "stream-json", "--verbose",
        "--json-schema", json.dumps(ESQUEMA_RESULTADO, separators=(",", ":")),
        "--max-turns", str(5 if solo_lectura else cfg["limites"]["max_turnos_claude"]),
        "--permission-mode", "dontAsk" if solo_lectura else "acceptEdits",
        "--permission-prompts", "none",
        # Solo ajustes del proyecto y sin MCP: ni claves, ni complementos personales.
        "--setting-sources", "project", "--strict-mcp-config",
        "--no-session-persistence",
        "--tools", ",".join(herramientas),
    ]
    if permitidas:
        argv += ["--allowedTools", ",".join(permitidas)]
    if not solo_lectura:
        argv += ["--disallowedTools", ",".join(c["denegadas"])]
    return argv


def argumentos_codex(exe, modelo, esfuerzo, cwd, esquema, salida, solo_lectura=False) -> list:
    argv = exe + ["exec", "--model", modelo]
    if esfuerzo:
        argv += ["-c", f'model_reasoning_effort="{esfuerzo}"']
    argv += ["-c", 'approval_policy="never"',
             "--sandbox", "read-only" if solo_lectura else "workspace-write",
             "--json", "--ephemeral", "--output-schema", str(esquema),
             "--output-last-message", str(salida), "--cd", str(cwd)]
    if solo_lectura:
        argv.append("--skip-git-repo-check")
    return argv + ["-"]


def invocar(eleccion, exe, prompt, cwd, cfg, limite_s, web=False, solo_lectura=False, registro=None) -> Resultado:
    with tempfile.TemporaryDirectory(prefix="frente-") as tmp:
        salida = Path(tmp) / "ultimo.json"
        if eleccion.proveedor == "claude":
            argv = argumentos_claude(exe, eleccion.modelo, eleccion.esfuerzo, cfg, web, solo_lectura)
        else:
            esquema = Path(tmp) / "esquema.json"
            esquema.write_text(json.dumps(ESQUEMA_RESULTADO), encoding="utf-8")
            argv = argumentos_codex(exe, eleccion.modelo, eleccion.esfuerzo, cwd, esquema, salida, solo_lectura)
        cod, out, err, agotado = ejecutar(argv, cwd, prompt, limite_s)
        ultimo = salida.read_text(encoding="utf-8", errors="replace") if salida.exists() else ""
    if registro:
        Path(registro).parent.mkdir(parents=True, exist_ok=True)
        Path(registro).write_text(f"codigo={cod} agotado={agotado}\n--- stdout\n{out}\n--- stderr\n{err}\n",
                                  encoding="utf-8", errors="replace")
    if eleccion.proveedor == "claude":
        return clasificar_claude(cod, out, err, agotado)
    return clasificar_codex(cod, out, err, agotado, ultimo)


# --------------------------------------------------------------------------
# Clasificación
# --------------------------------------------------------------------------
RE_TRANSITORIO = re.compile(
    r"not your usage limit|temporarily limiting|overloaded|\b5\d\d\b|high load|high demand|at capacity|"
    r"stream disconnected|connection (?:error|reset|refused)|timed? ?out|ECONNRESET|ENOTFOUND", re.I)
RE_COSTE = re.compile(r"usage credits|credit balance|spend limit|billing|check your plan", re.I)
RE_CUOTA_CLAUDE = re.compile(r"hit your (\w+) limit|usage limit reached", re.I)
RE_CUOTA_CODEX = re.compile(r"hit your usage limit|usage limit (?:has been )?reached|usage_limit_reached", re.I)
RE_AUTH = re.compile(r"not logged in|log ?in again|authentication|unauthorized|\b401\b|isn't signed in|refresh token", re.I)
RE_MODELO = re.compile(r"model.{0,120}(?:not found|not a recognized|not supported|does not exist|not available|no access)", re.I | re.S)
RE_SEGURIDAD = re.compile(r"usage policy|safety (?:policy|reasons)|content policy|flagged (?:for|as)", re.I)
RE_REINICIO = re.compile(r"resets\s+(?:(mon|tue|wed|thu|fri|sat|sun)\w*\s+)?(\d{1,2})(?::(\d{2}))?\s*(am|pm)(\s*\([^)]+\))?", re.I)


def eventos(texto: str) -> list:
    lista = []
    for linea in texto.splitlines():
        linea = linea.strip()
        if linea.startswith("{"):
            try:
                d = json.loads(linea)
            except ValueError:
                continue
            if isinstance(d, dict):
                lista.append(d)
    return lista


def hora_reinicio(texto: str, ahora: datetime | None = None):
    """Interpreta 'resets 3:45pm' o 'resets Mon 12:00am' en hora local.

    Si el mensaje trae zona horaria explícita o no encaja, devuelve None:
    es preferible no esperar a inventar una hora.
    """
    m = RE_REINICIO.search(texto or "")
    if not m or m.group(5):
        return None
    ahora = ahora or datetime.now()
    hora = int(m.group(2)) % 12 + (12 if m.group(4).lower() == "pm" else 0)
    destino = ahora.replace(hour=hora, minute=int(m.group(3) or 0), second=0, microsecond=0)
    if m.group(1):
        dia = ("mon", "tue", "wed", "thu", "fri", "sat", "sun").index(m.group(1).lower())
        destino += timedelta(days=(dia - ahora.weekday()) % 7)
        if destino <= ahora:
            destino += timedelta(days=7)
    elif destino <= ahora:
        destino += timedelta(days=1)
    return destino.timestamp()


def _clase_error(texto: str, re_cuota, categorias=()) -> str:
    """Orden deliberado: lo que no debe reintentarse se descarta antes."""
    if RE_SEGURIDAD.search(texto):
        return "SAFETY_REFUSAL"
    if "not your usage limit" in texto.lower():
        return "TRANSIENT_ERROR"
    if "billing_error" in categorias or RE_COSTE.search(texto):
        # Un aviso de cuota puede mencionar créditos opcionales: sigue siendo cuota.
        return "QUOTA_EXHAUSTED" if re_cuota.search(texto) and "spend limit" not in texto.lower() else "APPROVAL_REQUIRED"
    if re_cuota.search(texto):
        return "QUOTA_EXHAUSTED"
    if "authentication_failed" in categorias or RE_AUTH.search(texto):
        return "AUTH_REQUIRED"
    if "model_not_found" in categorias or RE_MODELO.search(texto):
        return "MODEL_UNAVAILABLE"
    if RE_TRANSITORIO.search(texto) or set(categorias) & {"overloaded", "server_error", "rate_limit"}:
        return "TRANSIENT_ERROR"
    return "UNKNOWN"


def _de_datos(datos, base: Resultado) -> Resultado:
    estados = ESQUEMA_RESULTADO["properties"]["estado"]["enum"]
    if not isinstance(datos, dict) or datos.get("estado") not in estados:
        base.clase, base.mensaje = "UNKNOWN", "la CLI terminó sin resultado estructurado válido"
        return base
    base.clase, base.datos = datos["estado"], datos
    base.mensaje = str(datos.get("bloqueo") or datos.get("resumen") or "")
    return base


def clasificar_claude(cod, out, err, agotado=False) -> Resultado:
    evs = eventos(out)
    r = Resultado("UNKNOWN")
    final, categorias, ultimo_error = None, [], ""
    for e in evs:
        if e.get("type") == "system" and e.get("subtype") == "init":
            r.modelo_observado = e.get("model")
        elif e.get("type") == "rate_limit_event":
            info = e.get("rate_limit_info") or {}
            r.gasto_extra = r.gasto_extra or bool(info.get("isUsingOverage"))
            if info.get("status") == "rejected" and isinstance(info.get("resetsAt"), (int, float)):
                r.reinicio = float(info["resetsAt"])
        elif e.get("type") == "assistant" and e.get("error"):
            categorias.append(str(e["error"]))
        elif e.get("type") == "result":
            final = e
    if agotado:
        r.clase, r.mensaje = "PARTIAL", "se alcanzó el tiempo máximo del intento"
        return r
    if cod is None:
        r.mensaje = err
        return r
    if final:
        r.denegados = [str(d.get("tool_name", "?")) for d in final.get("permission_denials") or []]
        if final.get("stop_reason") == "refusal":
            r.clase, r.mensaje = "SAFETY_REFUSAL", "el modelo rechazó la solicitud"
            return r
        if final.get("subtype") == "error_max_turns":
            r.clase, r.mensaje = "PARTIAL", "se alcanzó el máximo de turnos"
            return r
        # Ojo: la CLI puede devolver subtype=success con is_error=true.
        if not final.get("is_error") and cod == 0:
            return _de_datos(final.get("structured_output"), r)
        ultimo_error = " ".join([str(final.get("result") or "")] + [str(x) for x in final.get("errors") or []])
    texto = ultimo_error.strip() or err.strip()
    r.clase = _clase_error(texto, RE_CUOTA_CLAUDE, categorias)
    r.mensaje = texto[:500] or f"código de salida {cod} sin detalle"
    if r.clase == "QUOTA_EXHAUSTED":
        m = re.search(r"hit your (opus|sonnet|haiku|fable) limit", texto, re.I)
        r.ambito = m.group(1).lower() if m else "*"
        r.reinicio = r.reinicio or hora_reinicio(texto)
    return r


def clasificar_codex(cod, out, err, agotado=False, ultimo="") -> Resultado:
    r = Resultado("UNKNOWN")
    if agotado:
        r.clase, r.mensaje = "PARTIAL", "se alcanzó el tiempo máximo del intento"
        return r
    if cod is None:
        r.mensaje = err
        return r
    fallos, completado = [], False
    for e in eventos(out):
        if e.get("type") == "turn.failed":
            fallos.append(str((e.get("error") or {}).get("message", "")))
            completado = False
        elif e.get("type") == "error":
            fallos.append(str(e.get("message", "")))
        elif e.get("type") == "turn.completed":
            completado = True
    if cod == 0 and completado:
        try:
            return _de_datos(json.loads(ultimo), r)
        except ValueError:
            return _de_datos(None, r)
    texto = ("\n".join(fallos) or err).strip()
    r.clase = _clase_error(texto, RE_CUOTA_CODEX)
    r.mensaje = texto[:500] or f"código de salida {cod} sin detalle"
    return r
