"""Cola de microtareas: validación, selección pura y vista Markdown.

docs/BACKLOG.json es la única fuente editable. Este módulo no toca Git ni
invoca modelos; todo lo que decide se puede probar con diccionarios.
"""
from __future__ import annotations

import json
import os
import re
import time
from pathlib import Path

ESQUEMA = 1
ESTADOS = ("PENDIENTE", "EN CURSO", "BLOQUEADA", "HECHA")
PERFILES = ("LIGERO", "NORMAL", "COMPLEJO", "CRITICO")
# humano: decisión importante, detiene a las tareas dependientes.
# revision: vistazo posterior; no detiene el desarrollo, solo el paso a main.
TIPOS_ACEPTACION = ("pruebas", "archivo", "humano", "revision")
# pc: necesita el ordenador del usuario (Unity, GPU, sus suscripciones). cualquiera: también la nube.
ENTORNOS = ("cualquiera", "pc")
RE_ID = re.compile(r"^F\d{2}-(?:[A-Z]\d{2}|\d{3})$")
OBLIGATORIOS = (
    "id", "titulo", "prioridad", "dependencias", "perfil", "objetivo",
    "fuera_de_alcance", "archivos_previstos", "pruebas", "aceptacion", "estado",
)


class ErrorCola(ValueError):
    """La cola no es válida; el mensaje enumera todos los problemas."""


def completar(tarea: dict) -> dict:
    """Añade los campos que gestiona el orquestador, sin pisar los existentes."""
    tarea.setdefault("intentos", {"total": 0, "correctivos": 0})
    tarea.setdefault("rama", None)
    tarea.setdefault("bloqueos", [])
    tarea.setdefault("evidencia", [])
    tarea.setdefault("revisiones", [])
    tarea.setdefault("notas", "")
    return tarea


def prueba_permitida(argv, prefijos) -> bool:
    return any(list(argv[: len(p)]) == list(p) for p in prefijos)


def errores(cola: dict, pruebas_permitidas=None) -> list:
    fallos = []
    if cola.get("esquema") != ESQUEMA:
        fallos.append(f"esquema debe ser {ESQUEMA}")
    tareas = cola.get("tareas")
    if not isinstance(tareas, list):
        return fallos + ["'tareas' debe ser una lista"]
    vistos = set()
    for n, t in enumerate(tareas):
        if not isinstance(t, dict):
            fallos.append(f"tarea #{n}: no es un objeto")
            continue
        tid = t.get("id", f"#{n}")
        faltan = [c for c in OBLIGATORIOS if c not in t]
        if faltan:
            fallos.append(f"{tid}: faltan campos {', '.join(faltan)}")
            continue
        if not isinstance(tid, str) or not RE_ID.match(tid):
            fallos.append(f"{tid}: id no válido")
            continue
        if tid in vistos:
            fallos.append(f"{tid}: id duplicado")
        vistos.add(tid)
        if t["estado"] not in ESTADOS:
            fallos.append(f"{tid}: estado desconocido {t['estado']!r}")
        if t["perfil"] not in PERFILES:
            fallos.append(f"{tid}: perfil desconocido {t['perfil']!r}")
        if t.get("entorno", "cualquiera") not in ENTORNOS:
            fallos.append(f"{tid}: entorno desconocido {t.get('entorno')!r}")
        if type(t["prioridad"]) is not int or t["prioridad"] < 1:
            fallos.append(f"{tid}: prioridad debe ser un entero >= 1")
        if not isinstance(t["dependencias"], list):
            fallos.append(f"{tid}: dependencias debe ser una lista")
        if not isinstance(t["aceptacion"], list) or not t["aceptacion"]:
            fallos.append(f"{tid}: necesita al menos un criterio de aceptación")
        else:
            for a in t["aceptacion"]:
                if not isinstance(a, dict) or a.get("tipo") not in TIPOS_ACEPTACION or not a.get("texto"):
                    fallos.append(f"{tid}: criterio de aceptación no válido")
                elif a["tipo"] == "archivo" and not ruta_segura(a.get("ruta")):
                    fallos.append(f"{tid}: criterio de archivo sin ruta relativa segura")
                elif a["tipo"] == "revision" and not any(
                        isinstance(x, dict) and x.get("tipo") != "revision" for x in t["aceptacion"]):
                    fallos.append(f"{tid}: una revisión posterior no basta; añade un criterio comprobable")
                elif a["tipo"] == "pruebas" and not t["pruebas"]:
                    fallos.append(f"{tid}: pide pruebas pero no define comandos")
        if not isinstance(t["pruebas"], list):
            fallos.append(f"{tid}: pruebas debe ser una lista de listas")
        else:
            for argv in t["pruebas"]:
                if not isinstance(argv, list) or not argv or not all(isinstance(x, str) for x in argv):
                    fallos.append(f"{tid}: cada prueba es una lista de argumentos, no texto de shell")
                elif pruebas_permitidas is not None and not prueba_permitida(argv, pruebas_permitidas):
                    fallos.append(f"{tid}: comando de prueba no permitido: {' '.join(argv)}")
    validas = [t for t in tareas if isinstance(t, dict) and isinstance(t.get("dependencias"), list)]
    for t in validas:
        for d in t["dependencias"]:
            if d not in vistos:
                fallos.append(f"{t.get('id')}: dependencia inexistente {d}")
    activas = [t["id"] for t in validas if t.get("estado") == "EN CURSO"]
    if len(activas) > 1:
        fallos.append("más de una tarea EN CURSO: " + ", ".join(activas))
    ciclo = buscar_ciclo(validas)
    if ciclo:
        fallos.append("ciclo de dependencias: " + " -> ".join(ciclo))
    return fallos


def ruta_segura(ruta) -> bool:
    if not isinstance(ruta, str) or not ruta or ":" in ruta or "\\" in ruta:
        return False
    partes = ruta.split("/")
    return not ruta.startswith("/") and ".." not in partes and partes[0] != ".git"


def buscar_ciclo(tareas: list):
    grafo = {t.get("id"): t["dependencias"] for t in tareas}
    color, pila = {}, []

    def visitar(nodo):
        color[nodo] = 1
        pila.append(nodo)
        for d in grafo.get(nodo, []):
            if color.get(d) == 1:
                return pila[pila.index(d):] + [d]
            if d in grafo and d not in color:
                hallado = visitar(d)
                if hallado:
                    return hallado
        pila.pop()
        color[nodo] = 2
        return None

    for nodo in grafo:
        if nodo not in color:
            hallado = visitar(nodo)
            if hallado:
                return hallado
    return None


def validar(cola: dict, pruebas_permitidas=None) -> dict:
    fallos = errores(cola, pruebas_permitidas)
    if fallos:
        raise ErrorCola("BACKLOG.json no es válido:\n- " + "\n- ".join(fallos))
    for t in cola["tareas"]:
        completar(t)
    return cola


def por_id(cola: dict, tid: str) -> dict:
    for t in cola["tareas"]:
        if t["id"] == tid:
            return t
    raise KeyError(tid)


def fase(tarea: dict) -> str:
    return tarea["id"].split("-")[0]


def apta(tarea: dict, entorno: str) -> bool:
    """El PC puede hacerlo todo; la nube, solo lo que no necesita el PC."""
    return entorno == "pc" or tarea.get("entorno", "cualquiera") == "cualquiera"


def seleccionar(cola: dict, fases_permitidas, entorno="pc", ocupadas=()) -> dict | None:
    """La tarea EN CURSO va siempre primero; si no, prioridad y orden de la cola.

    'ocupadas' son las tareas que otra sesión tiene en marcha (rama reciente en GitHub).
    """
    for t in cola["tareas"]:
        if t["estado"] == "EN CURSO":
            if fase(t) in fases_permitidas and apta(t, entorno) and t["id"] not in ocupadas:
                return t
            return None
    hechas = {t["id"] for t in cola["tareas"] if t["estado"] == "HECHA"}
    listas = [
        (t["prioridad"], n, t) for n, t in enumerate(cola["tareas"])
        if t["estado"] == "PENDIENTE" and fase(t) in fases_permitidas
        and all(d in hechas for d in t["dependencias"])
        and apta(t, entorno) and t["id"] not in ocupadas
    ]
    return min(listas, key=lambda x: x[:2])[2] if listas else None


def fusionar(suya: dict, nuestra: dict, propias) -> dict:
    """Cola de develop con nuestras tareas encima: la otra sesión no pierde su estado ni nosotros el nuestro.

    'propias' son los ids que ha tocado esta sesión; las tareas nuevas de cualquiera de las dos se conservan.
    """
    nuestras = {t["id"]: t for t in nuestra["tareas"]}
    resultado = dict(suya, tareas=[nuestras[t["id"]] if t["id"] in propias and t["id"] in nuestras else t
                                   for t in suya["tareas"]])
    ids = {t["id"] for t in resultado["tareas"]}
    resultado["tareas"] += [t for t in nuestra["tareas"] if t["id"] not in ids]
    return resultado


def incorporar(cola: dict, propuestas, fases, pruebas_permitidas, maximo=8):
    """Acepta tareas propuestas por un agente solo si la cola resultante es válida."""
    aceptadas, rechazadas = [], []
    campos = [c for c in OBLIGATORIOS if c != "estado"]
    for p in propuestas or []:
        tid = p.get("id", "?") if isinstance(p, dict) else "?"
        pendientes = sum(t["estado"] == "PENDIENTE" for t in cola["tareas"])
        if pendientes >= maximo:
            rechazadas.append(f"{tid}: ya hay {pendientes} tareas pendientes")
            continue
        if not isinstance(p, dict) or any(c not in p for c in campos):
            rechazadas.append(f"{tid}: incompleta")
            continue
        # Solo se copian los campos conocidos: un agente no decide estado ni permisos.
        nueva = {c: p[c] for c in campos}
        nueva["estado"] = "PENDIENTE"
        if str(tid).split("-")[0] not in fases:
            rechazadas.append(f"{tid}: fase no autorizada")
            continue
        prueba = {"esquema": ESQUEMA, "tareas": cola["tareas"] + [nueva]}
        fallos = errores(prueba, pruebas_permitidas)
        if fallos:
            rechazadas.append(f"{tid}: " + "; ".join(fallos))
            continue
        cola["tareas"].append(completar(nueva))
        aceptadas.append(tid)
    return aceptadas, rechazadas


def fase_por_planificar(cola: dict, fases_permitidas):
    """La fase autorizada más avanzada, solo si ya no le queda ninguna tarea abierta."""
    fases = [fase(t) for t in cola["tareas"] if fase(t) in fases_permitidas]
    if not fases:
        return None
    ultima = max(fases)
    return ultima if all(t["estado"] == "HECHA" for t in cola["tareas"] if fase(t) == ultima) else None


def pruebas_acumuladas(cola: dict, omitidas=()) -> list:
    """Pruebas de todas las tareas hechas, sin repetir: la red contra regresiones."""
    vistas = []
    for t in cola["tareas"]:
        if t["estado"] == "HECHA":
            vistas += [p for p in t["pruebas"] if p not in vistas and p not in omitidas]
    return vistas


def tarea_planificacion(cola: dict, fase_actual: str) -> dict:
    n = 1
    ids = {t["id"] for t in cola["tareas"]}
    while f"{fase_actual}-P{n:02d}" in ids:
        n += 1
    return completar({
        "id": f"{fase_actual}-P{n:02d}",
        "titulo": f"Planificar las siguientes microtareas de {fase_actual}",
        "prioridad": 1, "dependencias": [], "perfil": "COMPLEJO",
        "objetivo": "Comparar el estado real con las puertas de aceptación de la fase y proponer "
                    "entre 3 y 8 microtareas concretas en 'tareas_nuevas'. No implementar nada.",
        "fuera_de_alcance": "Escribir código, ampliar la fase autorizada, campaña estratégica.",
        "archivos_previstos": [f"docs/planning/{fase_actual}-P{n:02d}.md"],
        "pruebas": [],
        "aceptacion": [{"tipo": "archivo", "ruta": f"docs/planning/{fase_actual}-P{n:02d}.md",
                        "texto": "Razonamiento breve de las tareas propuestas"}],
        "estado": "PENDIENTE",
    })


def cargar(ruta: Path, pruebas_permitidas=None) -> dict:
    try:
        datos = json.loads(Path(ruta).read_text(encoding="utf-8"))
    except json.JSONDecodeError as e:
        raise ErrorCola(f"{Path(ruta).name} no es JSON válido: {e}") from e
    return validar(datos, pruebas_permitidas)


def escribir_atomico(ruta: Path, texto: str) -> None:
    ruta = Path(ruta)
    ruta.parent.mkdir(parents=True, exist_ok=True)
    tmp = ruta.with_name(ruta.name + ".tmp")
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        f.write(texto)
        f.flush()
        os.fsync(f.fileno())
    for n in range(20):
        try:
            os.replace(tmp, ruta)
            return
        except PermissionError:  # Windows: otro proceso (STATUS, antivirus) lo está leyendo
            if n == 19:
                raise
            time.sleep(0.1)


def guardar(ruta: Path, cola: dict) -> None:
    validar(cola)
    escribir_atomico(ruta, json.dumps(cola, ensure_ascii=False, indent=2) + "\n")
    escribir_atomico(Path(ruta).with_suffix(".md"), vista_markdown(cola))


def vista_markdown(cola: dict) -> str:
    def celda(x):
        return str(x).replace("|", "\\|").replace("\n", " ")

    lineas = [
        "# Cola de tareas", "",
        "> Vista generada desde `BACKLOG.json`. No editar a mano.", "",
        "| ID | Estado | Prioridad | Perfil | Tarea | Depende de | Bloqueos |",
        "|---|---|---|---|---|---|---|",
    ]
    for t in cola["tareas"]:
        lineas.append("| " + " | ".join(celda(x) for x in (
            t["id"], t["estado"], t["prioridad"], t["perfil"], t["titulo"],
            ", ".join(t["dependencias"]) or "—", "; ".join(t.get("bloqueos", [])) or "—")) + " |")
    for t in cola["tareas"]:
        if t["estado"] == "HECHA":
            continue
        lineas += ["", f"## {t['id']} · {t['titulo']}", "", t["objetivo"], "",
                   f"**Fuera de alcance:** {t['fuera_de_alcance']}", "", "**Aceptación:**", ""]
        lineas += [f"- ({a['tipo']}) {a['texto']}" for a in t["aceptacion"]]
        if t.get("entorno") == "pc":
            lineas += ["", "**Entorno:** solo en el PC del usuario."]
        if t.get("notas"):
            lineas += ["", f"**Notas:** {t['notas']}"]
    return "\n".join(lineas) + "\n"
